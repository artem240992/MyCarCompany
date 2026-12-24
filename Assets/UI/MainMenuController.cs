using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;

// ==================== ГЛАВНОЕ МЕНЮ: появление, анимации, навигация ====================
public class MainMenuController : MonoBehaviour
{
    [Header("Ассеты")]
    [SerializeField] private VisualTreeAsset _menuAsset;

    [Header("Навигация")]
    [Tooltip("Имя игровой сцены (та, где живут CarCompanyManager и UIManager)")]
    [SerializeField] private string _gameSceneName = "SampleScene";
    [SerializeField] private float _staggerDelay = 0.09f;

    private VisualElement _root;
    private Label _version;
    private Label _title;
    private VisualElement _bg;
    private VisualElement _titleRule;
    private Button _continueButton;

    // Ключи флагов для передачи решения в игровую сцену.
    public const string NewGameFlag = "mm_pendingNewGame";
    public const string LoadSaveFlag = "mm_pendingLoadSave";
    public const string LastSlotKey = "mm_lastSaveSlot";

    // ==================== ЖИЗНЕННЫЙ ЦИКЛ ====================

    private void OnEnable()
    {
        var doc = GetComponent<UIDocument>();
        if (doc == null || _menuAsset == null) return;
        if (doc.rootVisualElement == null) return;

        // UIDocument сам создаёт дерево из _menuAsset (визуал уже назначен в инспекторе).
        // Клон вручную НЕ делаем — иначе меню рисуется дважды и верхний экземпляр
        // перекрывает кнопки нижнего.

        _root = doc.rootVisualElement.Q("MainMenuRoot");
        if (_root == null)
        {
            Debug.LogWarning("[MainMenu] MainMenuRoot не найден в разметке");
            return;
        }

        _title = _root.Q<Label>("GameTitle");
        _bg = _root.Q("BgGradient");
        _titleRule = _root.Q("TitleRule");
        _version = _root.Q<Label>("VersionLabel");
        // Версия из Project Settings → Player → Version (PlayerSettings.bundleVersion)
        if (_version != null)
            _version.text = $"v{Application.version}";

        // ---------- Навигация ----------
        Wire("NewGameButton", OnNewGame);
        Wire("ContinueButton", OnContinue);
        Wire("SettingsButton", OnSettings);
        Wire("QuitButton", OnQuit);
        _continueButton = _root.Q<Button>("ContinueButton");
        UpdateContinueAvailability();
        ResolveGameSceneName();

        // ---------- Анимация появления ----------
        StartIntro();
    }

    private void Update()
    {
        TickIntro();
        PulseTitle();
        BreatheBg();
    }

    private void OnDisable()
    {
        _introTargets = null;
        _introTime = -1f;
    }

    // ==================== НАВИГАЦИЯ ====================

    private void OnNewGame()
    {
        PlayerPrefs.SetInt(NewGameFlag, 1);
        PlayerPrefs.SetInt(LoadSaveFlag, 0);
        PlayerPrefs.Save();
        SceneManager.LoadScene(_gameSceneName);
    }

    private void OnContinue()
    {
        PlayerPrefs.SetInt(NewGameFlag, 0);
        PlayerPrefs.SetInt(LoadSaveFlag, 1);
        PlayerPrefs.Save();
        SceneManager.LoadScene(_gameSceneName);
    }

    private void OnSettings()
    {
        // Заготовка: панель настроек появится в следующей итерации.
        Debug.Log("[MainMenu] Настройки — панель в разработке");
    }

    private void OnQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// Кнопка «Продолжить» активна только при наличии сохранений.
    private void UpdateContinueAvailability()
    {
        if (_continueButton == null) return;
        _continueButton.SetEnabled(HasAnySave());
    }

    /// Проверка сохранений: смотрим файлы сейвов в persistentDataPath.
    /// Если у вас файлы лежат под другими именами — поправьте шаблон ниже.
    private bool HasAnySave()
    {
        try
        {
            var dir = Application.persistentDataPath;
            foreach (var file in Directory.GetFiles(dir))
                if (file.Contains("save") || file.Contains("Save") || file.Contains("slot"))
                    return true;
        }
        catch { /* нет доступа к диску — считаем, что сейвов нет */ }
        return false;
    }

    private void Wire(string name, System.Action handler)
    {
        var btn = _root.Q<Button>(name);
        if (btn == null)
        {
            Debug.LogWarning($"[MainMenu] Кнопка '{name}' не найдена в разметке");
            return;
        }
        btn.clicked -= handler;   // защита от двойной подписки
        btn.clicked += handler;
    }

    /// Если записанное имя сцены не входит в список билда — берём
    /// игровую сцену из списка билда (первую не-менюшную).
    private void ResolveGameSceneName()
    {
#if UNITY_EDITOR
        if (SceneInBuild(_gameSceneName)) return;

        for (int i = 0; i < UnityEditor.EditorBuildSettings.scenes.Length; i++)
        {
            var s = UnityEditor.EditorBuildSettings.scenes[i];
            if (!s.enabled) continue;
            string name = System.IO.Path.GetFileNameWithoutExtension(s.path);
            if (name != "MainMenu" && name != "MainMenu2")
            {
                Debug.Log($"[MainMenu] Сцена '{_gameSceneName}' не в билде — " +
                          $"беру '{name}' из списка билда");
                _gameSceneName = name;
                return;
            }
        }
        Debug.LogWarning("[MainMenu] В списке билда нет игровой сцены. " +
                         "File → Build Profiles → Scene List.");
#endif
    }

    private static bool SceneInBuild(string sceneName)
    {
#if UNITY_EDITOR
        foreach (var s in UnityEditor.EditorBuildSettings.scenes)
            if (s.enabled && System.IO.Path.GetFileNameWithoutExtension(s.path) == sceneName)
                return true;
#endif
        return false;
    }

    // ==================== АНИМАЦИИ ====================

    // --- Появление: один тикер вместо schedule-таймеров, кнопки доезжают гарантированно ---
    private float _introTime = -1f;
    private VisualElement[] _introTargets;

    private void StartIntro()
    {
        var logo = _root.Q("LogoBlock");
        var buttons = _root.Q("ButtonsBlock");
        var version = _root.Q("VersionLabel");

        var list = new List<VisualElement>();
        if (logo != null) list.Add(logo);
        if (buttons != null) list.AddRange(buttons.Children());
        if (version != null) list.Add(version);

        _introTargets = list.ToArray();
        _introTime = 0f;
    }

    private void TickIntro()
    {
        if (_introTargets == null || _introTime < 0f) return;

        _introTime += Time.unscaledDeltaTime;
        for (int i = 0; i < _introTargets.Length; i++)
        {
            float start = 0.25f + _staggerDelay * i;
            float t = Mathf.Clamp01((_introTime - start) / 0.5f);
            _introTargets[i].style.opacity = t;
        }

        if (_introTime > 2f)
        {
            // Финальная страховка: всё явно непрозрачно.
            foreach (var el in _introTargets)
                el.style.opacity = 1f;
            _introTargets = null;
            _introTime = -1f;
        }
    }

    // --- Пульсация заголовка ---
    private float _pulseTime;
    private void PulseTitle()
    {
        if (_title == null) return;
        _pulseTime += Time.unscaledDeltaTime;
        float glow = 0.5f + 0.5f * Mathf.Sin(_pulseTime * 1.6f);
        _title.style.color = Color.Lerp(
            new Color(0.88f, 0.91f, 0.98f),
            new Color(0.65f, 0.80f, 1.0f),
            glow);
        if (_titleRule != null)
            _titleRule.style.opacity = 0.6f + 0.4f * glow;
    }

    // --- «Дыхание» фона ---
    private float _bgTime;
    private void BreatheBg()
    {
        if (_bg == null) return;
        _bgTime += Time.unscaledDeltaTime;
        float t = 0.5f + 0.5f * Mathf.Sin(_bgTime * 0.35f);
        _bg.style.backgroundColor = Color.Lerp(
            new Color(0.03f, 0.05f, 0.10f), new Color(0.06f, 0.09f, 0.18f), t);
    }
}
