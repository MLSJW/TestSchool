namespace TestSchool.Domain.Enums
{
    public static class DifficultyAccess
    {
        public const int All = 7;

        public static DifficultyLevel[] Read(int levels) =>
            Enum.GetValues<DifficultyLevel>()
                .Where(level => (levels & Bit(level)) != 0)
                .ToArray();

        public static int Write(IEnumerable<DifficultyLevel> levels)
        {
            var result = 0;
            foreach (var level in levels)
            {
                result |= Bit(level);
            }

            return result;
        }

        private static int Bit(DifficultyLevel level) => level switch
        {
            DifficultyLevel.Easy => 1,
            DifficultyLevel.Medium => 2,
            DifficultyLevel.Hard => 4,
            _ => 0
        };
    }
}
