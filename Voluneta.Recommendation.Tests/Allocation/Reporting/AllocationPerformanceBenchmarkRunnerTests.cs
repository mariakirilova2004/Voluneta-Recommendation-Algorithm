using Voluneta.Recommendation.Core.Algorithms.Allocation.Models;
using Voluneta.Recommendation.Core.Algorithms.Allocation.Reporting;

namespace Voluneta.Recommendation.Tests.Allocation.Reporting
{
    // Focused tests for the Algorithm 2 performance benchmark: scenario shape, deterministic
    // input generation, capacity constraints, and the exact graph complexity metrics (V, E, F,
    // FVE). Intentionally avoids strict timing assertions (e.g. "must complete under X ms") since
    // measured durations are environment-specific, and intentionally avoids running the full
    // seven-scenario benchmark (including the 1000-volunteer scenario) inside ordinary unit
    // tests - that is run separately via the `allocation-benchmark` console command. Does not
    // modify MinCostMaxFlowPriorityAllocator or GreedyPriorityAllocator.
    public class AllocationPerformanceBenchmarkRunnerTests
    {
        [Fact]
        public void BuildScenarios_ReturnsSevenScenarios_WithExpectedSizes()
        {
            var scenarios = AllocationPerformanceBenchmarkRunner.BuildScenarios();

            Assert.Equal(7, scenarios.Count);

            // Original four scenarios, unchanged.
            Assert.Equal(10, scenarios[0].VolunteerCount);
            Assert.Equal(5, scenarios[0].CauseCount);
            Assert.Equal(11, scenarios[0].Seed);

            Assert.Equal(25, scenarios[1].VolunteerCount);
            Assert.Equal(10, scenarios[1].CauseCount);
            Assert.Equal(22, scenarios[1].Seed);

            Assert.Equal(50, scenarios[2].VolunteerCount);
            Assert.Equal(15, scenarios[2].CauseCount);
            Assert.Equal(33, scenarios[2].Seed);

            Assert.Equal(100, scenarios[3].VolunteerCount);
            Assert.Equal(20, scenarios[3].CauseCount);
            Assert.Equal(44, scenarios[3].Seed);

            // New large-scale scenarios.
            Assert.Equal(250, scenarios[4].VolunteerCount);
            Assert.Equal(500, scenarios[5].VolunteerCount);
            Assert.Equal(1000, scenarios[6].VolunteerCount);
        }

        [Fact]
        public void BuildCoreScenarios_MatchesOriginalFourScenarioDefinitions()
        {
            var coreScenarios = AllocationPerformanceBenchmarkRunner.BuildCoreScenarios();

            Assert.Equal(4, coreScenarios.Count);
            Assert.Equal(10, coreScenarios[0].VolunteerCount);
            Assert.Equal(5, coreScenarios[0].CauseCount);
            Assert.Equal(25, coreScenarios[1].VolunteerCount);
            Assert.Equal(10, coreScenarios[1].CauseCount);
            Assert.Equal(50, coreScenarios[2].VolunteerCount);
            Assert.Equal(15, coreScenarios[2].CauseCount);
            Assert.Equal(100, coreScenarios[3].VolunteerCount);
            Assert.Equal(20, coreScenarios[3].CauseCount);
        }

        [Fact]
        public void BuildScenarios_IsDeterministic_AcrossRepeatedCalls()
        {
            var firstRun = AllocationPerformanceBenchmarkRunner.BuildScenarios();
            var secondRun = AllocationPerformanceBenchmarkRunner.BuildScenarios();

            Assert.Equal(firstRun.Count, secondRun.Count);

            for (int i = 0; i < firstRun.Count; i++)
            {
                Assert.Equal(firstRun[i].Name, secondRun[i].Name);
                Assert.Equal(firstRun[i].Seed, secondRun[i].Seed);
                Assert.Equal(firstRun[i].CandidateEdgeCount, secondRun[i].CandidateEdgeCount);

                Assert.Equal(firstRun[i].Candidates.Count, secondRun[i].Candidates.Count);
                for (int j = 0; j < firstRun[i].Candidates.Count; j++)
                {
                    Assert.Equal(firstRun[i].Candidates[j].VolunteerId, secondRun[i].Candidates[j].VolunteerId);
                    Assert.Equal(firstRun[i].Candidates[j].CauseId, secondRun[i].Candidates[j].CauseId);
                    Assert.Equal(firstRun[i].Candidates[j].CompatibilityScore, secondRun[i].Candidates[j].CompatibilityScore);
                }

                Assert.Equal(firstRun[i].Capacities.Count, secondRun[i].Capacities.Count);
                for (int j = 0; j < firstRun[i].Capacities.Count; j++)
                {
                    Assert.Equal(firstRun[i].Capacities[j].CauseId, secondRun[i].Capacities[j].CauseId);
                    Assert.Equal(firstRun[i].Capacities[j].RemainingPlaces, secondRun[i].Capacities[j].RemainingPlaces);
                }
            }
        }

        [Fact]
        public void BuildScenarios_EveryVolunteerHasAtLeastOneCandidate()
        {
            var scenarios = AllocationPerformanceBenchmarkRunner.BuildScenarios();

            foreach (var scenario in scenarios)
            {
                var volunteerIdsWithCandidates = scenario.Candidates.Select(c => c.VolunteerId).Distinct().Count();
                Assert.Equal(scenario.VolunteerCount, volunteerIdsWithCandidates);
            }
        }

        [Fact]
        public void BuildScenarios_HasNoDuplicateVolunteerCausePairs()
        {
            var scenarios = AllocationPerformanceBenchmarkRunner.BuildScenarios();

            foreach (var scenario in scenarios)
            {
                var pairs = scenario.Candidates.Select(c => (c.VolunteerId, c.CauseId)).ToList();
                Assert.Equal(pairs.Count, pairs.Distinct().Count());
            }
        }

        [Fact]
        public void Run_ProducesTwoRowsPerScenario_ForBothAlgorithms()
        {
            // Core scenarios only, to keep this test fast; the full seven-scenario benchmark
            // (including the 1000-volunteer scenario) is run separately via the console command.
            var scenarios = AllocationPerformanceBenchmarkRunner.BuildCoreScenarios();
            var rows = AllocationPerformanceBenchmarkRunner.Run(scenarios);

            Assert.Equal(scenarios.Count * 2, rows.Count);

            foreach (var scenario in scenarios)
            {
                var scenarioRows = rows.Where(r => r.ScenarioName == scenario.Name).ToList();
                Assert.Equal(2, scenarioRows.Count);
                Assert.Contains(scenarioRows, r => r.AlgorithmName == "Min-Cost Max-Flow");
                Assert.Contains(scenarioRows, r => r.AlgorithmName == "Greedy");
            }
        }

        [Fact]
        public void Run_ReportsNonNegativeTimingsAndRespectsCapacityConstraints()
        {
            // Use only the smallest scenario to keep this test fast; still exercises the full
            // measured path (warm-up + 5 repetitions) for both algorithms.
            var smallScenario = AllocationPerformanceBenchmarkRunner.BuildCoreScenarios()[0];
            var rows = AllocationPerformanceBenchmarkRunner.Run([smallScenario]);

            foreach (var row in rows)
            {
                // No strict timing thresholds asserted - only basic sanity checks that durations
                // are well-formed, since absolute timings are environment-specific.
                Assert.True(row.MedianMilliseconds >= 0);
                Assert.True(row.MeanMilliseconds >= 0);
                Assert.True(row.MinMilliseconds >= 0);
                Assert.True(row.MinMilliseconds <= row.MedianMilliseconds || row.Repetitions == 1);
                Assert.Equal(5, row.Repetitions);

                int totalCapacity = smallScenario.Capacities.Sum(c => c.RemainingPlaces);
                Assert.True(row.PrioritizedVolunteerCount <= totalCapacity);
                Assert.True(row.PrioritizedVolunteerCount <= smallScenario.VolunteerCount);

                Assert.True(row.CandidateEdgeCount >= 0);
                Assert.True(row.EligibleCandidateEdgeCount >= 0);
                Assert.True(row.EligibleCandidateEdgeCount <= row.CandidateEdgeCount);
                Assert.True(row.VertexCount >= 0);
                Assert.True(row.ForwardEdgeCount >= 0);
                Assert.True(row.FlowCount >= 0);
                Assert.True(row.Fve >= 0);
            }
        }

        [Fact]
        public void Run_FveEqualsFlowTimesVertexTimesEdge_ForEachRow()
        {
            var smallScenario = AllocationPerformanceBenchmarkRunner.BuildCoreScenarios()[0];
            var rows = AllocationPerformanceBenchmarkRunner.Run([smallScenario]);

            foreach (var row in rows)
            {
                long expectedFve = (long)row.FlowCount * row.VertexCount * row.ForwardEdgeCount;
                Assert.Equal(expectedFve, row.Fve);
            }
        }

        [Fact]
        public void Run_FlowCountMatchesMinCostMaxFlowPrioritizedCount()
        {
            var smallScenario = AllocationPerformanceBenchmarkRunner.BuildCoreScenarios()[0];
            var rows = AllocationPerformanceBenchmarkRunner.Run([smallScenario]);

            var mcmfRow = rows.Single(r => r.AlgorithmName == "Min-Cost Max-Flow");
            Assert.Equal(mcmfRow.FlowCount, mcmfRow.PrioritizedVolunteerCount);

            // Same F/V/E/FVE values are reported on both rows for a scenario.
            var greedyRow = rows.Single(r => r.AlgorithmName == "Greedy");
            Assert.Equal(mcmfRow.FlowCount, greedyRow.FlowCount);
            Assert.Equal(mcmfRow.VertexCount, greedyRow.VertexCount);
            Assert.Equal(mcmfRow.ForwardEdgeCount, greedyRow.ForwardEdgeCount);
            Assert.Equal(mcmfRow.Fve, greedyRow.Fve);
        }
    }

    public class AllocationGraphMetricsCalculatorTests
    {
        [Fact]
        public void Calculate_ReturnsZeroGraphMetrics_WhenNoValidCandidates()
        {
            var candidates = new List<RecommendationCandidate>
            {
                new("V1", "C1", 0.10, isEligible: true) // below threshold
            };
            var capacities = new List<CauseCapacity> { new("C1", 5) };

            var metrics = AllocationGraphMetricsCalculator.Calculate(candidates, capacities, threshold: 0.50);

            Assert.Equal(1, metrics.CandidatePairCount);
            Assert.Equal(0, metrics.EligibleCandidatePairCount);
            Assert.Equal(0, metrics.VertexCount);
            Assert.Equal(0, metrics.ForwardEdgeCount);
        }

        [Fact]
        public void Calculate_MatchesActualGraphConstructionRules_ForSimpleScenario()
        {
            // 2 volunteers, 2 causes, 3 eligible pairs, both causes have capacity.
            var candidates = new List<RecommendationCandidate>
            {
                new("V1", "C1", 0.80, isEligible: true),
                new("V1", "C2", 0.90, isEligible: true),
                new("V2", "C1", 0.70, isEligible: true)
            };
            var capacities = new List<CauseCapacity> { new("C1", 2), new("C2", 1) };

            var metrics = AllocationGraphMetricsCalculator.Calculate(candidates, capacities, threshold: 0.50);

            // V = 2 distinct volunteers + 2 positive-capacity causes + 2 (source, sink) = 6
            Assert.Equal(6, metrics.VertexCount);
            // E = 2 (source->volunteer) + 3 (volunteer->cause) + 2 (cause->sink) = 7
            Assert.Equal(7, metrics.ForwardEdgeCount);
            Assert.Equal(3, metrics.CandidatePairCount);
            Assert.Equal(3, metrics.EligibleCandidatePairCount);
        }

        [Fact]
        public void Calculate_ExcludesZeroCapacityCauses_FromVertexAndEdgeCounts()
        {
            var candidates = new List<RecommendationCandidate>
            {
                new("V1", "C1", 0.80, isEligible: true)
            };
            var capacities = new List<CauseCapacity> { new("C1", 1), new("C2", 0) };

            var metrics = AllocationGraphMetricsCalculator.Calculate(candidates, capacities, threshold: 0.50);

            // C2 has zero capacity, so it should not count toward V or E.
            // V = 1 volunteer + 1 cause + 2 = 4
            Assert.Equal(4, metrics.VertexCount);
            // E = 1 (source->volunteer) + 1 (volunteer->cause) + 1 (cause->sink) = 3
            Assert.Equal(3, metrics.ForwardEdgeCount);
        }
    }

    public class AllocationPerformanceReportGeneratorTests : IDisposable
    {
        private readonly string _outputDirectory;

        public AllocationPerformanceReportGeneratorTests()
        {
            _outputDirectory = Path.Combine(Path.GetTempPath(), "allocation_performance_tests_" + Guid.NewGuid());
        }

        [Fact]
        public void GenerateAndSave_WritesCsvAndMarkdownArtifacts_UsingProvidedScenarios()
        {
            // Use core scenarios only (not the full seven-scenario benchmark) to keep this test
            // fast; the full benchmark including the 1000-volunteer scenario is run separately
            // via the `allocation-benchmark` console command.
            var scenarios = AllocationPerformanceBenchmarkRunner.BuildCoreScenarios();
            var (returnedScenarios, rows) = AllocationPerformanceReportGenerator.GenerateAndSave(_outputDirectory, scenarios);

            Assert.Equal(scenarios.Count, returnedScenarios.Count);

            string csvPath = Path.Combine(_outputDirectory, "allocation_performance.csv");
            string reportPath = Path.Combine(_outputDirectory, "allocation_performance_report.md");

            Assert.True(File.Exists(csvPath));
            Assert.True(File.Exists(reportPath));

            string csv = File.ReadAllText(csvPath);
            var csvLines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            Assert.Equal("scenario,seed,volunteer_count,cause_count,candidate_pair_count,eligible_candidate_pair_count,vertex_count,forward_edge_count,flow_count,fve,threshold,algorithm,repetitions,median_ms,mean_ms,min_ms,prioritized_count", csvLines[0].TrimEnd('\r'));
            Assert.Equal(rows.Count, csvLines.Length - 1);

            string report = File.ReadAllText(reportPath);
            Assert.Contains("Min-Cost Max-Flow", report);
            Assert.Contains("Greedy", report);
            Assert.Contains("specific to this environment", report, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("does not claim", report, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(".NET runtime", report);
            Assert.Contains("FVE", report);
            Assert.Contains("O(F x V x E)", report);

            foreach (var scenario in scenarios)
            {
                Assert.Contains(scenario.Name, report);
            }
        }

        public void Dispose()
        {
            if (Directory.Exists(_outputDirectory))
            {
                Directory.Delete(_outputDirectory, recursive: true);
            }
        }
    }
}

