using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Панель выбора сложности. Пока она открыта — игра на паузе:
/// Time.timeScale = 0 плюс блокирующий слой поверх интерфейса.
/// Появляется только после закрытия окна «Что нового» (IsWhatsNewOpen = false).
/// Выбор сохраняется в PlayerPrefs (ключ "Difficulty" — общий с DifficultyManager)
/// и сразу передаётся в DifficultyManager.SetDifficulty.
/// Статически доступно из любого кода: DifficultySelector.Blocking, .Index, .SelectionDone.
/// </summary>
public class DifficultySelector : MonoBehaviour
{
    [Header("Настройки")]
    public string gameTitle = "ВЫБЕРИТЕ СЛОЖНОСТЬ";

    // Тот же ключ, что использует DifficultyManager — единый источник истины.
    private const string DiffKey = "Difficulty";

    // Палитра — как на экране загрузки
    private static readonly Color Accent     = Hex("#E53935");
    private static readonly Color AccentDim  = Hex("#B92725");
    private static readonly Color TopColor   = Hex("#141C30");
    private static readonly Color BotColor   = Hex("#05070D");
    private static readonly Color PanelColor = Hex("#1A2338");
    private static readonly Color TextColor  = Hex("#C9D2E3");
    private static readonly Color MutedColor = Hex("#7A86A0");

    private static readonly string[] Names =
        { "ЛЁГКАЯ", "СРЕДНЯЯ", "СЛОЖНАЯ" };
    private static readonly string[] Descs =
    {
        "Спокойный старт. Конкуренты вялые, налоги ниже, спрос выше, стартовый капитал 300.",
        "Классический баланс. Без бонусов и поблажек, стартовый капитал 150.",
        "Жёсткий рынок. Налоги и цены выше, спрос ниже, кризисы, стартовый капитал 80."
    };

    // ==================== СОСТОЯНИЕ ====================

    /// Пока true (открыто окно «Что нового»), панель сложности ждёт.
    /// Окно «Что нового» ставит true при показе и false при закрытии.
    public static bool IsWhatsNewOpen = false;

    /// Сложность выбрана и панель закрыта — игра может идти.
    public static bool SelectionDone { get; private set; }

    /// Выбранная сложность: 0 — лёгкая, 1 — средняя, 2 — сложная. -1 — не выбрана.
    public static int Index { get; private set; } = -1;

    /// Пока true — игровая логика не должна выполняться.
    public static bool Blocking => !SelectionDone;

    private CanvasGroup _canvasGroup;
    private Text _descText;

    // ==================== ЖИЗНЕННЫЙ ЦИКЛ ====================

    private void Awake()
    {
        // «Продолжить» — сложность уже сохранена, панель не показываем.
        bool isContinue = PlayerPrefs.GetInt(MainMenuController.LoadSaveFlag, 0) == 1;
        if (isContinue && PlayerPrefs.HasKey(DiffKey))
        {
            Index = PlayerPrefs.GetInt(DiffKey, 1);
            SelectionDone = true;
            return;   // игра стартует сразу
        }

        SelectionDone = false;
        Index = -1;

        // Пауза сразу — она держится на протяжении и «Что нового», и выбора сложности.
        Time.timeScale = 0f;

        StartCoroutine(ShowAfterWhatsNew());
    }

    private IEnumerator ShowAfterWhatsNew()
    {
        // Ждём закрытия окна «Что нового». Паузу переустанавливаем каждый кадр:
        // если код окна сам восстанавливает timeScale при закрытии, панель не даст
        // игре «мигнуть» живым состоянием между окнами.
        while (IsWhatsNewOpen)
        {
            Time.timeScale = 0f;
            yield return null;
        }

        BuildUI();

        // Наведение на кнопку меняет текст описания
        DifficultyButtonFx.OnHover = i => _descText.text = Descs[i];

        StartCoroutine(Fade(1f, 0.4f));   // панель плавно проявляется (unscaled — работает на паузе)
    }

    private void Select(int i)
    {
        if (SelectionDone) return;
        Index = i;
        PlayerPrefs.SetInt(DiffKey, i);
        PlayerPrefs.Save();
        SelectionDone = true;

        // Передаём выбор в DifficultyManager — он применит модификаторы,
        // обновит UI и запустит события Hard, если выбрана сложная игра.
        var dm = FindAnyObjectByType<DifficultyManager>();
        if (dm != null)
            dm.SetDifficulty((DifficultyManager.DifficultyLevel)i);
        else
            Debug.LogWarning("[Difficulty] DifficultyManager не найден в сцене");

        StartCoroutine(Fade(0f, 0.4f, UnpauseAndClose));
    }

    private void UnpauseAndClose()
    {
        Time.timeScale = 1f;
        DifficultyButtonFx.OnHover = null;   // снимаем хук перед уничтожением
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (!SelectionDone)
            Time.timeScale = 1f;   // страховка: панель исчезла — пауза не должна остаться навсегда
    }

    // ==================== ПОСТРОЕНИЕ UI ====================

    private void BuildUI()
    {
        var canvasGo = new GameObject("DifficultyCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        canvasGo.transform.SetParent(transform, false);

        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1500;   // поверх игрового интерфейса

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        _canvasGroup = canvasGo.GetComponent<CanvasGroup>();
        _canvasGroup.alpha = 0f;
        _canvasGroup.blocksRaycasts = true;   // блокирует клики в игру под панелью

        var root = canvasGo.transform;

        // Фон-затемнение: и виньетка, и барьер для кликов
        var bg = NewImage(root, "Blocker", null, new Color(0.02f, 0.03f, 0.06f, 0.88f));
        bg.raycastTarget = true;
        Stretch(bg.rectTransform, Vector2.zero, Vector2.one);

        // Панель по центру
        var panel = NewImage(root, "Panel", null, PanelColor);
        Anchor(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 540f));

        // Заголовок
        var title = NewText(panel.transform, "Title", gameTitle, 40, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(800f, 60f));

        // Красная черта под заголовком
        var line = NewImage(panel.transform, "Line", null, Accent);
        Anchor(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(140f, 3f));

        // Три кнопки в ряд
        for (int i = 0; i < 3; i++)
        {
            var btn = NewImage(panel.transform, "Diff" + i, null, AccentDim);
            var brt = btn.rectTransform;
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f);
            brt.sizeDelta = new Vector2(240f, 150f);
            brt.anchoredPosition = new Vector2((i - 1) * 270f, 40f);

            var label = NewText(btn.transform, "Name", Names[i], 26, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            Anchor(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(220f, 40f));

            // Клик и подсветка — самописным обработчиком
            var fx = btn.gameObject.AddComponent<DifficultyButtonFx>();
            fx.image = btn;
            fx.normalColor = AccentDim;
            fx.hoverColor = Accent;
            fx.index = i;
            fx.onClicked = Select;
        }

        // Описание под кнопками (меняется при наведении)
        _descText = NewText(panel.transform, "Desc", Descs[1], 19, TextAnchor.MiddleCenter, TextColor, FontStyle.Normal);
        Anchor(_descText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -130f), new Vector2(780f, 60f));

        // Подсказка внизу
        var hint = NewText(panel.transform, "Hint", "Игра начнётся после выбора сложности", 16, TextAnchor.MiddleCenter, MutedColor, FontStyle.Normal);
        Anchor(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(600f, 30f));
    }

    // ==================== АНИМАЦИЯ ====================

    private IEnumerator Fade(float to, float dur, System.Action onDone = null)
    {
        float from = _canvasGroup.alpha;
        for (float t = 0f; t < 1f;)
        {
            t += Time.unscaledDeltaTime / dur;
            _canvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t));
            yield return null;
        }
        _canvasGroup.alpha = to;
        onDone?.Invoke();
    }

    // ==================== ХЕЛПЕРЫ ====================

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color c);
        return c;
    }

    private static void Stretch(RectTransform rt, Vector2 aMin, Vector2 aMax)
    {
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    private static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
    }

    private static Image NewImage(Transform parent, string name, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        return img;
    }

    private static Text NewText(Transform parent, string name, string content, int size,
        TextAnchor anchor, Color color, FontStyle style)
    {
        var go = new GameObject(name, typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = GetFont();
        t.text = content;
        t.fontSize = size;
        t.alignment = anchor;
        t.color = color;
        t.fontStyle = style;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        return t;
    }

    private static Font GetFont()
    {
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return f;
    }
}

/// <summary>Клик, подсветка и описание при наведении для кнопки сложности.</summary>
public class DifficultyButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public Image image;
    public Color normalColor;
    public Color hoverColor;
    public int index;
    public System.Action<int> onClicked;
    public static System.Action<int> OnHover;   // обновляет текст описания

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (image != null) image.color = hoverColor;
        OnHover?.Invoke(index);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (image != null) image.color = normalColor;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        onClicked?.Invoke(index);
    }
}
