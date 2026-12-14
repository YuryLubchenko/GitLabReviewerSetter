using GitlabReviewerSetter.WebApp.GitLabApi;
using GitlabReviewerSetter.WebApp.Options;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace GitlabReviewerSetter.WebApp.ReviewerAssignment;

public sealed class ReviewerPicker(
    GitLabClient gl,
    IDatabase redisDb,
    IMemoryCache cache,
    IOptions<ReviewerPickerOptions> options,
    ILogger<ReviewerPicker> log)
{
    public const string LastAssignedKey = "mr:last-assigned";
    private readonly ReviewerPickerOptions _o = options.Value;

    public async Task<IReadOnlyList<Candidate>> PickAsync(PickRequest req, CancellationToken ct)
    {
        var needed = _o.ReviewersCount - req.AlreadyAssigned.Count;
        if (needed <= 0) return [];

        var team = await GetTeamAsync(req.TeamGroupId, ct);
        var pool = team
            .Where(m => m.Id != req.AuthorId && !req.AlreadyAssigned.Contains(m.Id))
            .ToList();

        var owners = _o.PreferCodeOwner ? await GetCodeOwnerIdsAsync(req, ct) : [];
        var ownerAlreadyAssigned = req.AlreadyAssigned.Any(owners.Contains);

        using var gate = new SemaphoreSlim(_o.MaxParallelRequests);

        var evaluated = await Task.WhenAll(pool.Select(async m =>
        {
            await gate.WaitAsync(ct);
            try
            {
                if (await IsBusyCachedAsync(m.Id, ct)) return null;

                // Load is intentionally not cached: assignment runs under a lock, and
                // the previous assignment must be visible to the next pick.
                var load = await gl.GetOpenReviewCountAsync(m.Id, ct);
                var last = await redisDb.SortedSetScoreAsync(LastAssignedKey, m.Id) ?? 0;
                return new Candidate(m.Id, m.Username, load, last, owners.Contains(m.Id));
            }
            finally { gate.Release(); }
        }));

        var candidates = evaluated.OfType<Candidate>().ToList();

        var picked = ReviewerSelector.Select(
            candidates, needed, _o.MaxOpenReviews,
            ownerSlotNeeded: owners.Count > 0 && !ownerAlreadyAssigned,
            jitter: Random.Shared.Next);

        if (picked.Count < needed)
            log.LogWarning("MR {Project}!{Iid}: needed {Needed} reviewers, only {Found} eligible",
                req.ProjectId, req.Iid, needed, picked.Count);

        return picked;
    }

    private Task<List<GroupMember>> GetTeamAsync(long? teamGroupId, CancellationToken ct) =>
        cache.GetOrCreateAsync("team-members", async e =>
        {
            e.AbsoluteExpirationRelativeToNow = _o.MembersCacheTtl;
            var members = await gl.GetGroupMembersAsync(teamGroupId ?? _o.TeamGroupId, ct);
            return members
                .Where(m => m.State == "active"
                            && m.AccessLevel >= _o.MinAccessLevel
                            && !_o.ExcludedUsernames.Contains(m.Username))
                .ToList();
        })!;

    private Task<bool> IsBusyCachedAsync(long userId, CancellationToken ct) =>
        cache.GetOrCreateAsync($"busy:{userId}", e =>
        {
            e.AbsoluteExpirationRelativeToNow = _o.StatusCacheTtl;
            return gl.IsBusyAsync(userId, ct);
        });

    private async Task<HashSet<long>> GetCodeOwnerIdsAsync(PickRequest req, CancellationToken ct)
    {
        try
        {
            var state = await gl.GetApprovalStateAsync(req.ProjectId, req.Iid, ct);
            return state.Rules
                .Where(r => r.RuleType == "code_owner")
                .SelectMany(r => r.EligibleApprovers)
                .Select(u => u.Id)
                .ToHashSet();
        }
        catch (HttpRequestException ex)
        {
            log.LogWarning(ex, "Could not load approval state for {Project}!{Iid}", req.ProjectId, req.Iid);
            return [];
        }
    }
}