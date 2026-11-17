using Voluneta.Recommendation.Core.Algorithms.Recommendation.Evaluation;

namespace Voluneta.Recommendation.Core.Algorithms.Recommendation.Experiments
{
    // Same pipeline as ModelComparisonExperiment (same seeds, split ratios, baselines, neural
    // net settings etc.), just using the nonlinear target from Experiment 2 instead of the
    // original one. Doesn't touch ModelComparisonExperiment or MultiSeedExperiment at all.
    public static class NonlinearModelComparisonExperiment
    {
        public static IReadOnlyList<EvaluationResult> Run(int sampleCount = 1000, int seed = 42, double neuralLearningRate = 0.01, int neuralMaxEpochs = 200, bool neuralUseEarlyStopping = true)
        {
            return ModelComparisonExperiment.Run(
                Voluneta.Recommendation.Core.Algorithms.Recommendation.Training.NonlinearSyntheticTargetGenerator.CalculateScore,
                sampleCount,
                seed,
                neuralLearningRate,
                neuralMaxEpochs,
                neuralUseEarlyStopping);
        }
    }

    public static class NonlinearMultiSeedExperiment
    {
        public static IReadOnlyList<EvaluationResult> Run(int sampleCount = 1000)
        {
            int[] seeds = { 1, 7, 42, 123, 2026 };

            var allResults = new List<EvaluationResult>();

            foreach (int seed in seeds)
            {
                var results = NonlinearModelComparisonExperiment.Run(sampleCount: sampleCount, seed: seed);

                allResults.AddRange(results);
            }

            return allResults;
        }
    }
}
