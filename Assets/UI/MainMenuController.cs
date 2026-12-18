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
    private Label _title;
    private VisualElement _bg;
    private Button _continueButton;

    // Ключи флагов для передачи решения в игровую сцену.
    public const string NewGameFlag = "mm_pendingNewGame";
    public const string LoadSaveFlag = "mm_pendingLoadSave";
    public const string LastSlotKey = "mm_lastSaveSlot";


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
            if (name != "MainMenu")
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



    private void OnEnable()
    {
        var doc = GetComponent<UIDocument>();
        if (doc == null || _menuAsset == null) return;

        var holder = doc.rootVisualElement;
        var clone = _menuAsset.Instantiate();
        clone.style.position = Position.Absolute;
        clone.style.left = 0; clone.style.top = 0;
        clone.style.right = 0; clone.style.bottom = 0;
        clone.pickingMode = PickingMode.Ignore;
        holder.Add(clone);

        _root = clone.Q("MainMenuRoot");
        if (_root == null) return;

        _title = _root.Q<Label>("GameTitle");
        _bg = _root.Q("BgGradient");

        // ---------- Навигация ----------
        Wire("NewGameButton", OnNewGame);
        Wire("ContinueButton", OnContinue);
        Wire("SettingsButton", OnSettings);
        Wire("QuitButton", OnQuit);
        _continueButton = _root.Q<Button>("ContinueButton");
        UpdateContinueAvailability();
        // ---------- Навигация ----------
        Wire("NewGameButton", OnNewGame);
        Wire("ContinueButton", OnContinue);
        Wire("SettingsButton", OnSettings);
        Wire("QuitButton", OnQuit);
        _continueButton = _root.Q<Button>("ContinueButton");
        UpdateContinueAvailability();
        ResolveGameSceneName();

        // ---------- Анимации (как раньше) ----------
        var logo = _root.Q("LogoBlock");
        var buttons = _root.Q("ButtonsBlock");
        var version = _root.Q("VersionLabel");

        SetInvisible(logo, -30f);
        int i = 0;
        if (buttons != null)
            foreach (var btn in buttons.Children())
                SetInvisible(btn, 24f, _staggerDelay * i++);
        SetInvisible(version, 0f);

        scheduleFade(logo, 0f);
        i = 0;
        if (buttons != null)
            foreach (var btn in buttons.Children())
                scheduleFade(btn, 0.25f + _staggerDelay * i++);
        scheduleFade(version, 0.8f);

        if (_title != null)
            _title.schedule.Execute(PulseTitle).Every(16);
        if (_bg != null)
            _bg.schedule.Execute(BreatheBg).Every(16);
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

    // ==================== АНИМАЦИИ ====================

    private void SetInvisible(VisualElement el, float shiftY, float delay = 0f)
    {
        if (el == null) return;
        el.style.opacity = 0f;
        el.style.translate = new Translate(0, shiftY, 0);
        el.style.transitionProperty = new List<StylePropertyName> { "opacity", "translate" };
        el.style.transitionDuration = new List<TimeValue> { 0.5f, 0.5f };
        el.style.transitionDelay = new List<TimeValue> { delay * 1000f, delay * 1000f };
    }

    private void scheduleFade(VisualElement el, float delay)
    {
        if (el == null) return;
        el.schedule.Execute(() =>
        {
            el.style.opacity = 1f;
            el.style.translate = new Translate(0, 0, 0);
        }).StartingIn((int)(delay * 1000));
    }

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
        var rule = _root.Q("TitleRule");
        if (rule != null)
            rule.style.opacity = 0.6f + 0.4f * glow;
    }

    private float _bgTime;
    private void BreatheBg()
    {
        _bgTime += Time.unscaledDeltaTime;
        float t = 0.5f + 0.5f * Mathf.Sin(_bgTime * 0.35f);
        _bg.style.backgroundColor = Color.Lerp(
            new Color(0.03f, 0.05f, 0.10f), new Color(0.06f, 0.09f, 0.18f), t);
    }
}
