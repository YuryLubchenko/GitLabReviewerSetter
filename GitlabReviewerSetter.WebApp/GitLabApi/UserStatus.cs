namespace GitlabReviewerSetter.WebApp.GitLabApi;

public sealed record UserStatus(string? Availability);                       // "busy" | "not_set"