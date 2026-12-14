namespace GitlabReviewerSetter.WebApp.WebhookModels;

public sealed record MrChanges(Change<bool>? Draft);