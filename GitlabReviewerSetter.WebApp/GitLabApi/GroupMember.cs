namespace GitlabReviewerSetter.WebApp.GitLabApi;

public sealed record GroupMember(long Id, string Username, string Name, string State, int AccessLevel);