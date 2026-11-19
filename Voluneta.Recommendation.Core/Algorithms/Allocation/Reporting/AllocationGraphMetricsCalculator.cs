using Voluneta.Recommendation.Core.Algorithms.Allocation.Models;

namespace Voluneta.Recommendation.Core.Algorithms.Allocation.Reporting
{
    // Exact graph metrics (V, E, eligible pair count) for the flow graph that
    // MinCostMaxFlowPriorityAllocator.CalculatePriorities() actually builds, computed from the
    // same filtering rule the allocator uses (IsEligible, CompatibilityScore >= threshold, cause
    // has positive remaining capacity) without touching the allocator itself.
    //
    // Graph shape (mirrors MinCostMaxFlowPriorityAllocator):
    //   V = distinct valid volunteers + positive-capacity causes + 2 (source, sink)
    //   E = distinct valid volunteers (source->volunteer) + valid candidate pairs (volunteer->cause)
    //       + positive-capacity causes (cause->sink)
    // If there are no valid candidate pairs, the allocator returns before building a graph, so
    // V and E are both reported as 0 by convention.
    public sealed record AllocationGraphMetrics(
        int CandidatePairCount,
        int EligibleCandidatePairCount,
        int VertexCount,
        int ForwardEdgeCount);

    public static class AllocationGraphMetricsCalculator
    {
        public static AllocationGraphMetrics Calculate(
            IReadOnlyList<RecommendationCandidate> candidates,
            IReadOnlyList<CauseCapacity> capacities,
            double threshold)
        {
            ArgumentNullException.ThrowIfNull(candidates);
            ArgumentNullException.ThrowIfNull(capacities);

            var remainingPlacesByCause = capacities.ToDictionary(c => c.CauseId, c => c.RemainingPlaces, StringComparer.Ordinal);

            var eligible = candidates
                .Where(c => c.IsEligible
                    && c.CompatibilityScore >= threshold
                    && remainingPlacesByCause.TryGetValue(c.CauseId, out int remaining)
                    && remaining > 0)
                .ToList();

            int candidatePairCount = candidates.Count;
            int eligibleCandidatePairCount = eligible.Count;

            if (eligibleCandidatePairCount == 0)
            {
                return new AllocationGraphMetrics(candidatePairCount, 0, 0, 0);
            }

            int distinctVolunteers = eligible.Select(c => c.VolunteerId).Distinct(StringComparer.Ordinal).Count();
            int positiveCapacityCauses = remainingPlacesByCause.Values.Count(places => places > 0);

            int vertexCount = distinctVolunteers + positiveCapacityCauses + 2;
            int forwardEdgeCount = distinctVolunteers + eligibleCandidatePairCount + positiveCapacityCauses;

            return new AllocationGraphMetrics(candidatePairCount, eligibleCandidatePairCount, vertexCount, forwardEdgeCount);
        }
    }
}
