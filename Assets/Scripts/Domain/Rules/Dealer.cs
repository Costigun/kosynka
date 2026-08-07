using System;
using Kosynka.Domain.Cards;
using Kosynka.Domain.Rng;
using Kosynka.Domain.State;

namespace Kosynka.Domain.Rules
{
    public static class Dealer
    {
        /// <summary>
        /// Раздача по seed. Основной вход: одна и та же цифра всегда даёт одну и ту же
        /// раскладку — на этом держатся и кнопка «Заново», и восстановление сохранённой партии.
        /// </summary>
        public static GameState Deal(int seed)
        {
            return Deal(new XorShift32(seed), seed);
        }

        /// <summary>
        /// Раздача с явным генератором. Нужна тестам, которым важно подсунуть свой источник
        /// случайности — например, чтобы проверить саму тасовку, а не раздачу.
        /// </summary>
        /// <param name="rng">Источник случайности.</param>
        /// <param name="seed">Значение, которое запомнит состояние партии.</param>
        public static GameState Deal(IRng rng, int seed)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));

            Card[] deck = Deck.Full();
            Shuffle.FisherYates(deck, rng);

            var tableau = new Pile[GameState.TableauCount];
            int next = 0;

            // Столбец за столбцом: в i-м столбце i + 1 карта, верхняя открыта.
            // Классическая раздача идёт рядами, но при равномерно перетасованной колоде
            // это неотличимо, а так проще и порядок нагляднее в каноническом виде.
            for (int column = 0; column < GameState.TableauCount; column++)
            {
                int size = column + 1;
                var cards = new Card[size];

                for (int i = 0; i < size; i++)
                {
                    cards[i] = deck[next++];
                }

                cards[size - 1] = cards[size - 1].Revealed();
                tableau[column] = Pile.Of(cards);
            }

            // Остаток — колода, рубашкой вверх. Для 7 столбцов это ровно 24 карты.
            var stockCards = new Card[Deck.Size - next];
            for (int i = 0; i < stockCards.Length; i++)
            {
                stockCards[i] = deck[next++];
            }

            var foundations = new Pile[GameState.FoundationCount];
            for (int i = 0; i < foundations.Length; i++)
            {
                foundations[i] = Pile.Empty;
            }

            return GameState.Create(
                tableau,
                foundations,
                Pile.Of(stockCards),
                Pile.Empty,
                seed);
        }
    }
}
