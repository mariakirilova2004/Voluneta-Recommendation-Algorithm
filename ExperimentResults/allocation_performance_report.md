# Allocation Algorithm Performance & Scalability Report (Algorithm 2)

Generated: 2026-11-19 12:46:35 UTC

## Environment

- OS: Microsoft Windows 10.0.26200 (X64)
- Process architecture: X64
- .NET runtime: .NET 10.0.9
- Logical processor count: 12
- Build configuration: Release

**Measured timings are specific to this environment (hardware, OS, .NET runtime, build
configuration, and current machine load) and are not portable performance guarantees.
Re-running this benchmark on different hardware or under load may produce different
absolute numbers.**

## Configuration

- Algorithms compared: `MinCostMaxFlowPriorityAllocator` (existing optimal allocator) vs `GreedyPriorityAllocator` (existing baseline)
- Threshold: 0.50 (same for both algorithms, all scenarios)
- Measured repetitions per scenario/algorithm: 5 (plus 1 untimed warm-up run)
- Core scenario sizes (unchanged from the original benchmark): Small (10 volunteers x 5 causes), Medium (25 x 10), Large (50 x 15), Extra Large (100 x 20)
- Large-scale scenarios (added for this scalability extension): XXL (250 volunteers x 30 causes), XXXL (500 volunteers x 40 causes), Massive (1000 volunteers x 50 causes)
- Candidate data: deterministic synthetic pairs with bounded edge density (not a full dense matrix), generated from fixed random seeds per scenario; capacities are also seeded and deterministic.
- Edge probability is lowered as volunteer/cause counts grow (0.6 down to 0.08) so the candidate pool and resulting flow graph stay computationally manageable at 1000 volunteers, while every volunteer is still guaranteed at least one candidate pair.
- Both algorithms receive identical candidates, equivalent (freshly cloned) capacities, and the same threshold for each scenario.

## Methodology

For each scenario, candidate pairs and cause capacities are generated once, outside any timed
section, using a fixed seed per scenario. For each algorithm, a single untimed warm-up call is
made first (to absorb JIT compilation and any first-call setup), followed by 5 measured
repetitions. Each measured repetition uses a fresh clone of the capacities (since allocators
may mutate remaining-places bookkeeping) but the same candidate list, and only the call to
`CalculatePriorities` is wrapped in a `System.Diagnostics.Stopwatch` - input generation, cloning,
and result processing are not included in the timed interval. Median, mean, and minimum
elapsed time (milliseconds) are reported across the 5 measured repetitions, along with the
candidate edge count and prioritized volunteer count for context.

**Important:** all candidate scores and capacities are constructed synthetic test fixtures, not
real volunteer/cause data or neural network predictions. This benchmark measures allocation
(Algorithm 2) computation time only; it does not measure neural network inference or training.

## Graph Complexity Metrics (V, E, F, FVE)

`MinCostMaxFlowPriorityAllocator.CalculatePriorities()` filters candidates down to those where
`IsEligible == true`, `CompatibilityScore >= threshold`, and the cause still has positive
remaining capacity, and only then builds its flow graph from the filtered list. For a
nonempty filtered list, the graph has:

- `V` (vertices) = distinct eligible volunteers + positive-capacity causes + 2 (source, sink)
- `E` (forward edges) = distinct eligible volunteers (source -> volunteer) + eligible candidate pairs (volunteer -> cause) + positive-capacity causes (cause -> sink)
- `F` (flow) = the actual number of augmenting paths found, which equals the real number of
  Min-Cost Max-Flow prioritized recommendations returned for that scenario (not an estimated
  maximum flow value)
- `FVE` = F * V * E, the theoretical workload bound implied by the O(F x V x E) complexity of
  this Bellman-Ford-based Min-Cost Max-Flow implementation (each of the F augmentations runs a
  Bellman-Ford shortest-path search over the graph, which is O(V x E))

If the filtered candidate list is empty, the allocator returns immediately without building a
graph at all; by convention this report shows `V=0`, `E=0`, `F=0`, `FVE=0` for that case, since no
Bellman-Ford search is ever performed. None of the scenarios below hit this case.

`F`, `V`, `E`, and `FVE` describe the Min-Cost Max-Flow workload for a scenario, so the same
values are shown on both the Min-Cost Max-Flow row and the Greedy row for that scenario, to make
comparison easier; `GreedyPriorityAllocator` does not build this flow graph or perform
Bellman-Ford searches at all. Each algorithm's own `prioritized_count` (how many volunteers it
actually recommends) is still reported separately per row, since Greedy and Min-Cost Max-Flow
can select different numbers/combinations of pairs.

By contrast, `GreedyPriorityAllocator` filters candidates the same way, then sorts the filtered
list once and walks it in order, so its own asymptotic cost is dominated by sorting the
eligible candidate pairs: roughly O(P log P), where P is `eligible_candidate_pair_count`. It does
not build a flow graph, run Bellman-Ford, or depend on V/E/F the way Min-Cost Max-Flow does.

## Results

| Scenario | Volunteers | Causes | Candidate Pairs | Eligible Pairs | V | E | F | FVE | Algorithm | Median (ms) | Mean (ms) | Min (ms) | Prioritized Count |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Small (10 volunteers x 5 causes) | 10 | 5 | 27 | 12 | 14 | 24 | 5 | 1680 | Min-Cost Max-Flow | 0.1950 | 0.2129 | 0.1695 | 5 |
| Small (10 volunteers x 5 causes) | 10 | 5 | 27 | 12 | 14 | 24 | 5 | 1680 | Greedy | 0.0271 | 0.0256 | 0.0148 | 4 |
| Medium (25 volunteers x 10 causes) | 25 | 10 | 106 | 53 | 35 | 86 | 22 | 66220 | Min-Cost Max-Flow | 2.0920 | 3.1493 | 1.9444 | 22 |
| Medium (25 volunteers x 10 causes) | 25 | 10 | 106 | 53 | 35 | 86 | 22 | 66220 | Greedy | 0.0655 | 0.0679 | 0.0652 | 17 |
| Large (50 volunteers x 15 causes) | 50 | 15 | 287 | 152 | 65 | 215 | 41 | 572975 | Min-Cost Max-Flow | 4.4978 | 4.5289 | 4.3539 | 41 |
| Large (50 volunteers x 15 causes) | 50 | 15 | 287 | 152 | 65 | 215 | 41 | 572975 | Greedy | 0.2664 | 0.2611 | 0.2430 | 35 |
| Extra Large (100 volunteers x 20 causes) | 100 | 20 | 685 | 319 | 120 | 437 | 77 | 4037880 | Min-Cost Max-Flow | 9.7154 | 10.0954 | 9.6079 | 77 |
| Extra Large (100 volunteers x 20 causes) | 100 | 20 | 685 | 319 | 120 | 437 | 77 | 4037880 | Greedy | 0.4227 | 0.4244 | 0.4023 | 72 |
| XXL (250 volunteers x 30 causes) | 250 | 30 | 1514 | 777 | 269 | 1044 | 144 | 40440384 | Min-Cost Max-Flow | 31.5425 | 31.8090 | 31.2733 | 144 |
| XXL (250 volunteers x 30 causes) | 250 | 30 | 1514 | 777 | 269 | 1044 | 144 | 40440384 | Greedy | 1.2265 | 3.9749 | 1.2206 | 144 |
| XXXL (500 volunteers x 40 causes) | 500 | 40 | 2394 | 1235 | 508 | 1741 | 208 | 183961024 | Min-Cost Max-Flow | 57.1284 | 57.2280 | 55.8586 | 208 |
| XXXL (500 volunteers x 40 causes) | 500 | 40 | 2394 | 1235 | 508 | 1741 | 208 | 183961024 | Greedy | 0.9596 | 6.2250 | 0.9041 | 208 |
| Massive (1000 volunteers x 50 causes) | 1000 | 50 | 3937 | 2017 | 927 | 2942 | 331 | 902714454 | Min-Cost Max-Flow | 145.2111 | 149.4718 | 141.0732 | 331 |
| Massive (1000 volunteers x 50 causes) | 1000 | 50 | 3937 | 2017 | 927 | 2942 | 331 | 902714454 | Greedy | 1.4173 | 1.4130 | 1.3855 | 331 |

## Observed Runtime Growth Ratios

The ratios below are the observed median-runtime ratio between each scenario and the previous
(smaller) scenario in the list, per algorithm. These are purely descriptive of what was measured
on this machine/run; they are **not** a derivation or proof of asymptotic complexity, and are not
directly compared against a specific numeric FVE ratio because FVE is a theoretical workload
indicator, not a measured operation count.

| Scenario Transition | Algorithm | Previous Median (ms) | Current Median (ms) | Observed Ratio |
|---|---|---|---|---|
| Small (10 volunteers x 5 causes) -> Medium (25 volunteers x 10 causes) | Min-Cost Max-Flow | 0.1950 | 2.0920 | 10.73x |
| Medium (25 volunteers x 10 causes) -> Large (50 volunteers x 15 causes) | Min-Cost Max-Flow | 2.0920 | 4.4978 | 2.15x |
| Large (50 volunteers x 15 causes) -> Extra Large (100 volunteers x 20 causes) | Min-Cost Max-Flow | 4.4978 | 9.7154 | 2.16x |
| Extra Large (100 volunteers x 20 causes) -> XXL (250 volunteers x 30 causes) | Min-Cost Max-Flow | 9.7154 | 31.5425 | 3.25x |
| XXL (250 volunteers x 30 causes) -> XXXL (500 volunteers x 40 causes) | Min-Cost Max-Flow | 31.5425 | 57.1284 | 1.81x |
| XXXL (500 volunteers x 40 causes) -> Massive (1000 volunteers x 50 causes) | Min-Cost Max-Flow | 57.1284 | 145.2111 | 2.54x |
| Small (10 volunteers x 5 causes) -> Medium (25 volunteers x 10 causes) | Greedy | 0.0271 | 0.0655 | 2.42x |
| Medium (25 volunteers x 10 causes) -> Large (50 volunteers x 15 causes) | Greedy | 0.0655 | 0.2664 | 4.07x |
| Large (50 volunteers x 15 causes) -> Extra Large (100 volunteers x 20 causes) | Greedy | 0.2664 | 0.4227 | 1.59x |
| Extra Large (100 volunteers x 20 causes) -> XXL (250 volunteers x 30 causes) | Greedy | 0.4227 | 1.2265 | 2.90x |
| XXL (250 volunteers x 30 causes) -> XXXL (500 volunteers x 40 causes) | Greedy | 1.2265 | 0.9596 | 0.78x |
| XXXL (500 volunteers x 40 causes) -> Massive (1000 volunteers x 50 causes) | Greedy | 0.9596 | 1.4173 | 1.48x |

## Interpretation

`GreedyPriorityAllocator` performs a simpler, more localized selection process, while
`MinCostMaxFlowPriorityAllocator` solves a min-cost max-flow problem via repeated shortest-path
augmentation (Bellman-Ford), which does more work per candidate edge to guarantee maximum
assignment cardinality and optimal total compatibility for that cardinality. Across the seven
scenarios measured here (four original plus three larger ones added for this scalability
extension), the growth in `FVE` (the theoretical O(F x V x E) workload bound) and the growth in
Min-Cost Max-Flow's observed median runtime can both be inspected scenario-by-scenario above.
Seven data points are not enough to statistically fit or prove a specific asymptotic growth
rate; this report only states whether the observed runtime growth looks broadly compatible with
(i.e. does not contradict) the theoretical O(F x V x E) bound, not that the bound has been
experimentally proven. This report also does not claim that either algorithm is universally
faster across all hardware, input shapes, or problem sizes; relative performance may change for
different candidate densities, volunteer/cause ratios, or runtime environments.

## Limitations

- Seven scenario sizes and 5 measured repetitions per scenario/algorithm were evaluated; this is a small sample and is not a rigorous statistical growth-rate fit.
- Timings reflect this specific machine, OS, .NET runtime, and build configuration at the time of measurement; they are not portable guarantees.
- Candidate data is synthetic with bounded density (lower edge probability at larger scenario sizes), not real volunteer/cause data or neural network output.
- FVE is a theoretical workload indicator derived from the Bellman-Ford-based O(F x V x E) analysis of this specific implementation; it is not a measured operation count and should not be read as a precise prediction of wall-clock time.
- The 1000-volunteer scenario is included as required, but Bellman-Ford-based Min-Cost Max-Flow is not the most scalable approach for very large sparse flow graphs; if it had become impractically slow to run, this would be reported here explicitly rather than omitted (see the actual measured row above for its real timing).
- No JIT tiering/server GC configuration changes were made beyond process defaults; results may differ under other hosting configurations.

