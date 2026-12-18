using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

// ==================== ОКНО «ЧТО НОВОГО» (версия с внедрением) ====================
// Окно добавляется последним элементом в дерево главного игрового UI,
// поэтому гарантированно выше всех элементов и первым получает клики —
// независимо от Panel Settings и Sort Order отдельных UIDocument.
public class WhatsNewController : MonoBehaviour
{
    [Header("Настройки")]
    [SerializeField] private KeyCode _toggleKey = KeyCode.N;
    [SerializeField] private VisualTreeAsset _windowAsset; // перетащите WhatsNew.uxml

    private VisualElement _root;
    private Label _notes;
    private Label _title;
    private bool _pausedByThisWindow;
    private float _timeScaleBeforePause = 1f;

    private static string NotesPath =>
        Path.Combine(Application.streamingAssetsPath, "WhatsNew.txt");

    private void OnEnable()
    {
        StartCoroutine(AttachWhenReady());
    }

    private IEnumerator AttachWhenReady()
    {
        // Ждём UIDocument главного игрового UI (не наш собственный).
        UIDocument mainDoc = null;
        for (int i = 0; i < 300 && mainDoc == null; i++)
        {
            foreach (var doc in FindObjectsOfType<UIDocument>())
            {
                if (doc.gameObject == gameObject) continue;
                if (doc.rootVisualElement != null && doc.rootVisualElement.childCount > 0)
                {
                    mainDoc = doc;
                    break;
                }
            }
            if (mainDoc == null) yield return null;
        }

        if (mainDoc == null)
        {
            Debug.LogError("[WhatsNew] Не найден UIDocument игрового UI (MainUI).");
            yield break;
        }
        if (_windowAsset == null)
        {
            Debug.LogError("[WhatsNew] Не назначен ассет окна — перетащите WhatsNew.uxml в поле 'Window Asset'.");
            yield break;
        }

        // Внедряем окно последним ребёнком: последний = верхний для отрисовки и кликов.
        #if UNITY_EDITOR
        if (_windowAsset != null)
            Debug.Log($"[WhatsNew] Используется шаблон: {UnityEditor.AssetDatabase.GetAssetPath(_windowAsset)}");
        #endif

        var clone = _windowAsset.Instantiate();
        if (clone == null)
        {
            #if UNITY_EDITOR
        if (_windowAsset != null)
            Debug.Log($"[WhatsNew] Используется шаблон: {UnityEditor.AssetDatabase.GetAssetPath(_windowAsset)}");
        #endif
            Debug.LogError("[WhatsNew] Instantiate вернул null — файл в Resources повреждён или это не UXML.");
            yield break;
        }
        mainDoc.rootVisualElement.Add(clone);

        // Растягиваем сам клон на весь экран: иначе обёртка живёт в потоке
        // главного UI и её позицию диктуют его flex-настройки.
        clone.style.position = Position.Absolute;
        clone.style.left = 0; clone.style.top = 0;
        clone.style.right = 0; clone.style.bottom = 0;

        // Обёртка не должна перехватывать клики: когда окно скрыто,
        // она превратилась бы в невидимую плёнку над всем интерфейсом.
        clone.pickingMode = PickingMode.Ignore;

        // Ищем корень окна: сначала среди потомков, затем проверяем сам клон.


        // Ищем корень окна: сначала среди потомков, затем проверяем сам клон.
        _root = clone.Q("WhatsNewRoot");
        if (_root == null && clone.name == "WhatsNewRoot") _root = clone;
        if (_root == null)
        {
            foreach (var child in clone.Children())
            {
                if (child.name == "WhatsNewRoot") { _root = child; break; }
            }
        }

        if (_root == null)
        {
            var names = new System.Collections.Generic.List<string>();
            names.Add(clone.name.Length > 0 ? clone.name : "(без имени)");
            foreach (var child in clone.Children())
                names.Add(child.name.Length > 0 ? child.name : "(без имени)");
            Debug.LogError("[WhatsNew] Элемент 'WhatsNewRoot' не найден в шаблоне. " +
                           "Элементы шаблона: " + string.Join(", ", names));
            yield break;
        }

        // Поиски полей — только после того, как _root гарантированно найден.
        _notes = _root.Q<Label>("NotesText");
        _title = _root.Q<Label>("Title");

        var dim = _root.Q<VisualElement>("Dim");
        var panel = _root.Q<VisualElement>("Panel");

        _root.Q<Button>("CloseButton")?.RegisterCallback<ClickEvent>(_ => Close());
        _root.Q<Button>("OkButton")?.RegisterCallback<ClickEvent>(_ => Close());
        dim?.RegisterCallback<ClickEvent>(_ => Close());

        ApplyStyles(dim, panel);
        Hide();
        StartCoroutine(LoadNotes());
        StartCoroutine(OpenAfterFrame());
    }

    private void ApplyStyles(VisualElement dim, VisualElement panel)
    {
        _root.style.position = Position.Absolute;
        _root.style.left = 0; _root.style.top = 0;
        _root.style.right = 0; _root.style.bottom = 0;
        _root.style.alignItems = Align.Center;
        _root.style.justifyContent = Justify.Center;

        if (dim != null)
        {
            dim.style.position = Position.Absolute;
            dim.style.left = 0; dim.style.top = 0;
            dim.style.right = 0; dim.style.bottom = 0;
            dim.style.backgroundColor = new Color(0.02f, 0.03f, 0.06f, 0.72f);
        }

        if (panel != null)
        {
            panel.style.width = 640;
            panel.style.maxHeight = Length.Percent(70);
            panel.style.backgroundColor = new Color(0.086f, 0.106f, 0.165f);
            panel.style.borderTopLeftRadius = 14;
            panel.style.borderTopRightRadius = 14;
            panel.style.borderBottomLeftRadius = 14;
            panel.style.borderBottomRightRadius = 14;
            panel.style.borderTopWidth = 1;
            panel.style.borderBottomWidth = 1;
            panel.style.borderLeftWidth = 1;
            panel.style.borderRightWidth = 1;
            panel.style.borderTopColor = new Color(0.47f, 0.63f, 1f, 0.35f);
            panel.style.borderBottomColor = new Color(0.47f, 0.63f, 1f, 0.35f);
            panel.style.borderLeftColor = new Color(0.47f, 0.63f, 1f, 0.35f);
            panel.style.borderRightColor = new Color(0.47f, 0.63f, 1f, 0.35f);
            panel.style.paddingTop = 24; panel.style.paddingBottom = 24;
            panel.style.paddingLeft = 28; panel.style.paddingRight = 28;
            panel.style.flexDirection = FlexDirection.Column;
        }

                var header = _title != null ? _title.parent : null;
        if (header != null)
        {
            header.style.flexDirection = FlexDirection.Row;
            header.style.justifyContent = Justify.SpaceBetween;
            header.style.alignItems = Align.FlexStart;
            header.style.flexWrap = Wrap.Wrap;      // длинный заголовок переносится
            header.style.marginBottom = 8;
        }

        if (_title != null)
        {
            _title.style.fontSize = 26;
            _title.style.unityFontStyleAndWeight = FontStyle.Bold;
            _title.style.color = new Color(0.92f, 0.94f, 1f);
            _title.style.whiteSpace = WhiteSpace.Normal;  // разрешаем переносы строк
            _title.style.flexGrow = 1;
            _title.style.flexShrink = 1;
        }


        var close = _root.Q<Button>("CloseButton");
        if (close != null)
        {
            close.style.width = 34; close.style.height = 34;
            close.style.borderTopLeftRadius = 8;
            close.style.borderTopRightRadius = 8;
            close.style.borderBottomLeftRadius = 8;
            close.style.borderBottomRightRadius = 8;
            close.style.backgroundColor = new Color(0.24f, 0.27f, 0.39f, 0.5f);
            close.style.color = new Color(0.86f, 0.89f, 0.96f);
            close.style.fontSize = 16;
        }

        var rule = _root.Q<VisualElement>(className: "wn-rule");
        if (rule != null)
        {
            rule.style.height = 2;
            rule.style.backgroundColor = new Color(0.35f, 0.55f, 1f, 0.5f);
            rule.style.marginBottom = 14;
        }

        var scroll = _root.Q<ScrollView>("NotesScroll");
        if (scroll != null)
        {
            scroll.style.flexGrow = 1;
            scroll.style.marginBottom = 16;
        }

        if (_notes != null)
        {
            _notes.style.color = new Color(0.80f, 0.84f, 0.92f, 0.92f);
            _notes.style.fontSize = 16;
            _notes.style.whiteSpace = WhiteSpace.Normal;
        }

        var ok = _root.Q<Button>("OkButton");
        if (ok != null)
        {
            ok.style.height = 46;
            ok.style.borderTopLeftRadius = 10;
            ok.style.borderTopRightRadius = 10;
            ok.style.borderBottomLeftRadius = 10;
            ok.style.borderBottomRightRadius = 10;
            ok.style.backgroundColor = new Color(0.27f, 0.39f, 0.67f, 0.65f);
            ok.style.borderTopWidth = 1;
            ok.style.borderBottomWidth = 1;
            ok.style.borderLeftWidth = 1;
            ok.style.borderRightWidth = 1;
            ok.style.borderTopColor = new Color(0.55f, 0.71f, 1f, 0.5f);
            ok.style.borderBottomColor = new Color(0.55f, 0.71f, 1f, 0.5f);
            ok.style.borderLeftColor = new Color(0.55f, 0.71f, 1f, 0.5f);
            ok.style.borderRightColor = new Color(0.55f, 0.71f, 1f, 0.5f);
            ok.style.color = new Color(0.92f, 0.94f, 1f);
            ok.style.fontSize = 18;
            ok.style.unityFontStyleAndWeight = FontStyle.Bold;
        }
    }

    private IEnumerator OpenAfterFrame()
    {
        yield return null;
        Open();
    }

    private void Update()
    {
        if (_root == null) return;

        if (Input.GetKeyDown(_toggleKey))
        {
            if (_root.style.display == DisplayStyle.Flex) Close();
            else Open();
        }
    }

    public void Open()
    {
        if (_root == null || _pausedByThisWindow) return;

        _timeScaleBeforePause = Time.timeScale;
        Time.timeScale = 0f;
        _pausedByThisWindow = true;

        _root.style.display = DisplayStyle.Flex;
    }

    public void Close()
    {
        if (_root == null || !_pausedByThisWindow) return;

        Time.timeScale = _timeScaleBeforePause;
        _pausedByThisWindow = false;

        _root.style.display = DisplayStyle.None;
    }

    private void Hide()
    {
        if (_root != null) _root.style.display = DisplayStyle.None;
    }

    private IEnumerator LoadNotes()
    {
        if (!File.Exists(NotesPath))
        {
            if (_notes != null) _notes.text = "Файл WhatsNew.txt не найден в StreamingAssets.";
            yield break;
        }

#if UNITY_EDITOR || UNITY_STANDALONE
        string text = File.ReadAllText(NotesPath);
#else
        string text = "";
        using (var req = UnityEngine.Networking.UnityWebRequest.Get(NotesPath))
        {
            yield return req.SendWebRequest();
            text = req.downloadHandler.text;
        }
#endif
        if (_notes != null) _notes.text = text.Trim();

        if (_title != null)
        {
            foreach (var line in text.Split('\n'))
            {
                var trimmed = line.Trim();
                if (trimmed.Length == 0) continue;
                _title.text = $"Что нового — {trimmed}";
                break;
            }
        }
    }

    private void OnDisable()
    {
        if (_pausedByThisWindow)
        {
            Time.timeScale = _timeScaleBeforePause;
            _pausedByThisWindow = false;
        }
    }
}
