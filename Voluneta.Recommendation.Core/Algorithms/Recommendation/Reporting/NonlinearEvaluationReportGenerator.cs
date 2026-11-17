using System.Globalization;
using System.Text;
using Voluneta.Recommendation.Core.Algorithms.Recommendation.Evaluation;
using Voluneta.Recommendation.Core.Algorithms.Recommendation.Experiments;
using Voluneta.Recommendation.Core.Algorithms.Recommendation.Training;

namespace Voluneta.Recommendation.Core.Algorithms.Recommendation.Reporting
{
    // Same idea as NeuralEvaluationReportGenerator but for Experiment 2 - writes its own files
    // (nonlinear_evaluation_*.csv/.md) so it never overwrites the Experiment 1 results.
    public static class NonlinearEvaluationReportGenerator
    {
        private static readonly int[] Seeds = [1, 7, 42, 123, 2026];
        private const int SampleCount = 1000;

        public static (IReadOnlyList<EvaluationResult> Runs, IReadOnlyList<ModelStatistics> Summary) GenerateAndSave(string outputDirectory)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);

            var seededRuns = RunAllSeedsWithSeed();
            var runs = seededRuns.Select(r => r.Result).ToList();
            var summary = StatisticsCalculator.Calculate(runs);

            Directory.CreateDirectory(outputDirectory);

            File.WriteAllText(Path.Combine(outputDirectory, "nonlinear_evaluation_runs.csv"), BuildRunsCsv(seededRuns));
            File.WriteAllText(Path.Combine(outputDirectory, "nonlinear_evaluation_summary.csv"), BuildSummaryCsv(summary));
            File.WriteAllText(Path.Combine(outputDirectory, "nonlinear_evaluation_report.md"), BuildReport(seededRuns, summary));

            return (runs, summary);
        }

        private static IReadOnlyList<(int Seed, EvaluationResult Result)> RunAllSeedsWithSeed()
        {
            var runs = new List<(int Seed, EvaluationResult Result)>();

            foreach (int seed in Seeds)
            {
                var results = NonlinearModelComparisonExperiment.Run(sampleCount: SampleCount, seed: seed);

                foreach (var result in results)
                {
                    runs.Add((seed, result));
                }
            }

            return runs;
        }

        public static string BuildRunsCsv(IReadOnlyList<(int Seed, EvaluationResult Result)> runs)
        {
            var sb = new StringBuilder();
            sb.AppendLine("experiment,seed,model,test_count,mae,rmse,mae_rating_scale,rmse_rating_scale");

            foreach (var (seed, result) in runs)
            {
                sb.AppendLine(string.Join(",",
                    "Experiment 2 - Strongly Nonlinear",
                    seed.ToString(CultureInfo.InvariantCulture),
                    CsvEscape(result.ModelName),
                    result.SampleCount.ToString(CultureInfo.InvariantCulture),
                    result.MAE.ToString("F6", CultureInfo.InvariantCulture),
                    result.RMSE.ToString("F6", CultureInfo.InvariantCulture),
                    result.MAEOnRatingScale.ToString("F6", CultureInfo.InvariantCulture),
                    result.RMSEOnRatingScale.ToString("F6", CultureInfo.InvariantCulture)));
            }

            return sb.ToString();
        }

        private static string BuildSummaryCsv(IReadOnlyList<ModelStatistics> summary)
        {
            var sb = new StringBuilder();
            sb.AppendLine("model,runs,mean_mae,std_mae,mean_rmse,std_rmse,mean_mae_rating_scale,mean_rmse_rating_scale");

            foreach (var model in summary)
            {
                sb.AppendLine(string.Join(",",
                    CsvEscape(model.ModelName),
                    model.RunCount.ToString(CultureInfo.InvariantCulture),
                    model.MeanMAE.ToString("F6", CultureInfo.InvariantCulture),
                    model.StdMAE.ToString("F6", CultureInfo.InvariantCulture),
                    model.MeanRMSE.ToString("F6", CultureInfo.InvariantCulture),
                    model.StdRMSE.ToString("F6", CultureInfo.InvariantCulture),
                    model.MeanMAEOnRatingScale.ToString("F6", CultureInfo.InvariantCulture),
                    model.MeanRMSEOnRatingScale.ToString("F6", CultureInfo.InvariantCulture)));
            }

            return sb.ToString();
        }

        private static string BuildReport(IReadOnlyList<(int Seed, EvaluationResult Result)> runs, IReadOnlyList<ModelStatistics> summary)
        {
            var sb = new StringBuilder();

            sb.AppendLine("# Experiment 2 - Strongly Nonlinear Synthetic Target - Evaluation Report");
            sb.AppendLine();
            sb.AppendLine($"Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
            sb.AppendLine();

            sb.AppendLine("## Target formula");
            sb.AppendLine();
            sb.AppendLine($"`{NonlinearSyntheticTargetGenerator.FormulaDescription}`");
            sb.AppendLine();
            sb.AppendLine("This differs from Experiment 1's target (`SyntheticTargetGenerator`), which is mostly a linear");
            sb.AppendLine("combination of the 8 features plus a single interaction term. Experiment 2 is dominated by");
            sb.AppendLine("four pairwise interaction terms, so it is structurally harder for a purely linear model to fit.");
            sb.AppendLine();

            sb.AppendLine("## Configuration");
            sb.AppendLine();
            sb.AppendLine($"- Synthetic samples per run: {SampleCount}");
            sb.AppendLine($"- Seeds: {string.Join(", ", Seeds)}");
            sb.AppendLine("- Dataset split: 70% training / 15% validation / 15% testing (existing `DatasetSplitter` defaults)");
            sb.AppendLine("- Models compared: Mean Rating Baseline, Linear Score Baseline, Custom Neural Network (8->16->8->1)");
            sb.AppendLine("- Same feature distributions, noise process, rating rounding, and training defaults as Experiment 1");
            sb.AppendLine("  (reused via `SyntheticDatasetGenerator`'s target-function overload and `ModelComparisonExperiment`'s");
            sb.AppendLine("  target-function overload); only the target-scoring function differs.");
            sb.AppendLine();

            sb.AppendLine("## Methodology");
            sb.AppendLine();
            sb.AppendLine("For each seed, a fresh synthetic dataset is generated with the nonlinear target above and split");
            sb.AppendLine("into training/validation/testing subsets using the existing `SyntheticDatasetGenerator`/");
            sb.AppendLine("`DatasetSplitter`. Each model is fit only on the training subset and evaluated once on the held-out");
            sb.AppendLine("testing subset via the existing `ModelEvaluator`. Both learned models (Linear Score Baseline and");
            sb.AppendLine("Neural Network) use identical training/testing data for a given seed. No model or hyperparameter");
            sb.AppendLine("selection is performed using the test subset.");
            sb.AppendLine();
            sb.AppendLine("**Important:** All rating targets used here are synthetically generated by");
            sb.AppendLine("`NonlinearSyntheticTargetGenerator`/`SyntheticDatasetGenerator`, not collected from real volunteers.");
            sb.AppendLine("Results describe how well each model fits this synthetic data-generating process, not real-world");
            sb.AppendLine("volunteer satisfaction.");
            sb.AppendLine();

            sb.AppendLine("## Results");
            sb.AppendLine();
            sb.AppendLine("### Per-run results");
            sb.AppendLine();
            sb.AppendLine("| Seed | Model | Test Count | MAE (normalized) | RMSE (normalized) | MAE (1-10 scale) | RMSE (1-10 scale) |");
            sb.AppendLine("|---|---|---|---|---|---|---|");

            foreach (var (seed, result) in runs)
            {
                sb.AppendLine($"| {seed} | {result.ModelName} | {result.SampleCount} | {result.MAE:F4} | {result.RMSE:F4} | {result.MAEOnRatingScale:F4} | {result.RMSEOnRatingScale:F4} |");
            }

            sb.AppendLine();
            sb.AppendLine("### Summary across seeds");
            sb.AppendLine();
            sb.AppendLine("| Model | Runs | Mean MAE (normalized) | Std MAE | Mean RMSE (normalized) | Std RMSE | Mean MAE (1-10 scale) | Mean RMSE (1-10 scale) |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|");

            foreach (var model in summary)
            {
                sb.AppendLine($"| {model.ModelName} | {model.RunCount} | {model.MeanMAE:F4} | {model.StdMAE:F4} | {model.MeanRMSE:F4} | {model.StdRMSE:F4} | {model.MeanMAEOnRatingScale:F4} | {model.MeanRMSEOnRatingScale:F4} |");
            }

            sb.AppendLine();

            sb.AppendLine("## Interpretation: does the neural network outperform Linear Regression?");
            sb.AppendLine();

            var linear = summary.FirstOrDefault(m => m.ModelName == "Linear Score Baseline");
            var neural = summary.FirstOrDefault(m => m.ModelName == "Neural Network");
            var meanBaseline = summary.FirstOrDefault(m => m.ModelName == "Mean Rating Baseline");
            var best = summary.OrderBy(m => m.MeanMAE).First();

            sb.AppendLine($"Across the {Seeds.Length} seeds evaluated, **{best.ModelName}** achieved the lowest mean MAE");
            sb.AppendLine($"({best.MeanMAE:F4} normalized, {best.MeanMAEOnRatingScale:F4} on the 1-10 scale).");
            sb.AppendLine();

            if (linear != null && neural != null)
            {
                double meanDifference = linear.MeanMAE - neural.MeanMAE;
                string direction = meanDifference > 0 ? "lower (better)" : meanDifference < 0 ? "higher (worse)" : "identical";

                sb.AppendLine($"- **Mean performance**: Neural Network mean MAE is {neural.MeanMAE:F4} vs Linear Score Baseline");
                sb.AppendLine($"  mean MAE of {linear.MeanMAE:F4} (difference = {meanDifference:F4}; Neural Network is {direction}).");
                sb.AppendLine($"- **Consistency across seeds**: Neural Network MAE standard deviation is {neural.StdMAE:F4} vs");
                sb.AppendLine($"  Linear Score Baseline's {linear.StdMAE:F4}.");
                sb.AppendLine($"- **Size of the difference**: the absolute mean MAE gap is {Math.Abs(meanDifference):F4} (normalized),");
                sb.AppendLine($"  equivalent to about {Math.Abs(meanDifference) * 9.0:F4} rating points on the 1-10 scale.");
                sb.AppendLine();
                sb.AppendLine("No paired statistical significance test (e.g., paired t-test) has been run across the 5 seeds,");
                sb.AppendLine("so this report does **not** claim the difference above is statistically significant - only that");
                sb.AppendLine("it was the observed mean difference across these 5 runs.");
            }

            if (meanBaseline != null)
            {
                sb.AppendLine();
                sb.AppendLine($"For reference, the non-learned Mean Rating Baseline achieved mean MAE {meanBaseline.MeanMAE:F4},");
                sb.AppendLine("included to show how much the learned models improve over simply predicting the average rating.");
            }

            sb.AppendLine();
            sb.AppendLine("## Limitations");
            sb.AppendLine();
            sb.AppendLine("- Targets are synthetically generated (`NonlinearSyntheticTargetGenerator`), not collected from real volunteers or causes.");
            sb.AppendLine("- Results reflect how well each model recovers this specific synthetic nonlinear scoring function plus injected noise, not real-world recommendation quality.");
            sb.AppendLine("- No hyperparameter tuning was performed on the test subset; reported numbers use existing training defaults shared with Experiment 1.");
            sb.AppendLine("- Only 5 seeds were evaluated; variance estimates and any observed differences are based on this small sample of runs, and no formal statistical significance test was performed.");
            sb.AppendLine("- This is a single synthetic nonlinear formula; results may not generalize to other nonlinear interaction structures.");
            sb.AppendLine();

            return sb.ToString();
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
