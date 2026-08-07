namespace Kosynka.Domain.Cards
{
    /// <summary>Масть. Порядок задаёт канонический порядок домов и не должен меняться.</summary>
    public enum Suit
    {
        Clubs = 0,
        Diamonds = 1,
        Hearts = 2,
        Spades = 3
    }

    /// <summary>Цвет масти. В столбцы карты кладутся с чередованием цвета.</summary>
    public enum CardColor
    {
        Black = 0,
        Red = 1
    }

    public static class Suits
    {
        /// <summary>Все масти в каноническом порядке. Массив копируется: наружу отдавать нельзя.</summary>
        public static Suit[] All()
        {
            return new[] { Suit.Clubs, Suit.Diamonds, Suit.Hearts, Suit.Spades };
        }

        public static CardColor ColorOf(Suit suit)
        {
            return suit == Suit.Diamonds || suit == Suit.Hearts
                ? CardColor.Red
                : CardColor.Black;
        }

        /// <summary>
        /// Буква для канонического представления: C, D, H, S.
        /// Намеренно ASCII, а не Unicode-символ масти: канонические строки попадают
        /// в golden-тесты и в сообщения об ошибках, и там кодировка не должна ничего решать.
        /// Символы ♠ ♥ ♦ ♣ — забота слоя отображения.
        /// </summary>
        public static char Letter(Suit suit)
        {
            switch (suit)
            {
                case Suit.Clubs: return 'C';
                case Suit.Diamonds: return 'D';
                case Suit.Hearts: return 'H';
                case Suit.Spades: return 'S';
                default: return '?';
            }
        }
    }
}
