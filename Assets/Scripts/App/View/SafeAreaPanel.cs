using UnityEngine;

namespace Kosynka.App.View
{
    /// <summary>
    /// Прижимает панель к безопасной области экрана.
    ///
    /// Обязателен на каждом экране. При target API 35+ приложение всегда рисуется
    /// под системными панелями, а настройка Unity «Render outside safe area»
    /// на Android 15+ не действует вовсе. Без этого компонента верхний ряд карт
    /// уедет под статус-бар. В Compose это давали готовые insets-модификаторы,
    /// здесь пишется руками.
    ///
    /// Safe area пересчитывается, а не берётся один раз в Start: она меняется
    /// при повороте, в многооконном режиме и при появлении системных панелей.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    public sealed class SafeAreaPanel : MonoBehaviour
    {
        private RectTransform _rectTransform;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            Apply();
        }

        private void Update()
        {
            // Дешевле, чем кажется: сравнение двух структур на кадр. Подписки на поворот
            // экрана в Unity нет, а пропущенное изменение оставляет карты под панелью.
            if (Screen.safeArea != _lastSafeArea
                || Screen.width != _lastScreenSize.x
                || Screen.height != _lastScreenSize.y)
            {
                Apply();
            }
        }

        private void Apply()
        {
            if (_rectTransform == null) return;

            Rect safeArea = Screen.safeArea;
            _lastSafeArea = safeArea;
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            if (Screen.width <= 0 || Screen.height <= 0) return;

            Vector2 min = safeArea.position;
            Vector2 max = safeArea.position + safeArea.size;

            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;

            _rectTransform.anchorMin = min;
            _rectTransform.anchorMax = max;
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
        }
    }
}
