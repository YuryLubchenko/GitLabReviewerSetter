namespace GitlabReviewerSetter.WebApp.GitLabApi;

public sealed record ApprovalState(List<ApprovalRule> Rules);