using System;

namespace Kosynka.Domain.Rng
{
    /// <summary>
    /// Xorshift-32 Марсальи. Десять строк, которые навсегда убирают зависимость
    /// от реализации генератора в рантайме.
    ///
    /// Алгоритм зафиксирован golden-тестом: если его поправить, тест упадёт.
    /// Это и есть цель — старые сохранения и кнопка «Заново» опираются на seed,
    /// и незаметная смена алгоритма развернула бы их в другую раскладку.
    /// </summary>
    public sealed class XorShift32 : IRng
    {
        /// <summary>
        /// Подмена для seed = 0: нулевое состояние в xorshift вырождается —
        /// генератор навсегда остаётся в нуле. Значение — дробная часть золотого сечения.
        /// </summary>
        private const uint ZeroSeedReplacement = 0x9E3779B9u;

        private uint _state;

        public XorShift32(int seed)
        {
            Seed = seed;
            _state = seed == 0 ? ZeroSeedReplacement : unchecked((uint)seed);
        }

        /// <summary>Seed, которым генератор создан. Хранится в состоянии партии ради кнопки «Заново».</summary>
        public int Seed { get; }

        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxExclusive),
                    maxExclusive,
                    "Верхняя граница должна быть положительной.");
            }

            // Смещение по модулю здесь пренебрежимо: 2^32 против диапазонов до 52.
            return (int)(NextUInt() % (uint)maxExclusive);
        }

        private uint NextUInt()
        {
            uint x = _state;

            // Маски 0xFFFFFFFF после сдвигов влево — не украшение. Без них поведение
            // переполнения зависит от платформы, а нам нужна одинаковая раздача везде.
            x ^= (x << 13) & 0xFFFFFFFFu;
            x ^= x >> 17;
            x ^= (x << 5) & 0xFFFFFFFFu;

            _state = x;
            return x;
        }
    }
}
