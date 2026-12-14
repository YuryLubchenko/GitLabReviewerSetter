namespace GitlabReviewerSetter.WebApp.ReviewerAssignment;

public sealed record PickRequest(long ProjectId, int Iid, long AuthorId, long? TeamGroupId, IReadOnlyCollection<long> AlreadyAssigned);