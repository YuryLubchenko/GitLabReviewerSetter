using GitlabReviewerSetter.WebApp.GitLabApi;
using GitlabReviewerSetter.WebApp.WebhookModels;
using StackExchange.Redis;

namespace GitlabReviewerSetter.WebApp.ReviewerAssignment;

public sealed class ReviewerAssignmentService(
    ReviewerPicker picker,
    GitLabClient gl,
    IDatabase redisDb,
    ILogger<ReviewerAssignmentService> log)
{
    private const string LockKey = "mr:picker:lock";

    public async Task<IReadOnlyList<Candidate>> AssignAsync(MrEvent e, long? teamGroupId, CancellationToken ct)
    {
        var a = e.ObjectAttributes;
        var token = Guid.NewGuid().ToString("N");

        // Dedupe webhook retries / duplicate events for the same MR.
        var dedupeKey = $"mr:assigned:{e.Project.Id}:{a.Iid}";
        if (!await redisDb.StringSetAsync(dedupeKey, token, TimeSpan.FromDays(14), When.NotExists))
            return [];

        try
        {
            if (!await TryLockAsync(redisDb, token, ct))
                throw new TimeoutException("Could not acquire reviewer picker lock");

            try
            {
                var existing = (e.Reviewers ?? []).Select(r => r.Id).ToList();
                var picked = await picker.PickAsync(
                    new PickRequest(e.Project.Id, a.Iid, e.User.Id, teamGroupId, existing), ct);

                if (picked.Count == 0) return [];

                await gl.SetReviewersAsync(e.Project.Id, a.Iid, existing.Concat(picked.Select(p => p.Id)), ct);

                var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                await redisDb.SortedSetAddAsync(ReviewerPicker.LastAssignedKey,
                    picked.Select(p => new SortedSetEntry(p.Id, now)).ToArray());

                log.LogInformation("MR {Project}!{Iid} -> {Reviewers}",
                    e.Project.Id, a.Iid, string.Join(", ", picked.Select(p => p.Username)));
                return picked;
            }
            finally { await redisDb.LockReleaseAsync(LockKey, token); }
        }
        catch
        {
            await redisDb.KeyDeleteAsync(dedupeKey);   // allow a retry after failure
            throw;
        }
    }

    private static async Task<bool> TryLockAsync(IDatabase db, string token, CancellationToken ct)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (DateTime.UtcNow < deadline)
        {
            if (await db.LockTakeAsync(LockKey, token, TimeSpan.FromSeconds(30))) return true;
            await Task.Delay(100, ct);
        }
        return false;
    }
}