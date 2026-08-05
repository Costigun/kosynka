namespace Kosynka.Domain.Cards
{
    /// <summary>
    /// Ранг. Числовые значения намеренно совпадают с достоинством: правило дома
    /// «ранг на единицу больше» и правило столбца «на единицу меньше» становятся
    /// арифметикой, а не таблицей соответствий.
    /// </summary>
    public enum Rank
    {
        Ace = 1,
        Two = 2,
        Three = 3,
        Four = 4,
        Five = 5,
        Six = 6,
        Seven = 7,
        Eight = 8,
        Nine = 9,
        Ten = 10,
        Jack = 11,
        Queen = 12,
        King = 13
    }

    public static class Ranks
    {
        public const int Min = (int)Rank.Ace;
        public const int Max = (int)Rank.King;

        public static Rank[] All()
        {
            var all = new Rank[Max - Min + 1];
            for (int i = 0; i < all.Length; i++)
            {
                all[i] = (Rank)(Min + i);
            }

            return all;
        }

        /// <summary>Буква для канонического представления. Десятка — 'T', иначе строки разъедутся по ширине.</summary>
        public static char Letter(Rank rank)
        {
            switch (rank)
            {
                case Rank.Ace: return 'A';
                case Rank.Ten: return 'T';
                case Rank.Jack: return 'J';
                case Rank.Queen: return 'Q';
                case Rank.King: return 'K';
                default: return (char)('0' + (int)rank);
            }
        }
    }
}
