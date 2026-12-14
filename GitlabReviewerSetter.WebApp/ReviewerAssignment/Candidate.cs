namespace GitlabReviewerSetter.WebApp.ReviewerAssignment;

public sealed record Candidate(long Id, string Username, int Load, double LastAssigned, bool IsOwner);