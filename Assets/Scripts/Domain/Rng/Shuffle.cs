using System;

namespace Kosynka.Domain.Rng
{
    public static class Shuffle
    {
        /// <summary>
        /// Тасовка Фишера — Йетса, с конца к началу.
        ///
        /// Частая ошибка — брать rng.Next(n) вместо rng.Next(i + 1): раздача перестаёт
        /// быть равномерной, и глазами это не видно, только статистикой. Поэтому
        /// граница здесь именно i + 1, и трогать её нельзя.
        /// </summary>
        public static void FisherYates<T>(T[] items, IRng rng)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            if (rng == null) throw new ArgumentNullException(nameof(rng));

            for (int i = items.Length - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                T tmp = items[i];
                items[i] = items[j];
                items[j] = tmp;
            }
        }
    }
}
