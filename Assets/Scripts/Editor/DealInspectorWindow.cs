using Kosynka.Domain.Cards;
using Kosynka.Domain.Rules;
using Kosynka.Domain.State;
using UnityEditor;
using UnityEngine;

namespace Kosynka.Editor
{
    /// <summary>
    /// Инструмент разработчика: показывает раздачу по seed, не запуская игру.
    ///
    /// Живёт в сборке Kosynka.Editor (includePlatforms: Editor) — в APK не попадает
    /// ни при каких настройках. Это не экран игры и не прототип интерфейса: правила
    /// вёрстки для пожилого пользователя сюда не относятся, здесь важно только
    /// быстро увидеть состояние домена глазами.
    /// </summary>
    public sealed class DealInspectorWindow : EditorWindow
    {
        private int _seed = 42;
        private GameState _state;
        private Vector2 _scroll;

        [MenuItem("Косынка/Раздача")]
        public static void Open()
        {
            var window = GetWindow<DealInspectorWindow>();
            window.titleContent = new GUIContent("Раздача");
            window.minSize = new Vector2(420f, 320f);
            window.Show();
        }

        private void OnEnable()
        {
            if (_state == null) Deal();
        }

        private void Deal()
        {
            _state = Dealer.Deal(_seed);
        }

        private void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                _seed = EditorGUILayout.IntField("Seed", _seed);

                if (GUILayout.Button("Раздать", GUILayout.Width(90f)))
                {
                    Deal();
                }

                if (GUILayout.Button("Случайный", GUILayout.Width(90f)))
                {
                    // UnityEngine.Random здесь допустим: это инструмент редактора,
                    // а не домен. В домене он запрещён физически — noEngineReferences.
                    _seed = Random.Range(int.MinValue, int.MaxValue);
                    Deal();
                }
            }

            if (_state == null) return;

            EditorGUILayout.Space();

            string problem = _state.CheckIntegrity();
            if (problem == null)
            {
                EditorGUILayout.HelpBox("Целостность в порядке: 52 карты, дубликатов нет.", MessageType.Info);
            }
            else
            {
                EditorGUILayout.HelpBox("Нарушена целостность: " + problem, MessageType.Error);
            }

            EditorGUILayout.LabelField(
                $"Колода: {_state.Stock.Count}   Сброс: {_state.Waste.Count}   Ходов: {_state.MoveCount}",
                EditorStyles.miniLabel);

            EditorGUILayout.Space();

            using (var scroll = new EditorGUILayout.ScrollViewScope(_scroll))
            {
                _scroll = scroll.scrollPosition;

                DrawSection("Дома", () =>
                {
                    foreach (Suit suit in Suits.All())
                    {
                        DrawPile(Suits.Letter(suit).ToString(), _state.Foundation(suit));
                    }
                });

                DrawSection("Столбцы", () =>
                {
                    for (int i = 0; i < GameState.TableauCount; i++)
                    {
                        DrawPile(i.ToString(), _state.Tableau(i));
                    }
                });

                DrawSection("Колода и сброс", () =>
                {
                    DrawPile("S", _state.Stock);
                    DrawPile("W", _state.Waste);
                });
            }

            EditorGUILayout.Space();

            if (GUILayout.Button("Скопировать каноническое представление"))
            {
                EditorGUIUtility.systemCopyBuffer = _state.ToCanonicalString();
                Debug.Log("Каноническое представление раздачи скопировано в буфер обмена.");
            }
        }

        private static void DrawSection(string title, System.Action body)
        {
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            using (new EditorGUI.IndentLevelScope())
            {
                body();
            }

            EditorGUILayout.Space();
        }

        /// <summary>«?» перед картой означает рубашку вверх — тот же вид, что в тестах.</summary>
        private static void DrawPile(string label, Pile pile)
        {
            EditorGUILayout.LabelField(label, pile.ToCanonicalString());
        }
    }
}
