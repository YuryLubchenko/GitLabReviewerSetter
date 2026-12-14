namespace GitlabReviewerSetter.WebApp.Options;

public sealed class ReviewerPickerOptions
{
    public long TeamGroupId { get; set; }
    public int ReviewersCount { get; set; } = 2;
    public int MaxOpenReviews { get; set; } = 5;
    public int MinAccessLevel { get; set; } = 30;                 // Developer
    public bool PreferCodeOwner { get; set; } = true;
    public int MaxParallelRequests { get; set; } = 8;
    public HashSet<string> ExcludedUsernames { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public TimeSpan MembersCacheTtl { get; set; } = TimeSpan.FromMinutes(10);
    public TimeSpan StatusCacheTtl { get; set; } = TimeSpan.FromMinutes(2);
}