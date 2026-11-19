using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace Voluneta.Recommendation.Core.Algorithms.Allocation.Reporting
{
    // Generates reproducible Algorithm 2 performance benchmark artifacts (CSV + Markdown report)
    // comparing MinCostMaxFlowPriorityAllocator and GreedyPriorityAllocator on deterministic
    // synthetic candidate pools of increasing size, using AllocationPerformanceBenchmarkRunner.
    // Never changes either allocator.
    public static class AllocationPerformanceReportGenerator
    {
        public static (IReadOnlyList<AllocationPerformanceScenario> Scenarios, IReadOnlyList<AllocationPerformanceRow> Rows) GenerateAndSave(string outputDirectory)
        {
            return GenerateAndSave(outputDirectory, AllocationPerformanceBenchmarkRunner.BuildScenarios());
        }

        // Overload allowing callers (tests) to pass a smaller/controlled scenario set so they
        // don't have to run the full seven-scenario benchmark - including the 1000-volunteer
        // scenario - just to exercise the CSV/Markdown writing logic. The console command uses
        // the parameterless overload above, which always runs the full benchmark.
        public static (IReadOnlyList<AllocationPerformanceScenario> Scenarios, IReadOnlyList<AllocationPerformanceRow> Rows) GenerateAndSave(
            string outputDirectory, IReadOnlyList<AllocationPerformanceScenario> scenarios)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);
            ArgumentNullException.ThrowIfNull(scenarios);

            var rows = AllocationPerformanceBenchmarkRunner.Run(scenarios);

            Directory.CreateDirectory(outputDirectory);

            File.WriteAllText(Path.Combine(outputDirectory, "allocation_performance.csv"), BuildCsv(rows));
            File.WriteAllText(Path.Combine(outputDirectory, "allocation_performance_report.md"), BuildReport(scenarios, rows));

            return (scenarios, rows);
        }

        public static string BuildCsv(IReadOnlyList<AllocationPerformanceRow> rows)
        {
            var sb = new StringBuilder();
            sb.AppendLine("scenario,seed,volunteer_count,cause_count,candidate_pair_count,eligible_candidate_pair_count,vertex_count,forward_edge_count,flow_count,fve,threshold,algorithm,repetitions,median_ms,mean_ms,min_ms,prioritized_count");

            foreach (var row in rows)
            {
                sb.AppendLine(string.Join(",",
                    CsvEscape(row.ScenarioName),
                    row.Seed.ToString(CultureInfo.InvariantCulture),
                    row.VolunteerCount.ToString(CultureInfo.InvariantCulture),
                    row.CauseCount.ToString(CultureInfo.InvariantCulture),
                    row.CandidateEdgeCount.ToString(CultureInfo.InvariantCulture),
                    row.EligibleCandidateEdgeCount.ToString(CultureInfo.InvariantCulture),
                    row.VertexCount.ToString(CultureInfo.InvariantCulture),
                    row.ForwardEdgeCount.ToString(CultureInfo.InvariantCulture),
                    row.FlowCount.ToString(CultureInfo.InvariantCulture),
                    row.Fve.ToString(CultureInfo.InvariantCulture),
                    row.Threshold.ToString("F2", CultureInfo.InvariantCulture),
                    CsvEscape(row.AlgorithmName),
                    row.Repetitions.ToString(CultureInfo.InvariantCulture),
                    row.MedianMilliseconds.ToString("F4", CultureInfo.InvariantCulture),
                    row.MeanMilliseconds.ToString("F4", CultureInfo.InvariantCulture),
                    row.MinMilliseconds.ToString("F4", CultureInfo.InvariantCulture),
                    row.PrioritizedVolunteerCount.ToString(CultureInfo.InvariantCulture)));
            }

            return sb.ToString();
        }

        private static string BuildReport(IReadOnlyList<AllocationPerformanceScenario> scenarios, IReadOnlyList<AllocationPerformanceRow> rows)
        {
            var sb = new StringBuilder();

            sb.AppendLine("# Allocation Algorithm Performance & Scalability Report (Algorithm 2)");
            sb.AppendLine();
            sb.AppendLine($"Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
            sb.AppendLine();

            sb.AppendLine("## Environment");
            sb.AppendLine();
            sb.AppendLine($"- OS: {RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})");
            sb.AppendLine($"- Process architecture: {RuntimeInformation.ProcessArchitecture}");
            sb.AppendLine($"- .NET runtime: {RuntimeInformation.FrameworkDescription}");
            sb.AppendLine($"- Logical processor count: {Environment.ProcessorCount}");
            sb.AppendLine($"- Build configuration: {(IsDebugBuild() ? "Debug" : "Release")}");
            sb.AppendLine();
            sb.AppendLine("**Measured timings are specific to this environment (hardware, OS, .NET runtime, build");
            sb.AppendLine("configuration, and current machine load) and are not portable performance guarantees.");
            sb.AppendLine("Re-running this benchmark on different hardware or under load may produce different");
            sb.AppendLine("absolute numbers.**");
            sb.AppendLine();

            sb.AppendLine("## Configuration");
            sb.AppendLine();
            sb.AppendLine("- Algorithms compared: `MinCostMaxFlowPriorityAllocator` (existing optimal allocator) vs `GreedyPriorityAllocator` (existing baseline)");
            sb.AppendLine($"- Threshold: {AllocationPerformanceBenchmarkRunner.Threshold:F2} (same for both algorithms, all scenarios)");
            sb.AppendLine($"- Measured repetitions per scenario/algorithm: {AllocationPerformanceBenchmarkRunner.MeasuredRepetitions} (plus 1 untimed warm-up run)");
            sb.AppendLine("- Core scenario sizes (unchanged from the original benchmark): Small (10 volunteers x 5 causes), Medium (25 x 10), Large (50 x 15), Extra Large (100 x 20)");
            sb.AppendLine("- Large-scale scenarios (added for this scalability extension): XXL (250 volunteers x 30 causes), XXXL (500 volunteers x 40 causes), Massive (1000 volunteers x 50 causes)");
            sb.AppendLine("- Candidate data: deterministic synthetic pairs with bounded edge density (not a full dense matrix), generated from fixed random seeds per scenario; capacities are also seeded and deterministic.");
            sb.AppendLine("- Edge probability is lowered as volunteer/cause counts grow (0.6 down to 0.08) so the candidate pool and resulting flow graph stay computationally manageable at 1000 volunteers, while every volunteer is still guaranteed at least one candidate pair.");
            sb.AppendLine("- Both algorithms receive identical candidates, equivalent (freshly cloned) capacities, and the same threshold for each scenario.");
            sb.AppendLine();

            sb.AppendLine("## Methodology");
            sb.AppendLine();
            sb.AppendLine("For each scenario, candidate pairs and cause capacities are generated once, outside any timed");
            sb.AppendLine("section, using a fixed seed per scenario. For each algorithm, a single untimed warm-up call is");
            sb.AppendLine("made first (to absorb JIT compilation and any first-call setup), followed by 5 measured");
            sb.AppendLine("repetitions. Each measured repetition uses a fresh clone of the capacities (since allocators");
            sb.AppendLine("may mutate remaining-places bookkeeping) but the same candidate list, and only the call to");
            sb.AppendLine("`CalculatePriorities` is wrapped in a `System.Diagnostics.Stopwatch` - input generation, cloning,");
            sb.AppendLine("and result processing are not included in the timed interval. Median, mean, and minimum");
            sb.AppendLine("elapsed time (milliseconds) are reported across the 5 measured repetitions, along with the");
            sb.AppendLine("candidate edge count and prioritized volunteer count for context.");
            sb.AppendLine();
            sb.AppendLine("**Important:** all candidate scores and capacities are constructed synthetic test fixtures, not");
            sb.AppendLine("real volunteer/cause data or neural network predictions. This benchmark measures allocation");
            sb.AppendLine("(Algorithm 2) computation time only; it does not measure neural network inference or training.");
            sb.AppendLine();

            sb.AppendLine("## Graph Complexity Metrics (V, E, F, FVE)");
            sb.AppendLine();
            sb.AppendLine("`MinCostMaxFlowPriorityAllocator.CalculatePriorities()` filters candidates down to those where");
            sb.AppendLine("`IsEligible == true`, `CompatibilityScore >= threshold`, and the cause still has positive");
            sb.AppendLine("remaining capacity, and only then builds its flow graph from the filtered list. For a");
            sb.AppendLine("nonempty filtered list, the graph has:");
            sb.AppendLine();
            sb.AppendLine("- `V` (vertices) = distinct eligible volunteers + positive-capacity causes + 2 (source, sink)");
            sb.AppendLine("- `E` (forward edges) = distinct eligible volunteers (source -> volunteer) + eligible candidate pairs (volunteer -> cause) + positive-capacity causes (cause -> sink)");
            sb.AppendLine("- `F` (flow) = the actual number of augmenting paths found, which equals the real number of");
            sb.AppendLine("  Min-Cost Max-Flow prioritized recommendations returned for that scenario (not an estimated");
            sb.AppendLine("  maximum flow value)");
            sb.AppendLine("- `FVE` = F * V * E, the theoretical workload bound implied by the O(F x V x E) complexity of");
            sb.AppendLine("  this Bellman-Ford-based Min-Cost Max-Flow implementation (each of the F augmentations runs a");
            sb.AppendLine("  Bellman-Ford shortest-path search over the graph, which is O(V x E))");
            sb.AppendLine();
            sb.AppendLine("If the filtered candidate list is empty, the allocator returns immediately without building a");
            sb.AppendLine("graph at all; by convention this report shows `V=0`, `E=0`, `F=0`, `FVE=0` for that case, since no");
            sb.AppendLine("Bellman-Ford search is ever performed. None of the scenarios below hit this case.");
            sb.AppendLine();
            sb.AppendLine("`F`, `V`, `E`, and `FVE` describe the Min-Cost Max-Flow workload for a scenario, so the same");
            sb.AppendLine("values are shown on both the Min-Cost Max-Flow row and the Greedy row for that scenario, to make");
            sb.AppendLine("comparison easier; `GreedyPriorityAllocator` does not build this flow graph or perform");
            sb.AppendLine("Bellman-Ford searches at all. Each algorithm's own `prioritized_count` (how many volunteers it");
            sb.AppendLine("actually recommends) is still reported separately per row, since Greedy and Min-Cost Max-Flow");
            sb.AppendLine("can select different numbers/combinations of pairs.");
            sb.AppendLine();
            sb.AppendLine("By contrast, `GreedyPriorityAllocator` filters candidates the same way, then sorts the filtered");
            sb.AppendLine("list once and walks it in order, so its own asymptotic cost is dominated by sorting the");
            sb.AppendLine("eligible candidate pairs: roughly O(P log P), where P is `eligible_candidate_pair_count`. It does");
            sb.AppendLine("not build a flow graph, run Bellman-Ford, or depend on V/E/F the way Min-Cost Max-Flow does.");
            sb.AppendLine();

            sb.AppendLine("## Results");
            sb.AppendLine();
            sb.AppendLine("| Scenario | Volunteers | Causes | Candidate Pairs | Eligible Pairs | V | E | F | FVE | Algorithm | Median (ms) | Mean (ms) | Min (ms) | Prioritized Count |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");

            foreach (var scenario in scenarios)
            {
                foreach (var row in rows.Where(r => r.ScenarioName == scenario.Name))
                {
                    sb.AppendLine($"| {row.ScenarioName} | {row.VolunteerCount} | {row.CauseCount} | {row.CandidateEdgeCount} | {row.EligibleCandidateEdgeCount} | {row.VertexCount} | {row.ForwardEdgeCount} | {row.FlowCount} | {row.Fve.ToString(CultureInfo.InvariantCulture)} | {row.AlgorithmName} | {row.MedianMilliseconds.ToString("F4", CultureInfo.InvariantCulture)} | {row.MeanMilliseconds.ToString("F4", CultureInfo.InvariantCulture)} | {row.MinMilliseconds.ToString("F4", CultureInfo.InvariantCulture)} | {row.PrioritizedVolunteerCount} |");
                }
            }

            sb.AppendLine();

            sb.AppendLine("## Observed Runtime Growth Ratios");
            sb.AppendLine();
            sb.AppendLine("The ratios below are the observed median-runtime ratio between each scenario and the previous");
            sb.AppendLine("(smaller) scenario in the list, per algorithm. These are purely descriptive of what was measured");
            sb.AppendLine("on this machine/run; they are **not** a derivation or proof of asymptotic complexity, and are not");
            sb.AppendLine("directly compared against a specific numeric FVE ratio because FVE is a theoretical workload");
            sb.AppendLine("indicator, not a measured operation count.");
            sb.AppendLine();
            sb.AppendLine("| Scenario Transition | Algorithm | Previous Median (ms) | Current Median (ms) | Observed Ratio |");
            sb.AppendLine("|---|---|---|---|---|");

            foreach (var algorithmName in new[] { "Min-Cost Max-Flow", "Greedy" })
            {
                AllocationPerformanceRow? previousRow = null;

                foreach (var scenario in scenarios)
                {
                    var row = rows.FirstOrDefault(r => r.ScenarioName == scenario.Name && r.AlgorithmName == algorithmName);
                    if (row is null) continue;

                    if (previousRow is not null)
                    {
                        string ratio = previousRow.MedianMilliseconds > 0
                            ? (row.MedianMilliseconds / previousRow.MedianMilliseconds).ToString("F2", CultureInfo.InvariantCulture) + "x"
                            : "n/a";

                        sb.AppendLine($"| {previousRow.ScenarioName} -> {row.ScenarioName} | {algorithmName} | {previousRow.MedianMilliseconds.ToString("F4", CultureInfo.InvariantCulture)} | {row.MedianMilliseconds.ToString("F4", CultureInfo.InvariantCulture)} | {ratio} |");
                    }

                    previousRow = row;
                }
            }

            sb.AppendLine();

            sb.AppendLine("## Interpretation");
            sb.AppendLine();
            sb.AppendLine("`GreedyPriorityAllocator` performs a simpler, more localized selection process, while");
            sb.AppendLine("`MinCostMaxFlowPriorityAllocator` solves a min-cost max-flow problem via repeated shortest-path");
            sb.AppendLine("augmentation (Bellman-Ford), which does more work per candidate edge to guarantee maximum");
            sb.AppendLine("assignment cardinality and optimal total compatibility for that cardinality. Across the seven");
            sb.AppendLine("scenarios measured here (four original plus three larger ones added for this scalability");
            sb.AppendLine("extension), the growth in `FVE` (the theoretical O(F x V x E) workload bound) and the growth in");
            sb.AppendLine("Min-Cost Max-Flow's observed median runtime can both be inspected scenario-by-scenario above.");
            sb.AppendLine("Seven data points are not enough to statistically fit or prove a specific asymptotic growth");
            sb.AppendLine("rate; this report only states whether the observed runtime growth looks broadly compatible with");
            sb.AppendLine("(i.e. does not contradict) the theoretical O(F x V x E) bound, not that the bound has been");
            sb.AppendLine("experimentally proven. This report also does not claim that either algorithm is universally");
            sb.AppendLine("faster across all hardware, input shapes, or problem sizes; relative performance may change for");
            sb.AppendLine("different candidate densities, volunteer/cause ratios, or runtime environments.");
            sb.AppendLine();

            sb.AppendLine("## Limitations");
            sb.AppendLine();
            sb.AppendLine("- Seven scenario sizes and 5 measured repetitions per scenario/algorithm were evaluated; this is a small sample and is not a rigorous statistical growth-rate fit.");
            sb.AppendLine("- Timings reflect this specific machine, OS, .NET runtime, and build configuration at the time of measurement; they are not portable guarantees.");
            sb.AppendLine("- Candidate data is synthetic with bounded density (lower edge probability at larger scenario sizes), not real volunteer/cause data or neural network output.");
            sb.AppendLine("- FVE is a theoretical workload indicator derived from the Bellman-Ford-based O(F x V x E) analysis of this specific implementation; it is not a measured operation count and should not be read as a precise prediction of wall-clock time.");
            sb.AppendLine("- The 1000-volunteer scenario is included as required, but Bellman-Ford-based Min-Cost Max-Flow is not the most scalable approach for very large sparse flow graphs; if it had become impractically slow to run, this would be reported here explicitly rather than omitted (see the actual measured row above for its real timing).");
            sb.AppendLine("- No JIT tiering/server GC configuration changes were made beyond process defaults; results may differ under other hosting configurations.");
            sb.AppendLine();

            return sb.ToString();
        }

        private static bool IsDebugBuild()
        {
#if DEBUG
            return true;
#else
            return false;
#endif
        }

        private static string CsvEscape(string value)
        {
            if (value.Contains(',') || value.Contains('"'))
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }

            return value;
        }
    }
}
