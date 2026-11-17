using Voluneta.Recommendation.Core.Algorithms.Recommendation.Evaluation;
using Voluneta.Recommendation.Core.Algorithms.Recommendation.Experiments;
using Voluneta.Recommendation.Core.Algorithms.Recommendation.Training;

namespace Voluneta.Recommendation.Tests.Recommendation.Experiments
{
    public class NonlinearModelComparisonExperimentTests
    {
        [Fact]
        public void Run_ReturnsThreeModels()
        {
            var results = NonlinearModelComparisonExperiment.Run(sampleCount: 1000, seed: 42);

            Assert.Equal(3, results.Count);
            Assert.Contains(results, r => r.ModelName == "Mean Rating Baseline");
            Assert.Contains(results, r => r.ModelName == "Linear Score Baseline");
            Assert.Contains(results, r => r.ModelName == "Neural Network");
        }

        [Fact]
        public void Run_ReturnsFiniteResults()
        {
            var results = NonlinearModelComparisonExperiment.Run(sampleCount: 1000, seed: 42);

            foreach (var result in results)
            {
                Assert.True(double.IsFinite(result.MAE));
                Assert.True(double.IsFinite(result.RMSE));
                Assert.True(result.MAE >= 0);
                Assert.True(result.RMSE >= 0);
            }
        }

        [Fact]
        public void Run_IsDeterministicForFixedSeed()
        {
            var first = NonlinearModelComparisonExperiment.Run(sampleCount: 1000, seed: 42);
            var second = NonlinearModelComparisonExperiment.Run(sampleCount: 1000, seed: 42);

            for (int i = 0; i < first.Count; i++)
            {
                Assert.Equal(first[i].ModelName, second[i].ModelName);
                Assert.Equal(first[i].MAE, second[i].MAE, 10);
                Assert.Equal(first[i].RMSE, second[i].RMSE, 10);
            }
        }

        [Fact]
        public void MultiSeedRun_Produces15Results()
        {
            var results = NonlinearMultiSeedExperiment.Run(sampleCount: 1000);
            var statistics = StatisticsCalculator.Calculate(results);

            Assert.Equal(15, results.Count);
            Assert.Equal(3, statistics.Count);

            foreach (var model in statistics)
            {
                Assert.Equal(5, model.RunCount);
            }
        }

        [Fact]
        public void Experiment1TargetRemainsUnchanged()
        {
            var features = new global::Recommendation.Core.Algorithms.Recommendation.Features.RecommendationFeatureVector
            {
                InterestMatch = 0.8,
                LocationMatch = 0.5
            };

            double score = SyntheticTargetGenerator.CalculateScore(features);

            Assert.Equal(0.155, score, 10);
        }

        [Fact]
        public void Experiment1And2UseSameEightFeatureDataset()
        {
            var dataset1 = SyntheticDatasetGenerator.Generate(100, seed: 7);
            var dataset2 = SyntheticDatasetGenerator.Generate(100, NonlinearSyntheticTargetGenerator.CalculateScore, seed: 7);

            // Same seed -> same generated feature vectors (only the target/rating differs).
            for (int i = 0; i < dataset1.Count; i++)
            {
                Assert.Equal(8, dataset2.Dataset[i].Features.Length);
                Assert.Equal(dataset1.Dataset[i].Features, dataset2.Dataset[i].Features);
            }
        }
    }
}
