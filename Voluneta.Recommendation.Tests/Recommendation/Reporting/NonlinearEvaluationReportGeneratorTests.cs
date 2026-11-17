using Voluneta.Recommendation.Core.Algorithms.Recommendation.Reporting;

namespace Voluneta.Recommendation.Tests.Recommendation.Reporting
{
    public class NonlinearEvaluationReportGeneratorTests
    {
        [Fact]
        public void GenerateAndSave_CreatesSeparateArtifacts_WithoutTouchingExperiment1Files()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "NonlinearEvalTests_" + Guid.NewGuid().ToString("N"));

            try
            {
                // Seed with an Experiment 1 artifact to confirm it is left untouched.
                Directory.CreateDirectory(tempDir);
                string experiment1RunsPath = Path.Combine(tempDir, "neural_evaluation_runs.csv");
                File.WriteAllText(experiment1RunsPath, "untouched-experiment-1-content");

                var (runs, summary) = NonlinearEvaluationReportGenerator.GenerateAndSave(tempDir);

                Assert.Equal(15, runs.Count);
                Assert.Equal(3, summary.Count);

                Assert.True(File.Exists(Path.Combine(tempDir, "nonlinear_evaluation_runs.csv")));
                Assert.True(File.Exists(Path.Combine(tempDir, "nonlinear_evaluation_summary.csv")));
                Assert.True(File.Exists(Path.Combine(tempDir, "nonlinear_evaluation_report.md")));

                // Experiment 1 artifact must remain exactly as seeded.
                Assert.Equal("untouched-experiment-1-content", File.ReadAllText(experiment1RunsPath));
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, recursive: true);
                }
            }
        }

        [Fact]
        public void BuildRunsCsv_IncludesExperimentSeedModelAndMetrics()
        {
            var runs = new List<(int Seed, Voluneta.Recommendation.Core.Algorithms.Recommendation.Evaluation.EvaluationResult Result)>
            {
                (42, new Voluneta.Recommendation.Core.Algorithms.Recommendation.Evaluation.EvaluationResult("Neural Network", 0.1, 0.2, 150))
            };

            string csv = NonlinearEvaluationReportGenerator.BuildRunsCsv(runs);

            Assert.Contains("experiment,seed,model,test_count,mae,rmse", csv);
            Assert.Contains("42", csv);
            Assert.Contains("Neural Network", csv);
            Assert.Contains("150", csv);
        }
    }
}
