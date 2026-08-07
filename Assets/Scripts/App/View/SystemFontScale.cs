using TMPro;
using UnityEngine;
using UnityEngine.Accessibility;

namespace Kosynka.App.View
{
    /// <summary>
    /// Умножает кегль на системный «Размер шрифта» Android.
    ///
    /// Unity не применяет системную настройку автоматически — в Compose это работало
    /// из коробки через sp. Для приложения, которое делается для пожилого человека,
    /// это самый болезненный пропуск движка, поэтому компонент вешается на каждый текст.
    ///
    /// Базовый кегль берётся из самого TMP-компонента при старте, а не задаётся здесь:
    /// так размер по-прежнему настраивается в инспекторе, а компонент только масштабирует.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    [DisallowMultipleComponent]
    public sealed class SystemFontScale : MonoBehaviour
    {
        /// <summary>
        /// Потолок множителя. Android даёт увеличить шрифт очень сильно; без ограничения
        /// подпись перестаёт помещаться и текст обрезается — это хуже мелкого шрифта.
        /// </summary>
        [SerializeField] private float _maxScale = 1.6f;

        private void Awake()
        {
            var text = GetComponent<TMP_Text>();
            if (text == null) return;

            float scale = AccessibilitySettings.fontScale;

            // На десктопе и в редакторе множитель равен единице; защищаемся
            // от нуля и мусора, чтобы текст не схлопнулся в точку.
            if (scale <= 0f) scale = 1f;
            if (scale > _maxScale) scale = _maxScale;

            text.fontSize *= scale;
        }
    }
}
