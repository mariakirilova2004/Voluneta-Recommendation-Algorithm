using System.Globalization;
using Voluneta_Recommendation_Algorithm.Models;

namespace Voluneta_Recommendation_Algorithm.DemoData
{
    // Loads the already-generated Experiment 1/2 CSV results so the dashboard can just display
    // them. Does NOT retrain anything - it just reads whatever evaluate / evaluate-nonlinear
    // already wrote into ExperimentResults/.
    public sealed class NeuralEvaluationArtifactLoader
    {
        private const string ExperimentResultsRelativePath = "ExperimentResults";

        private readonly string experimentResultsDirectory;

        public NeuralEvaluationArtifactLoader(string contentRootPath)
        {
            if (string.IsNullOrWhiteSpace(contentRootPath))
            {
                throw new ArgumentException("Content root path must be provided.", nameof(contentRootPath));
            }

            experimentResultsDirectory = Path.Combine(contentRootPath, ExperimentResultsRelativePath);
        }

        public const string Experiment1Formula =
            "y = 0.10*CategoryHistoryMatch + 0.10*DayAvailableMatch + 0.10*TimeAvailableMatch + 0.15*LocationMatch " +
            "+ 0.15*SkillMatch + 0.10*ExperienceMatch + 0.10*ColleagueMatch + 0.20*(InterestMatch*LocationMatch)";

        public const string Experiment2Formula =
            "y = 0.10*CategoryHistoryMatch + 0.10*ColleagueMatch + 0.25*(InterestMatch*LocationMatch) " +
            "+ 0.20*(DayAvailableMatch*TimeAvailableMatch) + 0.20*(SkillMatch*ExperienceMatch) + 0.15*(LocationMatch*SkillMatch)";

        public NeuralEvaluationViewModel Load(string selectedExperiment)
        {
            bool isExperiment2 = string.Equals(selectedExperiment, "experiment2", StringComparison.OrdinalIgnoreCase);

            string runsFileName = isExperiment2 ? "nonlinear_evaluation_runs.csv" : "neural_evaluation_runs.csv";
            string summaryFileName = isExperiment2 ? "nonlinear_evaluation_summary.csv" : "neural_evaluation_summary.csv";

            string runsPath = Path.Combine(experimentResultsDirectory, runsFileName);
            string summaryPath = Path.Combine(experimentResultsDirectory, summaryFileName);

            string title = isExperiment2
                ? "Experiment 2 - Strongly Nonlinear Synthetic Target"
                : "Experiment 1 - Original Synthetic Target";

            string formula = isExperiment2 ? Experiment2Formula : Experiment1Formula;

            if (!File.Exists(runsPath) || !File.Exists(summaryPath))
            {
                return new NeuralEvaluationViewModel
                {
                    SelectedExperiment = isExperiment2 ? "experiment2" : "experiment1",
                    ExperimentTitle = title,
                    TargetFormula = formula,
                    Summary = [],
                    Runs = [],
                    Interpretation = string.Empty,
                    ArtifactsFound = false,
                    ArtifactsMissingMessage =
                        $"Evaluation artifacts not found under '{experimentResultsDirectory}'. Run the ModelTraining " +
                        $"console app's '{(isExperiment2 ? "evaluate-nonlinear" : "evaluate")}' command to generate them."
                };
            }

            var runs = ParseRuns(runsPath);
            var summary = ParseSummary(summaryPath);

            string interpretation = BuildInterpretation(summary);

            return new NeuralEvaluationViewModel
            {
                SelectedExperiment = isExperiment2 ? "experiment2" : "experiment1",
                ExperimentTitle = title,
                TargetFormula = formula,
                Summary = summary,
                Runs = runs,
                Interpretation = interpretation,
                ArtifactsFound = true,
                ArtifactsMissingMessage = string.Empty
            };
        }

        private static string BuildInterpretation(IReadOnlyList<NeuralEvaluationModelSummaryViewModel> summary)
        {
            var linear = summary.FirstOrDefault(m => m.ModelName == "Linear Score Baseline");
            var neural = summary.FirstOrDefault(m => m.ModelName == "Neural Network");

            if (linear == null || neural == null)
            {
                return "Synthetic evaluation results loaded. Not enough model rows found to compare Linear Regression and the Neural Network directly.";
            }

            double diff = linear.MeanMAE - neural.MeanMAE;

            string direction = diff > 0.0001
                ? $"the Neural Network has a lower (better) mean MAE by {diff:F4} (normalized)"
                : diff < -0.0001
                    ? $"the Neural Network has a higher (worse) mean MAE by {Math.Abs(diff):F4} (normalized)"
                    : "the Neural Network and Linear Regression have essentially the same mean MAE";

            return $"Synthetic evaluation results: {direction} across the 5 seeds, with Neural Network std MAE of " +
                   $"{neural.StdMAE:F4} vs Linear Score Baseline std MAE of {linear.StdMAE:F4}. No statistical " +
                   "significance test has been applied to this difference.";
        }

        private static List<NeuralEvaluationRunViewModel> ParseRuns(string path)
        {
            var result = new List<NeuralEvaluationRunViewModel>();
            var lines = File.ReadAllLines(path);

            // header may be either "seed,model,test_count,mae,rmse,mae_rating_scale,rmse_rating_scale"
            // (Experiment 1) or "experiment,seed,model,test_count,mae,rmse,mae_rating_scale,rmse_rating_scale"
            // (Experiment 2). Detect by header column count.
            if (lines.Length == 0)
            {
                return result;
            }

            var header = SplitCsvLine(lines[0]);
            int experimentOffset = header.Length > 0 && header[0] == "experiment" ? 1 : 0;

            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i]))
                {
                    continue;
                }

                var fields = SplitCsvLine(lines[i]);

                int seed = int.Parse(fields[experimentOffset + 0], CultureInfo.InvariantCulture);
                string model = fields[experimentOffset + 1];
                int testCount = int.Parse(fields[experimentOffset + 2], CultureInfo.InvariantCulture);
                double mae = double.Parse(fields[experimentOffset + 3], CultureInfo.InvariantCulture);
                double rmse = double.Parse(fields[experimentOffset + 4], CultureInfo.InvariantCulture);
                double maeRating = double.Parse(fields[experimentOffset + 5], CultureInfo.InvariantCulture);
                double rmseRating = double.Parse(fields[experimentOffset + 6], CultureInfo.InvariantCulture);

                result.Add(new NeuralEvaluationRunViewModel
                {
                    Seed = seed,
                    ModelName = model,
                    TestCount = testCount,
                    MAE = mae,
                    RMSE = rmse,
                    MAERatingScale = maeRating,
                    RMSERatingScale = rmseRating
                });
            }

            return result;
        }

        private static List<NeuralEvaluationModelSummaryViewModel> ParseSummary(string path)
        {
            var result = new List<NeuralEvaluationModelSummaryViewModel>();
            var lines = File.ReadAllLines(path);

            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i]))
                {
                    continue;
                }

                var fields = SplitCsvLine(lines[i]);

                result.Add(new NeuralEvaluationModelSummaryViewModel
                {
                    ModelName = fields[0],
                    Runs = int.Parse(fields[1], CultureInfo.InvariantCulture),
                    MeanMAE = double.Parse(fields[2], CultureInfo.InvariantCulture),
                    StdMAE = double.Parse(fields[3], CultureInfo.InvariantCulture),
                    MeanRMSE = double.Parse(fields[4], CultureInfo.InvariantCulture),
                    StdRMSE = double.Parse(fields[5], CultureInfo.InvariantCulture),
                    MeanMAERatingScale = double.Parse(fields[6], CultureInfo.InvariantCulture),
                    MeanRMSERatingScale = double.Parse(fields[7], CultureInfo.InvariantCulture)
                });
            }

            return result;
        }

        private static string[] SplitCsvLine(string line)
        {
            // Model names in this dataset never contain commas, so a simple split is sufficient.
            return line.Split(',');
        }
    }
}
