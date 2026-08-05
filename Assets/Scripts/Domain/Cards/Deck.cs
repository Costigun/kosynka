namespace Kosynka.Domain.Cards
{
    public static class Deck
    {
        public const int Size = 52;

        /// <summary>
        /// Полная колода из 52 карт рубашкой вверх, в каноническом порядке:
        /// сначала все трефы от туза до короля, затем бубны, черви, пики.
        ///
        /// Порядок важен: он входит в golden-тест раздачи. Тасовка от него отталкивается,
        /// поэтому менять его нельзя, не сломав воспроизводимость старых сохранений.
        /// </summary>
        public static Card[] Full()
        {
            var cards = new Card[Size];
            int index = 0;

            foreach (Suit suit in Suits.All())
            {
                for (int rank = Ranks.Min; rank <= Ranks.Max; rank++)
                {
                    cards[index++] = new Card(suit, (Rank)rank);
                }
            }

            return cards;
        }
    }
}
