using Recommendation.Core.Algorithms.Recommendation.Features;
using Voluneta.Recommendation.Core.Algorithms.Recommendation.Training;

namespace Voluneta.Recommendation.Tests.Recommendation.Training
{
    public class NonlinearSyntheticTargetGeneratorTests
    {
        [Fact]
        public void CalculateScore_AllZeros_ReturnsZero()
        {
            var features = new RecommendationFeatureVector();

            double score = NonlinearSyntheticTargetGenerator.CalculateScore(features);

            Assert.Equal(0.0, score, 10);
        }

        [Fact]
        public void CalculateScore_AllOnes_ReturnsOne()
        {
            var features = new RecommendationFeatureVector
            {
                InterestMatch = 1.0,
                CategoryHistoryMatch = 1.0,
                DayAvailableMatch = 1.0,
                TimeAvailableMatch = 1.0,
                LocationMatch = 1.0,
                SkillMatch = 1.0,
                ExperienceMatch = 1.0,
                ColleagueMatch = 1.0
            };

            double score = NonlinearSyntheticTargetGenerator.CalculateScore(features);

            Assert.Equal(1.0, score, 10);
        }

        [Fact]
        public void CalculateScore_KnownInputs_MatchesExpectedValue()
        {
            // 0.10*0.4 + 0.10*0.0 + 0.25*(0.8*0.5) + 0.20*(0*0) + 0.20*(0.6*1.0) + 0.15*(0.5*0.6)
            // = 0.04 + 0 + 0.1 + 0 + 0.12 + 0.045 = 0.305
            var features = new RecommendationFeatureVector
            {
                InterestMatch = 0.8,
                CategoryHistoryMatch = 0.4,
                DayAvailableMatch = 0.0,
                TimeAvailableMatch = 0.0,
                LocationMatch = 0.5,
                SkillMatch = 0.6,
                ExperienceMatch = 1.0,
                ColleagueMatch = 0.0
            };

            double score = NonlinearSyntheticTargetGenerator.CalculateScore(features);

            Assert.Equal(0.305, score, 10);
        }

        [Theory]
        [InlineData(0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0)]
        [InlineData(1.0, 0.3, 0.8, 0.1, 0.9, 0.2, 0.5, 0.7)]
        [InlineData(0.5, 0.5, 0.5, 0.5, 0.5, 0.5, 0.5, 0.5)]
        public void CalculateScore_StaysInUnitRange(
            double interest, double history, double day, double time,
            double location, double skill, double experience, double colleague)
        {
            var features = new RecommendationFeatureVector
            {
                InterestMatch = interest,
                CategoryHistoryMatch = history,
                DayAvailableMatch = day,
                TimeAvailableMatch = time,
                LocationMatch = location,
                SkillMatch = skill,
                ExperienceMatch = experience,
                ColleagueMatch = colleague
            };

            double score = NonlinearSyntheticTargetGenerator.CalculateScore(features);

            Assert.InRange(score, 0.0, 1.0);
        }

        [Fact]
        public void CalculateScore_ThrowsOnNullFeatures()
        {
            Assert.Throws<ArgumentNullException>(() => NonlinearSyntheticTargetGenerator.CalculateScore(null!));
        }
    }
}
