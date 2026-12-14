namespace GitlabReviewerSetter.WebApp.WebhookModels;

public sealed record MrEvent(
    string ObjectKind,
    string EventType,
    EventUser User,
    EventProject Project,
    MrAttributes ObjectAttributes,
    MrChanges? Changes,
    List<EventUser>? Reviewers);