using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Приветствие от разработчика при входе в MainMenu2.
/// Закрытие: кнопка «Понятно», клик в любое место затемнения, Escape.
/// </summary>
public class DeveloperGreeting : MonoBehaviour
{
    [Header("Показ")]
    public bool OncePerPlayer = false;
    public float fadeTime = 0.4f;

    [Header("Текст")]
    [TextArea(6, 12)]
    public string Message =
        "Привет!\n\n" +
        "Меня зовут Артём, и я делаю эту игру в одиночку. «Мой Автозавод» — " +
        "симулятор автомобильной компании: разрабатывайте платформы и двигатели, " +
        "следите за рынком, берите кредиты с умом и стройте империю.\n\n" +
        "Игра живёт и развивается — если найдёте баг или захотите что-то добавить, " +
        "напишите мне. Хорошей игры!";

    public string Signature = "— Артём, разработчик";
    public string AuthorName = "А";

    private CanvasGroup canvasGroup;
    private bool closed;

    private static Sprite _portraitSprite;

    private void Start()
    {
        if (OncePerPlayer && PlayerPrefs.GetInt("devGreetingShown", 0) == 1)
            return;

        EnsureEventSystem();

        try
        {
            LoadPortrait();
            Build();
            Debug.Log("[Greeting] Окно построено, кнопка активна");
        }
        catch (Exception e)
        {
            // Если построение упало — увидим точное место в Console
            Debug.LogError($"[Greeting] Ошибка построения окна: {e}");
        }

        StartCoroutine(Show());
    }

    private void Update()
    {
        if (closed) return;

        bool escape = false;
        try { escape = Input.GetKeyDown(KeyCode.Escape); }
        catch { /* Input System only — клавиатуру читаем иначе, окно закроется кликом */ }
        if (escape) Close();
    }

        /// <summary>EventSystem с рабочим модулем под активную систему ввода.</summary>
    private void EnsureEventSystem()
    {
        var es = FindAnyObjectByType<EventSystem>();
        if (es == null)
        {
            es = new GameObject("EventSystem_Greeting", typeof(EventSystem)).GetComponent<EventSystem>();
            Debug.Log("[Greeting] EventSystem создан");
        }

        var inputModuleType = Type.GetType("UnityEngine.InputSystem.InputSystemUIInputModule, Unity.InputSystem");

        if (inputModuleType != null)
        {
            // Input System активен: StandaloneInputModule мёртв — заменяем
            foreach (var m in es.GetComponents<BaseInputModule>())
                if (m is StandaloneInputModule) Destroy(m);
            if (es.GetComponent(inputModuleType) == null)
                es.gameObject.AddComponent(inputModuleType);
        }
        else if (es.currentInputModule == null)
        {
            es.gameObject.AddComponent<StandaloneInputModule>();
        }
    }


    private void LoadPortrait()
    {
        _portraitSprite = Resources.Load<Sprite>("dev_portrait");
        if (_portraitSprite == null)
        {
            var tex = Resources.Load<Texture2D>("dev_portrait");
            if (tex != null)
                _portraitSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                                                new Vector2(0.5f, 0.5f), 100f);
        }
    }

    private void Build()
    {
        var canvasGo = new GameObject("GreetingCanvas",
            typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);

        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2000;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasGroup = canvasGo.GetComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;

        var root = canvasGo.transform;

        // Затемнение. Кнопка на нём: клик в ЛЮБОЕ место закрывает окно —
        // страховка, если сама кнопка «Понятно» по какой-то причине не сработает.
        var dim = NewImage(root, "Dim", null, new Color(0f, 0f, 0f, 0.72f));
        Stretch(dim.rectTransform, Vector2.zero, Vector2.one);
        var dimBtn = dim.gameObject.AddComponent<Button>();
        dimBtn.onClick.AddListener(Close);

        Color panelColor  = Hex("#1A2236");
        Color accentColor = Hex("#E53935");
        Color textColor   = Hex("#C9D2E3");
        Color mutedColor  = Hex("#7A86A0");

        var panel = NewImage(root, "Panel", SpriteFrom(MakeRoundedRect(400, 400, 24)), panelColor);
        Anchor(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 640f));

        var line = NewImage(panel.transform, "Line", null, accentColor);
        Anchor(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(90f, 3f));

        var title = NewText(panel.transform, "Title", "ДОБРО ПОЖАЛОВАТЬ", 34, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(560f, 50f));

        BuildPortrait(panel.transform);

        var body = NewText(panel.transform, "Body", Message, 20, TextAnchor.UpperLeft, textColor, FontStyle.Normal);
        var bodyRt = body.rectTransform;
        bodyRt.anchorMin = bodyRt.anchorMax = new Vector2(0.5f, 0f);
        bodyRt.pivot = new Vector2(0.5f, 0f);
        bodyRt.anchoredPosition = new Vector2(0f, 130f);
        bodyRt.sizeDelta = new Vector2(560f, 260f);
        body.horizontalOverflow = HorizontalWrapMode.Wrap;

        var sign = NewText(panel.transform, "Signature", Signature, 19, TextAnchor.MiddleRight, mutedColor, FontStyle.Italic);
        Anchor(sign.rectTransform, new Vector2(0.5f, 0f), new Vector2(-20f, 100f), new Vector2(560f, 26f));

        // Кнопка «Понятно»
        var btnGo = new GameObject("OkButton", typeof(Image), typeof(Button));
        btnGo.transform.SetParent(panel.transform, false);
        var btnImg = btnGo.GetComponent<Image>();
        btnImg.sprite = SpriteFrom(MakeRoundedRect(240, 56, 12));
        btnImg.color = accentColor;

        var btnRt = btnGo.GetComponent<RectTransform>();
        Anchor(btnRt, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(240f, 50f));

        var btnText = NewText(btnGo.transform, "Text", "Понятно", 22, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        Stretch(btnText.rectTransform, Vector2.zero, Vector2.one);

        btnGo.GetComponent<Button>().onClick.AddListener(Close);
    }

        private void BuildPortrait(Transform panel)
    {
        var frame = NewImage(panel, "PortraitFrame", SpriteFrom(MakeRoundedRect(140, 140, 20)), Hex("#2A3450"));
        Anchor(frame.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -185f), new Vector2(128f, 128f));

        if (_portraitSprite != null)
        {
            var photo = NewImage(frame.transform, "Portrait", _portraitSprite, Color.white);

            // Вписываем в 128x128 без искажений: якоря в центре, явный размер
            float ar = _portraitSprite.rect.width / _portraitSprite.rect.height;
            float w = 128f, h = 128f;
            if (ar > 1f) h = 128f / ar;   // широкий кадр — ограничиваем по высоте
            else         w = 128f * ar;   // высокий кадр — ограничиваем по ширине

            Anchor(photo.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
        }
        else
        {
            var av = NewImage(frame.transform, "Portrait", SpriteFrom(MakeRoundedRect(120, 120, 18)), Hex("#3A4A6E"));
            Anchor(av.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(114f, 114f));

            var initial = NewText(frame.transform, "Initial", AuthorName, 56, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            Stretch(initial.rectTransform, Vector2.zero, Vector2.one);
        }
    }


    private IEnumerator Show()
    {
        for (float t = 0f; t < 1f;)
        {
            t += Time.unscaledDeltaTime / Mathf.Max(fadeTime, 0.01f);
            if (canvasGroup != null) canvasGroup.alpha = Mathf.Clamp01(t);
            yield return null;
        }
    }

    private void Close()
    {
        if (closed) return;
        closed = true;
        Debug.Log("[Greeting] Закрываю окно");

        if (OncePerPlayer) PlayerPrefs.SetInt("devGreetingShown", 1);

        StartCoroutine(CloseFade());
    }

    private IEnumerator CloseFade()
    {
        for (float t = 0f; t < 1f;)
        {
            t += Time.unscaledDeltaTime / Mathf.Max(fadeTime, 0.01f);
            if (canvasGroup != null) canvasGroup.alpha = 1f - Mathf.Clamp01(t);
            yield return null;
        }
        Destroy(gameObject);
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
        t.raycastTarget = false;
        return t;
    }

    private static Font GetFont()
    {
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return f;
    }

    private static Sprite SpriteFrom(Texture2D tex) =>
        Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));

    private static Texture2D MakeRoundedRect(int w, int h, int r)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        float cx = w / 2f, cy = h / 2f;
        float iw = w / 2f - r, ih = h / 2f - r;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x + 0.5f - cx) - iw, 0f);
                float dy = Mathf.Max(Mathf.Abs(y + 0.5f - cy) - ih, 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy) - r;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d)));
            }
        tex.Apply();
        return tex;
    }
}
