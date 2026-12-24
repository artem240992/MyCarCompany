using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Красивый экран загрузки: градиентный фон, дорога с едущей машинкой,
/// сменяющиеся советы по игре, анимация точек и затемнение при переходе.
/// UI создаётся из кода — в редакторе ничего собирать не нужно.
/// </summary>
public class LoadingScreen : MonoBehaviour
{
    [Header("Настройки")]
    public string nextSceneName = "MainMenu2";   // имя сцены меню/игры
    public string gameTitle = "МОЙ АВТОЗАВОД";
    public string version = "v1.0.0";
    public float finalCrawlTime = 10f;  // длительность последних 10%, сек

    [Header("Тайминги")]
    public float minDisplayTime = 2f;   // минимум на экране, сек
    public float fakeLoadTime = 6f;     // за сколько «докрутить» бар до 90%
    public float tipInterval = 4.5f;    // смена совета
    public float fadeTime = 0.6f;       // скорость затемнения

    // Палитра
    private static readonly Color Accent     = Hex("#E53935");
    private static readonly Color TopColor   = Hex("#141C30");
    private static readonly Color BotColor   = Hex("#05070D");
    private static readonly Color BarTrack   = Hex("#242C3F");
    private static readonly Color TextColor  = Hex("#C9D2E3");
    private static readonly Color MutedColor = Hex("#7A86A0");

    private static readonly string[] Tips =
    {
        "Двигатель 5 уровня даёт до +30% к мощности — доводите разработки до конца.",
        "Экономичные двигатели не только дешевле в производстве, но и повышают цену модели.",
        "Надёжность двигателей повышает спрос и снижает рекламации.",
        "Инновационный отдел работает медленно, но верно. «Ускорить» спасает, когда время поджимает.",
        "Следите за модельным рядом: новые машины открывают новые рынки.",
        "Прибыль зависит от баланса цены модели и её себестоимости."
    };

    private CanvasGroup canvasGroup;
    private Text percentText, tipText, statusText;
    private RectTransform fillRect;
    private RectTransform carRect;
    private RectTransform[] wheelRects;
    private float _lastCarP = -1f;
    private float displayProgress;

    private Coroutine tipsCoroutine, dotsCoroutine;

    // ==================== МАШИНКА: ПАРАМЕТРЫ ====================

    private static Sprite _carSprite;   // кузов из PNG
    private static Sprite _wheelSprite; // процедурное колесо

    private const float CarH = 38f;          // высота машинки, px
    private const float WheelNormD = 0.33f;  // диаметр колеса в долях высоты спрайта
    // Центры колёс в долях спрайта (замерены по car_loading.png 894x447)
    private static readonly Vector2[] WheelAnchors =
    {
        new Vector2(0.201f, 0.209f),   // левое колесо
        new Vector2(0.801f, 0.209f)    // правое колесо
    };

    private void Awake()
    {
        BuildUI();
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        yield return Fade(1f);
        tipsCoroutine   = StartCoroutine(TipsLoop());
        dotsCoroutine   = StartCoroutine(DotsLoop());

        // Диагностика: выведем все сцены из Build Settings в консоль
        var sb = new System.Text.StringBuilder("Сцены в Build Settings:");
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            sb.AppendLine().Append(SceneUtility.GetScenePathByBuildIndex(i));
        Debug.Log(sb.ToString());

        var op = SceneManager.LoadSceneAsync(nextSceneName);
        if (op == null)
        {
            if (dotsCoroutine != null) StopCoroutine(dotsCoroutine);
            statusText.text = "ОШИБКА: СЦЕНА НЕ НАЙДЕНА";
            statusText.color = Accent;
            tipText.text = "Добавьте сцену «" + nextSceneName + "» в Build Settings\nи проверьте имя (важен регистр). См. Console.";
            tipText.color = TextColor;
            percentText.text = "";
            Debug.LogError("Сцена «" + nextSceneName + "» не найдена. Полный список — в Console.");
            yield break;
        }
        op.allowSceneActivation = false;

        float elapsed = 0f;       // общее время на экране
        float finalElapsed = 0f;  // время с начала финального рывка 90% → 100%

        while (elapsed < minDisplayTime || finalElapsed < finalCrawlTime)
        {
            elapsed += Time.unscaledDeltaTime;

            float target;
            if (op.progress < 0.89f)
            {
                // Реальная загрузка ещё идёт: комбинация реального и «имитационного» прогресса.
                float real = Mathf.Lerp(0.05f, 0.9f, op.progress / 0.9f);
                float t = Mathf.Clamp01(elapsed / fakeLoadTime);
                float eased = t < 0.3f
                    ? 0.05f + (t / 0.3f) * 0.25f                                  // первые 30% времени — медленный разгон
                    : 0.3f + Mathf.SmoothStep(0f, 0.6f, (t - 0.3f) / 0.7f);       // дальше — плавно до 90%
                float fake = Mathf.Lerp(0.05f, 0.9f, eased);
                target = Mathf.Max(real, fake);
            }
            else
            {
                // Загрузка готова: последние 10% ползем ровно finalCrawlTime секунд.
                finalElapsed += Time.unscaledDeltaTime;
                target = 0.9f + 0.1f * Mathf.SmoothStep(0f, 1f, finalElapsed / finalCrawlTime);
            }

            float rate = Mathf.Max(0.4f, Mathf.Abs(target - displayProgress) * 2.5f);
            displayProgress = Mathf.MoveTowards(displayProgress, target, Time.unscaledDeltaTime * rate);

            fillRect.anchorMax = new Vector2(displayProgress, 1f);
            percentText.text = Mathf.RoundToInt(displayProgress * 100f) + "%";
            UpdateCar(displayProgress);
            yield return null;
        }

        fillRect.anchorMax = new Vector2(1f, 1f);
        percentText.text = "100%";
        UpdateCar(1f);
        yield return new WaitForSeconds(0.4f);
        yield return Fade(0f);

        op.allowSceneActivation = true;
        while (!op.isDone) yield return null;
    }

    // ==================== МАШИНКА НА ДОРОГЕ ====================

    /// Позиция и вращение колёс по текущему прогрессу.
    private void UpdateCar(float p)
    {
        if (carRect == null) return;

        float half = 320f - 12f;   // не выезжаем за края дорожки
        float x = Mathf.Lerp(-half, half, p);

        // подпрыгивание, пока машина движется
        float speed = (_lastCarP >= 0f)
            ? Mathf.Abs(p - _lastCarP) / Mathf.Max(Time.unscaledDeltaTime, 1e-5f)
            : 0f;
        _lastCarP = p;
        float bounce = speed > 0.0005f ? Mathf.Sin(Time.unscaledTime * 18f) * 1.5f : 0f;

        carRect.anchoredPosition = new Vector2(x, 12f + bounce);

        // колёса: 6 оборотов за весь путь
        float rot = p * 360f * 6f;
        if (wheelRects != null)
            foreach (var w in wheelRects)
                w.localEulerAngles = new Vector3(0f, 0f, -rot);
    }

    // ==================== АНИМАЦИИ ====================

    private IEnumerator TipsLoop()
    {
        int i = 0;
        while (true)
        {
            tipText.text = Tips[i];
            yield return FadeText(tipText, 1f, 0.5f);
            float wait = 0f;
            while (wait < tipInterval) { wait += Time.unscaledDeltaTime; yield return null; }
            yield return FadeText(tipText, 0f, 0.5f);
            i = (i + 1) % Tips.Length;
        }
    }

    private IEnumerator DotsLoop()
    {
        string[] dots = { "ЗАГРУЗКА", "ЗАГРУЗКА.", "ЗАГРУЗКА..", "ЗАГРУЗКА..." };
        int i = 0;
        while (true)
        {
            statusText.text = dots[i % dots.Length];
            i++;
            yield return new WaitForSeconds(0.4f);
        }
    }

    private IEnumerator Fade(float to)
    {
        float from = canvasGroup.alpha;
        for (float t = 0f; t < 1f;)
        {
            t += Time.unscaledDeltaTime / fadeTime;
            canvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t));
            yield return null;
        }
    }

    private IEnumerator FadeText(Text text, float to, float dur)
    {
        float from = text.color.a;
        Color c = text.color;
        for (float t = 0f; t < 1f;)
        {
            t += Time.unscaledDeltaTime / dur;
            c.a = Mathf.Lerp(from, to, Mathf.Clamp01(t));
            text.color = c;
            yield return null;
        }
    }

    // ==================== ПОСТРОЕНИЕ UI ====================

    private void BuildUI()
    {
        var canvasGo = new GameObject("LoadingCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        canvasGo.transform.SetParent(transform, false);

        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasGroup = canvasGo.GetComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;

        var root = canvasGo.transform;

        // Фон: вертикальный градиент
        var bg = NewImage(root, "Gradient", SpriteFrom(MakeGradient(TopColor, BotColor)), Color.white);
        Stretch(bg.rectTransform, Vector2.zero, Vector2.one);

        // Виньетка
        var vig = NewImage(root, "Vignette", SpriteFrom(MakeVignette()), Color.white);
        Stretch(vig.rectTransform, Vector2.zero, Vector2.one);

        // Заголовок
        var title = NewText(root, "Title", gameTitle, 64, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        Anchor(title.rectTransform, new Vector2(0.5f, 0.68f), new Vector2(0f, 70f), new Vector2(900f, 90f));

        // Красная акцентная черта
        var line = NewImage(root, "Line", null, Accent);
        Anchor(line.rectTransform, new Vector2(0.5f, 0.64f), Vector2.zero, new Vector2(140f, 3f));

        // Подзаголовок
        var sub = NewText(root, "Subtitle", "СИМУЛЯТОР АВТОМОБИЛЬНОЙ ИМПЕРИИ", 22, TextAnchor.MiddleCenter, MutedColor, FontStyle.Normal);
        Anchor(sub.rectTransform, new Vector2(0.5f, 0.60f), Vector2.zero, new Vector2(800f, 30f));

        // Статус «ЗАГРУЗКА...»
        statusText = NewText(root, "Status", "ЗАГРУЗКА", 20, TextAnchor.MiddleCenter, MutedColor, FontStyle.Bold);
        Anchor(statusText.rectTransform, new Vector2(0.5f, 0.40f), Vector2.zero, new Vector2(400f, 30f));

        // Дорожка — узкая полоса-«дорога»
        var bar = NewImage(root, "Road", null, BarTrack);
        Anchor(bar.rectTransform, new Vector2(0.5f, 0.35f), Vector2.zero, new Vector2(640f, 12f));

        var fill = NewImage(bar.transform, "Fill", null, Accent);
        fill.rectTransform.anchorMin = new Vector2(0f, 0f);
        fill.rectTransform.anchorMax = new Vector2(0f, 1f);
        fill.rectTransform.pivot = new Vector2(0f, 0.5f);
        fill.rectTransform.offsetMin = Vector2.zero;
        fill.rectTransform.offsetMax = Vector2.zero;
        fillRect = fill.rectTransform;
        fillRect.anchorMax = new Vector2(0f, 1f);

        // Разметка дороги — пунктир поверх
        for (int i = 0; i < 8; i++)
        {
            var dash = NewImage(bar.transform, "Dash" + i, null, new Color(1f, 1f, 1f, 0.12f));
            Anchor(dash.rectTransform, new Vector2(0.5f, 0.5f),
                new Vector2(-320f + (i + 0.5f) * 80f, 0f), new Vector2(28f, 2f));
        }

        // Машинка над дорожкой
        BuildCar(bar.transform);

        // Процент
        percentText = NewText(root, "Percent", "0%", 22, TextAnchor.MiddleRight, TextColor, FontStyle.Bold);
        Anchor(percentText.rectTransform, new Vector2(0.5f, 0.35f), new Vector2(340f, -11f), new Vector2(100f, 34f));

        // Совет
        tipText = NewText(root, "Tip", Tips[0], 20, TextAnchor.MiddleCenter, TextColor, FontStyle.Normal);
        tipText.color = new Color(TextColor.r, TextColor.g, TextColor.b, 0f);
        Anchor(tipText.rectTransform, new Vector2(0.5f, 0.22f), Vector2.zero, new Vector2(900f, 60f));

        // Версия
        var ver = NewText(root, "Version", version, 16, TextAnchor.MiddleRight, MutedColor, FontStyle.Normal);
        Anchor(ver.rectTransform, new Vector2(1f, 0f), new Vector2(-30f, 20f), new Vector2(200f, 24f));
    }

    // ==================== МАШИНКА: СБОРКА ====================

    private void BuildCar(Transform parent)
    {
        var carGo = new GameObject("Car", typeof(RectTransform));
        carGo.transform.SetParent(parent, false);
        carRect = carGo.GetComponent<RectTransform>();
        carRect.anchorMin = carRect.anchorMax = new Vector2(0.5f, 0.5f);
        carRect.pivot = new Vector2(0.5f, 0f);
        carRect.anchoredPosition = new Vector2(-308f, 12f);

        // Загрузка спрайта: сначала как Sprite, потом как Texture2D (страховка
        // от импорта Default), затем фолбэк на процедурную машинку.
        if (_carSprite == null)
        {
            _carSprite = Resources.Load<Sprite>("car_loading");
            if (_carSprite == null)
            {
                var tex = Resources.Load<Texture2D>("car_loading");
                if (tex != null)
                {
                    Debug.Log($"[LoadDebug] Texture2D из Resources: OK, {tex.width}x{tex.height} — создаю спрайт");
                    _carSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                                               new Vector2(0.5f, 0.5f), 100f);
                }
            }
            else
                Debug.Log("[LoadDebug] Sprite из Resources: OK");
        }

        if (_carSprite != null)
        {
            // Ширина из пропорций спрайта (894x447 => 2:1), без искажений.
            float aspect = _carSprite.rect.width / _carSprite.rect.height;
            carRect.sizeDelta = new Vector2(CarH * aspect, CarH);
            BuildCarFromSprite(carRect);
        }
        else
        {
            Debug.LogWarning("car_loading.png не найден в Assets/Resources — рисую процедурную машинку");
            carRect.sizeDelta = new Vector2(76f, 38f);
            BuildCarProcedural(carRect);
        }
    }

    /// <summary>Кузов — PNG целиком, колёса — процедурные поверх, крутятся в UpdateCar.</summary>
        private void BuildCarFromSprite(RectTransform car)
    {
        var body = NewImage(car, "CarBody", _carSprite, Color.white);
        Stretch(body.rectTransform, Vector2.zero, Vector2.one);

        // 🆕 Нос вперёд: зеркалим только кузов, колёса остаются на местах
        body.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

        Color rimColor = Hex("#9AA3B5");

        if (_wheelSprite == null) _wheelSprite = MakeWheel();
        wheelRects = new RectTransform[2];
        for (int i = 0; i < 2; i++)
        {
            float d = WheelNormD * CarH;
            // 🆕 Зеркальная позиция колеса: 1 - якорь по X
            float x = (0.5f - WheelAnchors[i].x) * (CarH * 2f);
            float y = WheelAnchors[i].y * CarH;

            var wheelGo = new GameObject("Wheel" + i, typeof(Image));
            wheelGo.transform.SetParent(car, false);
            var img = wheelGo.GetComponent<Image>();
            img.sprite = _wheelSprite;

            var wrt = wheelGo.GetComponent<RectTransform>();
            wrt.anchorMin = wrt.anchorMax = new Vector2(0.5f, 0f);
            wrt.pivot = new Vector2(0.5f, 0.5f);
            wrt.sizeDelta = new Vector2(d, d);
            wrt.anchoredPosition = new Vector2(x, y);

            var spoke = NewImage(wheelGo.transform, "Spoke", null, rimColor);
            Anchor(spoke.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1.5f, d * 0.55f));

            wheelRects[i] = wrt;
        }
    }


    /// <summary>Фолбэк: процедурная машинка, если PNG не загрузился.</summary>
    private void BuildCarProcedural(RectTransform car)
    {
        Color bodyColor  = Hex("#4C7FE0");
        Color cabColor   = Hex("#6E9BE8");
        Color glassColor = Hex("#E8F1FF");
        Color headColor  = new Color(1f, 0.91f, 0.56f);
        Color rimColor   = Hex("#9AA3B5");

        var body = NewImage(car, "Body", SpriteFrom(MakeRoundedRect(72, 20, 9)), bodyColor);
        Anchor(body.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(72f, 20f));

        var cab = NewImage(car, "Cabin", SpriteFrom(MakeRoundedRect(40, 18, 8)), cabColor);
        Anchor(cab.rectTransform, new Vector2(0.5f, 0f), new Vector2(-6f, 27f), new Vector2(40f, 18f));

        var win = NewImage(car, "Window", SpriteFrom(MakeRoundedRect(26, 7, 3)), glassColor);
        Anchor(win.rectTransform, new Vector2(0.5f, 0f), new Vector2(-6f, 29f), new Vector2(26f, 7f));

        var head = NewImage(car, "Headlight", null, headColor);
        Anchor(head.rectTransform, new Vector2(0.5f, 0f), new Vector2(-34f, 14f), new Vector2(4f, 5f));

        if (_wheelSprite == null) _wheelSprite = MakeWheel();
        wheelRects = new RectTransform[2];
        for (int i = 0; i < 2; i++)
        {
            var wheelGo = new GameObject("Wheel" + i, typeof(Image));
            wheelGo.transform.SetParent(car, false);
            var img = wheelGo.GetComponent<Image>();
            img.sprite = _wheelSprite;

            var wrt = wheelGo.GetComponent<RectTransform>();
            wrt.anchorMin = wrt.anchorMax = new Vector2(0.5f, 0f);
            wrt.pivot = new Vector2(0.5f, 0.5f);
            wrt.sizeDelta = new Vector2(18f, 18f);
            wrt.anchoredPosition = new Vector2(i == 0 ? -24f : 24f, 9f);

            var spoke = NewImage(wheelGo.transform, "Spoke", null, rimColor);
            Anchor(spoke.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2f, 10f));

            wheelRects[i] = wrt;
        }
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
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); // Unity 2021+
        if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf"); // старые версии
        return f;
    }

    private static Sprite SpriteFrom(Texture2D tex) =>
        Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));

    /// <summary>Скруглённый прямоугольник с мягким краем.</summary>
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
                float a = Mathf.Clamp01(0.5f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return tex;
    }

    /// <summary>Колесо: тёмный диск со светлым ободом по краю.</summary>
    private static Sprite MakeWheel()
    {
        int s = 64;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        Vector2 c = new Vector2(s / 2f, s / 2f);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c) / (s / 2f - 1f);
                Color col = d > 0.78f ? new Color(0.6f, 0.64f, 0.71f, 1f)   // обод
                                      : new Color(0.08f, 0.09f, 0.12f, Mathf.Clamp01(1.2f - d)); // диск
                tex.SetPixel(x, y, col);
            }
        tex.Apply();
        return SpriteFrom(tex);
    }

    private static Texture2D MakeGradient(Color top, Color bottom)
    {
        var tex = new Texture2D(2, 256, TextureFormat.RGB24, false);
        for (int y = 0; y < 256; y++)
        {
            var c = Color.Lerp(bottom, top, y / 255f);
            tex.SetPixel(0, y, c); tex.SetPixel(1, y, c);
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeVignette()
    {
        int size = 256;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size / 2f, size / 2f);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center) / (size * 0.7f);
                float a = Mathf.Clamp01((d - 0.55f) / 0.45f) * 0.8f;
                tex.SetPixel(x, y, new Color(0f, 0f, 0f, a));
            }
        tex.Apply();
        return tex;
    }
}
