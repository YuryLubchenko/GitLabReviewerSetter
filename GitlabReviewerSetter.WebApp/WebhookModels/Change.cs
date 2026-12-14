namespace GitlabReviewerSetter.WebApp.WebhookModels;

public sealed record Change<T>(T? Previous, T? Current);