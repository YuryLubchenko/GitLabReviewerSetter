namespace GitlabReviewerSetter.WebApp.WebhookModels;

public sealed record EventProject(long Id, string PathWithNamespace, string WebUrl);