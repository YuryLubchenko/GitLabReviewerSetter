namespace GitlabReviewerSetter.WebApp.GitLabApi;

public sealed record ApprovalRule(string Name, string RuleType, int ApprovalsRequired, List<ApprovalUser> EligibleApprovers);