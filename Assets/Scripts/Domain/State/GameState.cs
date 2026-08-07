using System;
using System.Text;
using Kosynka.Domain.Cards;

namespace Kosynka.Domain.State
{
    /// <summary>
    /// Полное состояние партии. Иммутабельно: любой ход возвращает новое состояние,
    /// старое остаётся нетронутым. Отмена хода — стек снимков, а не обратные операции.
    ///
    /// Копия семи ссылок на стопки стоит наносекунды, оптимизировать здесь нечего,
    /// а попытка оптимизировать ломает главное свойство: undo проверяется одной строкой.
    ///
    /// НЕ реализует IEnumerable по той же причине, что и Pile, — см. комментарий там.
    /// </summary>
    public sealed class GameState : IEquatable<GameState>
    {
        public const int TableauCount = 7;
        public const int FoundationCount = 4;
        public const int DeckSize = 52;

        private readonly Pile[] _tableau;
        private readonly Pile[] _foundations;

        private GameState(Pile[] ownedTableau, Pile[] ownedFoundations, Pile stock, Pile waste, int seed, int moveCount)
        {
            _tableau = ownedTableau;
            _foundations = ownedFoundations;
            Stock = stock;
            Waste = waste;
            Seed = seed;
            MoveCount = moveCount;
        }

        /// <summary>Колода, рубашкой вверх.</summary>
        public Pile Stock { get; }

        /// <summary>Сброс, лицом вверх. Доступна только верхняя карта.</summary>
        public Pile Waste { get; }

        /// <summary>Seed раздачи. Хранится в состоянии, чтобы «Заново» работало и после перезапуска игры.</summary>
        public int Seed { get; }

        public int MoveCount { get; }

        public static GameState Create(Pile[] tableau, Pile[] foundations, Pile stock, Pile waste, int seed, int moveCount = 0)
        {
            if (tableau == null) throw new ArgumentNullException(nameof(tableau));
            if (foundations == null) throw new ArgumentNullException(nameof(foundations));
            if (stock == null) throw new ArgumentNullException(nameof(stock));
            if (waste == null) throw new ArgumentNullException(nameof(waste));

            if (tableau.Length != TableauCount)
            {
                throw new ArgumentException($"Столбцов должно быть {TableauCount}, передано {tableau.Length}.", nameof(tableau));
            }

            if (foundations.Length != FoundationCount)
            {
                throw new ArgumentException($"Домов должно быть {FoundationCount}, передано {foundations.Length}.", nameof(foundations));
            }

            return new GameState((Pile[])tableau.Clone(), (Pile[])foundations.Clone(), stock, waste, seed, moveCount);
        }

        public Pile Tableau(int index) => _tableau[index];

        /// <summary>
        /// Дом закреплён за мастью: индекс дома равен индексу масти.
        /// Свободных домов нет намеренно — так масть всегда лежит на одном и том же месте экрана,
        /// и пожилому человеку не приходится каждую партию заново искать, где черви.
        /// </summary>
        public Pile Foundation(Suit suit) => _foundations[(int)suit];

        public Pile FoundationAt(int index) => _foundations[index];

        public GameState WithTableau(int index, Pile pile)
        {
            if (pile == null) throw new ArgumentNullException(nameof(pile));
            var next = (Pile[])_tableau.Clone();
            next[index] = pile;
            return new GameState(next, _foundations, Stock, Waste, Seed, MoveCount);
        }

        public GameState WithFoundation(Suit suit, Pile pile)
        {
            if (pile == null) throw new ArgumentNullException(nameof(pile));
            var next = (Pile[])_foundations.Clone();
            next[(int)suit] = pile;
            return new GameState(_tableau, next, Stock, Waste, Seed, MoveCount);
        }

        public GameState WithStock(Pile stock)
        {
            if (stock == null) throw new ArgumentNullException(nameof(stock));
            return new GameState(_tableau, _foundations, stock, Waste, Seed, MoveCount);
        }

        public GameState WithWaste(Pile waste)
        {
            if (waste == null) throw new ArgumentNullException(nameof(waste));
            return new GameState(_tableau, _foundations, Stock, waste, Seed, MoveCount);
        }

        public GameState WithMoveCount(int moveCount)
        {
            return new GameState(_tableau, _foundations, Stock, Waste, Seed, moveCount);
        }

        /// <summary>Победа: все 52 карты в домах.</summary>
        public bool IsWon
        {
            get
            {
                for (int i = 0; i < FoundationCount; i++)
                {
                    if (_foundations[i].Count != Ranks.Max) return false;
                }

                return true;
            }
        }

        /// <summary>
        /// Проверка целостности. Самая ценная проверка во всём проекте: ловит больше багов,
        /// чем всё остальное вместе. Звать после КАЖДОГО хода в случайных прогонах.
        /// </summary>
        /// <returns>null, если всё в порядке, иначе описание первой найденной проблемы.</returns>
        public string CheckIntegrity()
        {
            // Каждая из 52 карт должна встретиться ровно один раз. Считаем по личности
            // карты, не обращая внимания на то, открыта она: перевёрнутость — отдельный инвариант.
            var seen = new bool[FoundationCount * Ranks.Max];
            int total = 0;

            string duplicate = null;

            void Count(Pile pile, string where)
            {
                for (int i = 0; i < pile.Count; i++)
                {
                    Card card = pile[i];
                    int slot = (int)card.Suit * Ranks.Max + ((int)card.Rank - 1);
                    total++;

                    if (seen[slot])
                    {
                        duplicate ??= $"дубликат {card.ToCanonicalString()} в {where}";
                    }

                    seen[slot] = true;
                }
            }

            for (int i = 0; i < TableauCount; i++) Count(_tableau[i], $"T{i}");
            for (int i = 0; i < FoundationCount; i++) Count(_foundations[i], $"F{i}");
            Count(Stock, "S");
            Count(Waste, "W");

            if (duplicate != null) return duplicate;

            if (total != DeckSize)
            {
                return $"карт должно быть {DeckSize}, найдено {total}";
            }

            // Дома: только своя масть, по возрастанию от туза, без пропусков.
            for (int f = 0; f < FoundationCount; f++)
            {
                Pile foundation = _foundations[f];
                var suit = (Suit)f;

                for (int i = 0; i < foundation.Count; i++)
                {
                    Card card = foundation[i];

                    if (card.Suit != suit)
                    {
                        return $"в доме {Suits.Letter(suit)} лежит чужая масть: {card.ToCanonicalString()}";
                    }

                    if ((int)card.Rank != i + 1)
                    {
                        return $"дом {Suits.Letter(suit)} собран не по порядку: на позиции {i} лежит {card.ToCanonicalString()}";
                    }

                    if (!card.FaceUp)
                    {
                        return $"в доме {Suits.Letter(suit)} карта рубашкой вверх: {card.ToCanonicalString()}";
                    }
                }
            }

            // Столбцы: закрытые карты только под открытыми. Как только пошли открытые,
            // закрытых выше быть не может.
            for (int t = 0; t < TableauCount; t++)
            {
                Pile column = _tableau[t];
                bool faceUpStarted = false;

                for (int i = 0; i < column.Count; i++)
                {
                    if (column[i].FaceUp)
                    {
                        faceUpStarted = true;
                    }
                    else if (faceUpStarted)
                    {
                        return $"в столбце {t} закрытая карта {column[i].ToCanonicalString()} лежит поверх открытой";
                    }
                }

                if (column.Count > 0 && !column.Top.FaceUp)
                {
                    return $"в столбце {t} верхняя карта закрыта: {column.Top.ToCanonicalString()}";
                }
            }

            for (int i = 0; i < Stock.Count; i++)
            {
                if (Stock[i].FaceUp)
                {
                    return $"в колоде открытая карта: {Stock[i].ToCanonicalString()}";
                }
            }

            for (int i = 0; i < Waste.Count; i++)
            {
                if (!Waste[i].FaceUp)
                {
                    return $"в сбросе закрытая карта: {Waste[i].ToCanonicalString()}";
                }
            }

            return null;
        }

        /// <summary>
        /// Детерминированное текстовое представление всего состояния.
        /// Именно оно сравнивается в тестах вместо Equals — и оно же показывает,
        /// что разошлось, когда тест падает.
        /// </summary>
        public string ToCanonicalString()
        {
            var sb = new StringBuilder();
            sb.Append("seed=").Append(Seed).Append(" moves=").Append(MoveCount).Append('\n');

            for (int f = 0; f < FoundationCount; f++)
            {
                sb.Append('F').Append(Suits.Letter((Suit)f)).Append(": ")
                  .Append(_foundations[f].ToCanonicalString()).Append('\n');
            }

            for (int t = 0; t < TableauCount; t++)
            {
                sb.Append('T').Append(t).Append(": ")
                  .Append(_tableau[t].ToCanonicalString()).Append('\n');
            }

            sb.Append("S: ").Append(Stock.ToCanonicalString()).Append('\n');
            sb.Append("W: ").Append(Waste.ToCanonicalString());

            return sb.ToString();
        }

        public override string ToString() => ToCanonicalString();

        public bool Equals(GameState other)
        {
            if (ReferenceEquals(other, null)) return false;
            if (ReferenceEquals(other, this)) return true;
            if (Seed != other.Seed || MoveCount != other.MoveCount) return false;
            if (!Stock.Equals(other.Stock) || !Waste.Equals(other.Waste)) return false;

            for (int i = 0; i < TableauCount; i++)
            {
                if (!_tableau[i].Equals(other._tableau[i])) return false;
            }

            for (int i = 0; i < FoundationCount; i++)
            {
                if (!_foundations[i].Equals(other._foundations[i])) return false;
            }

            return true;
        }

        public override bool Equals(object obj) => Equals(obj as GameState);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + Seed;
                hash = hash * 31 + MoveCount;
                hash = hash * 31 + Stock.GetHashCode();
                hash = hash * 31 + Waste.GetHashCode();

                for (int i = 0; i < TableauCount; i++) hash = hash * 31 + _tableau[i].GetHashCode();
                for (int i = 0; i < FoundationCount; i++) hash = hash * 31 + _foundations[i].GetHashCode();

                return hash;
            }
        }
    }
}
