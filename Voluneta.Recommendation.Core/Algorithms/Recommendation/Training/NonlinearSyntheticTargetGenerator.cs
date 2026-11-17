using Recommendation.Core.Algorithms.Recommendation.Features;

namespace Voluneta.Recommendation.Core.Algorithms.Recommendation.Training
{
    // This is the target function for Experiment 2. Instead of being mostly linear like
    // SyntheticTargetGenerator, this one is built almost entirely out of products of two
    // features (interaction terms), so it should be harder for a plain linear model to learn.
    //
    // y = 0.10 * CategoryHistoryMatch
    //   + 0.10 * ColleagueMatch
    //   + 0.25 * InterestMatch * LocationMatch
    //   + 0.20 * DayAvailableMatch * TimeAvailableMatch
    //   + 0.20 * SkillMatch * ExperienceMatch
    //   + 0.15 * LocationMatch * SkillMatch
    //
    // Quick sanity check before using this:
    // - the coefficients add up to 1.00 (0.10+0.10+0.25+0.20+0.20+0.15 = 1.00)
    // - every feature is already between 0 and 1, so every product term is also between 0 and 1
    // - since all coefficients are non-negative and add up to 1, the result is always in [0,1]
    //   (Math.Clamp is kept anyway just to be safe)
    public static class NonlinearSyntheticTargetGenerator
    {
        public const string FormulaDescription =
            "y = 0.10*CategoryHistoryMatch + 0.10*ColleagueMatch + 0.25*(InterestMatch*LocationMatch) " +
            "+ 0.20*(DayAvailableMatch*TimeAvailableMatch) + 0.20*(SkillMatch*ExperienceMatch) + 0.15*(LocationMatch*SkillMatch)";

        public static double CalculateScore(RecommendationFeatureVector features)
        {
            ArgumentNullException.ThrowIfNull(features);

            double score =
                0.10 * features.CategoryHistoryMatch +
                0.10 * features.ColleagueMatch +
                0.25 * (features.InterestMatch * features.LocationMatch) +
                0.20 * (features.DayAvailableMatch * features.TimeAvailableMatch) +
                0.20 * (features.SkillMatch * features.ExperienceMatch) +
                0.15 * (features.LocationMatch * features.SkillMatch);

            return Math.Clamp(score, 0.0, 1.0);
        }
    }
}
