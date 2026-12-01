namespace Services.Helpers
{

    internal static class ScoreHelper
    {
        public static decimal ToPercentage(decimal score, decimal totalPoints)
            => totalPoints > 0 ? Math.Round(score * 100 / totalPoints, 2) : 0;

        public static bool IsPassing(decimal score, decimal totalPoints, decimal passingPercentage)
            => ToPercentage(score, totalPoints) >= passingPercentage;
    }
}
