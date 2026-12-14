namespace GitlabReviewerSetter.WebApp.WebhookModels;

public sealed record MrAttributes(
    long Id,
    int Iid,
    string Title,
    string Action,          // open, update, approved, unapproved, approval, unapproval, merge, close, reopen
    string State,
    bool Draft,
    string SourceBranch,
    string TargetBranch,
    string Url,
    string? Oldrev);        // present on "update" when new commits were pushed