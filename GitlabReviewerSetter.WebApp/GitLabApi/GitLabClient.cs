using System.Text.Json;

namespace GitlabReviewerSetter.WebApp.GitLabApi;

public sealed class GitLabClient(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    public async Task<List<GroupMember>> GetGroupMembersAsync(long groupId, CancellationToken ct)
    {
        var all = new List<GroupMember>();
        string? page = "1";
        while (!string.IsNullOrEmpty(page))
        {
            using var resp = await http.GetAsync($"groups/{groupId}/members/all?per_page=100&page={page}", ct);
            resp.EnsureSuccessStatusCode();
            all.AddRange(await resp.Content.ReadFromJsonAsync<List<GroupMember>>(Json, ct) ?? []);
            page = resp.Headers.TryGetValues("X-Next-Page", out var v) ? v.FirstOrDefault() : null;
        }
        return all;
    }

    public async Task<bool> IsBusyAsync(long userId, CancellationToken ct)
    {
        var s = await http.GetFromJsonAsync<UserStatus>($"users/{userId}/status", Json, ct);
        return string.Equals(s?.Availability, "busy", StringComparison.OrdinalIgnoreCase);
    }

    // Count via X-Total with per_page=1: one cheap request per user.
    public async Task<int> GetOpenReviewCountAsync(long userId, CancellationToken ct)
    {
        // wip=no excludes drafts; verify the param against your GitLab version
        using var resp = await http.GetAsync(
            $"merge_requests?reviewer_id={userId}&state=opened&scope=all&wip=no&per_page=1", ct);
        resp.EnsureSuccessStatusCode();
        return resp.Headers.TryGetValues("X-Total", out var v) && int.TryParse(v.FirstOrDefault(), out var n) ? n : 0;
    }

    public async Task<ApprovalState> GetApprovalStateAsync(long projectId, int iid, CancellationToken ct) =>
        await http.GetFromJsonAsync<ApprovalState>(
            $"projects/{projectId}/merge_requests/{iid}/approval_state", Json, ct) ?? new([]);

    public async Task SetReviewersAsync(long projectId, int iid, IEnumerable<long> reviewerIds, CancellationToken ct)
    {
        using var resp = await http.PutAsJsonAsync(
            $"projects/{projectId}/merge_requests/{iid}",
            new Dictionary<string, object> { ["reviewer_ids"] = reviewerIds.ToArray() }, Json, ct);
        resp.EnsureSuccessStatusCode();
    }
}