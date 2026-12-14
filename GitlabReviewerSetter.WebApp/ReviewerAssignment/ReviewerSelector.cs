namespace GitlabReviewerSetter.WebApp.ReviewerAssignment;

public static class ReviewerSelector
{
    public static IReadOnlyList<Candidate> Select(
        IReadOnlyList<Candidate> pool, int needed, int maxLoad, bool ownerSlotNeeded, Func<int> jitter)
    {
        if (needed <= 0 || pool.Count == 0) return [];

        // Prefer people under the WIP cap; relax it only if we can't fill the slots otherwise.
        var underCap = pool.Where(c => c.Load < maxLoad).ToList();
        var source = underCap.Count >= needed ? underCap : pool.ToList();

        // Least loaded first; equal load -> whoever was assigned longest ago (round robin);
        // still equal -> random (roulette).
        var ranked = source
            .OrderBy(c => c.Load)
            .ThenBy(c => c.LastAssigned)
            .ThenBy(_ => jitter())
            .ToList();

        var picked = new List<Candidate>(needed);

        // Reserve one slot for a code owner of the touched paths, if any are available.
        if (ownerSlotNeeded && ranked.FirstOrDefault(c => c.IsOwner) is { } owner)
        {
            picked.Add(owner);
            ranked.Remove(owner);
        }

        picked.AddRange(ranked.Take(needed - picked.Count));
        return picked;
    }
}