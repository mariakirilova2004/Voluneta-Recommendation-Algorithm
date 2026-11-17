namespace Voluneta_Recommendation_Algorithm.Models
{
    // One "model" row loaded from neural_evaluation_summary.csv / nonlinear_evaluation_summary.csv.
    public sealed class NeuralEvaluationModelSummaryViewModel
    {
        public required string ModelName { get; init; }
        public required int Runs { get; init; }
        public required double MeanMAE { get; init; }
        public required double StdMAE { get; init; }
        public required double MeanRMSE { get; init; }
        public required double StdRMSE { get; init; }
        public required double MeanMAERatingScale { get; init; }
        public required double MeanRMSERatingScale { get; init; }
    }

    // One per-seed row loaded from neural_evaluation_runs.csv / nonlinear_evaluation_runs.csv.
    public sealed class NeuralEvaluationRunViewModel
    {
        public required int Seed { get; init; }
        public required string ModelName { get; init; }
        public required int TestCount { get; init; }
        public required double MAE { get; init; }
        public required double RMSE { get; init; }
        public required double MAERatingScale { get; init; }
        public required double RMSERatingScale { get; init; }
    }

    // Everything needed to render /Demo/NeuralEvaluation for a single selected experiment.
    // All data here is synthetic evaluation data loaded from pre-generated artifacts in
    // ExperimentResults/ - nothing is retrained or computed during the HTTP request.
    public sealed class NeuralEvaluationViewModel
    {
        public required string SelectedExperiment { get; init; } // "experiment1" or "experiment2"
        public required string ExperimentTitle { get; init; }
        public required string TargetFormula { get; init; }
        public required IReadOnlyList<NeuralEvaluationModelSummaryViewModel> Summary { get; init; }
        public required IReadOnlyList<NeuralEvaluationRunViewModel> Runs { get; init; }
        public required string Interpretation { get; init; }
        public required bool ArtifactsFound { get; init; }
        public required string ArtifactsMissingMessage { get; init; }
    }
}
