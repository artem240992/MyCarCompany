using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// ==================== АВТОТЕСТЫ ПАНЕЛИ СЛОЖНОСТИ ====================
// PlayMode-тесты: создают GameObject с DifficultySelector, проверяют
// блокировку игры, запись PlayerPrefs, выбор, страховку OnDestroy,
// а также ожидание закрытия окна «Что нового» перед показом панели.
public class DifficultySelectorTests
{
    private const string DiffKey = "Difficulty";
    private const string LoadSaveKey = "mm_pendingLoadSave";

    private float _originalTimeScale;
    private int _savedDifficulty;
    private bool _hadDifficulty;
    private int _savedLoadSave;
    private bool _hadLoadSave;
    private bool _savedWhatsNewOpen;

    [SetUp]
    public void SetUp()
    {
        // Сохраняем окружение, чтобы тесты не портили настройки пользователя.
        _originalTimeScale = Time.timeScale;
        _hadDifficulty = PlayerPrefs.HasKey(DiffKey);
        if (_hadDifficulty) _savedDifficulty = PlayerPrefs.GetInt(DiffKey);
        _hadLoadSave = PlayerPrefs.HasKey(LoadSaveKey);
        if (_hadLoadSave) _savedLoadSave = PlayerPrefs.GetInt(LoadSaveKey);

        PlayerPrefs.DeleteKey(DiffKey);
        PlayerPrefs.DeleteKey(LoadSaveKey);
        Time.timeScale = 1f;
        DifficultySelector.IsWhatsNewOpen = false;   // по умолчанию окна нет
    }

    [TearDown]
    public void TearDown()
    {
        // Гасим созданные панели, чтобы они не мутировали состояние между тестами.
        foreach (var sel in Object.FindObjectsByType<DifficultySelector>(FindObjectsSortMode.None))
            Object.DestroyImmediate(sel.gameObject);

        // Восстанавливаем окружение.
        if (_hadDifficulty) PlayerPrefs.SetInt(DiffKey, _savedDifficulty);
        else PlayerPrefs.DeleteKey(DiffKey);

        if (_hadLoadSave) PlayerPrefs.SetInt(LoadSaveKey, _savedLoadSave);
        else PlayerPrefs.DeleteKey(LoadSaveKey);

        DifficultySelector.IsWhatsNewOpen = false;

        PlayerPrefs.Save();
        Time.timeScale = _originalTimeScale;
    }

    // ---------- 1. Новая игра: панель блокирует игру ----------

    [UnityTest]
    public IEnumerator FreshStart_ShowsPanel_AndPausesGame()
    {
        var go = new GameObject("Selector");
        go.AddComponent<DifficultySelector>();

        Assert.IsTrue(DifficultySelector.Blocking,
            "Пока сложность не выбрана, Blocking должен быть true");
        Assert.IsFalse(DifficultySelector.SelectionDone);
        Assert.AreEqual(-1, DifficultySelector.Index);

        // Панель обязана поставить игру на паузу (Time.timeScale = 0).
        yield return null;
        Assert.AreEqual(0f, Time.timeScale,
            "При открытой панели игра должна стоять на паузе");

        // Канвас построен и перекрывает клики.
        var canvas = Object.FindFirstObjectByType<Canvas>();
        Assert.IsNotNull(canvas, "Панель должна создать канвас");
        var group = canvas.GetComponent<CanvasGroup>();
        Assert.IsNotNull(group);
        Assert.IsTrue(group.blocksRaycasts, "Панель должна блокировать клики в игру");
    }

    // ---------- 2. Клик по кнопке снимает паузу и выбирает сложность ----------

    [UnityTest]
    public IEnumerator ClickButton_SelectsDifficulty_AndUnblocks()
    {
        var go = new GameObject("Selector");
        go.AddComponent<DifficultySelector>();
        yield return null;   // даём Awake построить панель

        var buttons = Object.FindObjectsByType<DifficultyButtonFx>(FindObjectsSortMode.None);
        Assert.AreEqual(3, buttons.Length, "Ожидаются три кнопки сложности");

        // Кликаем по второй (Средняя — индекс 1).
        var target = System.Array.Find(buttons, b => b.index == 1);
        Assert.IsNotNull(target, "Кнопка со index = 1 не найдена");

        target.OnPointerClick(new UnityEngine.EventSystems.PointerEventData(
            UnityEngine.EventSystems.EventSystem.current));

        Assert.IsTrue(DifficultySelector.SelectionDone, "Выбор должен завершиться сразу после клика");
        Assert.AreEqual(1, DifficultySelector.Index);
        Assert.IsFalse(DifficultySelector.Blocking, "После выбора игра не должна блокироваться");
        Assert.AreEqual(1, PlayerPrefs.GetInt(DiffKey, -1),
            "Выбранная сложность должна сохраниться в PlayerPrefs");
    }

    // ---------- 3. Повторный клик игнорируется ----------

    [UnityTest]
    public IEnumerator SecondClick_AfterSelection_IsIgnored()
    {
        var go = new GameObject("Selector");
        go.AddComponent<DifficultySelector>();
        yield return null;

        var buttons = Object.FindObjectsByType<DifficultyButtonFx>(FindObjectsSortMode.None);
        var first = System.Array.Find(buttons, b => b.index == 0);
        var second = System.Array.Find(buttons, b => b.index == 2);

        first.OnPointerClick(new UnityEngine.EventSystems.PointerEventData(
            UnityEngine.EventSystems.EventSystem.current));
        second.OnPointerClick(new UnityEngine.EventSystems.PointerEventData(
            UnityEngine.EventSystems.EventSystem.current));

        Assert.AreEqual(0, DifficultySelector.Index,
            "Второй клик не должен перезаписать уже сделанный выбор");
        Assert.AreEqual(0, PlayerPrefs.GetInt(DiffKey, -1));
    }

    // ---------- 4. «Продолжить»: панель не показывается, пауза не ставится ----------

    [UnityTest]
    public IEnumerator ContinueFlow_SkipsPanel_AndDoesNotPause()
    {
        // Имитируем сохранённую сложность и флаг «Продолжить» из меню.
        PlayerPrefs.SetInt(DiffKey, 2);
        PlayerPrefs.SetInt(LoadSaveKey, 1);

        var go = new GameObject("Selector");
        go.AddComponent<DifficultySelector>();
        yield return null;

        Assert.IsTrue(DifficultySelector.SelectionDone,
            "При «Продолжить» сложность берётся из сейва без показа панели");
        Assert.IsFalse(DifficultySelector.Blocking);
        Assert.AreEqual(2, DifficultySelector.Index);
        Assert.AreEqual(1f, Time.timeScale,
            "Панель в режиме «Продолжить» не должна ставить игру на паузу");

        // Канвас не построен — панели нет на экране.
        Assert.IsNull(Object.FindFirstObjectByType<Canvas>(),
            "При «Продолжить» канвас панели создаваться не должен");
    }

    // ---------- 5. Страховка: уничтожение без выбора размораживает игру ----------

    [UnityTest]
    public IEnumerator DestroyWithoutSelection_RestoresTimeScale()
    {
        var go = new GameObject("Selector");
        go.AddComponent<DifficultySelector>();
        yield return null;
        Assert.AreEqual(0f, Time.timeScale);   // панель поставила паузу

        // Уничтожаем объект «в обход» нормального закрытия — сцена сменилась и т.п.
        Object.DestroyImmediate(go);

        Assert.AreEqual(1f, Time.timeScale,
            "Если панель исчезла без выбора, пауза не должна остаться навсегда");
        Assert.IsFalse(DifficultySelector.SelectionDone,
            "Выбор при этом не должен быть засчитан");
    }

    // ---------- 6. Выбор без менеджера в сцене — не падает, только предупреждение ----------

    [UnityTest]
    public IEnumerator ClickWithoutDifficultyManager_DoesNotThrow()
    {
        var go = new GameObject("Selector");
        go.AddComponent<DifficultySelector>();
        yield return null;

        var buttons = Object.FindObjectsByType<DifficultyButtonFx>(FindObjectsSortMode.None);
        var hard = System.Array.Find(buttons, b => b.index == 2);

        // В тестовой сцене нет DifficultyManager — Select обязан уйти в ветку Warning,
        // а не упасть NRE.
        Assert.DoesNotThrow(() =>
            hard.OnPointerClick(new UnityEngine.EventSystems.PointerEventData(
                UnityEngine.EventSystems.EventSystem.current)));

        Assert.IsTrue(DifficultySelector.SelectionDone,
            "Выбор должен быть зафиксирован даже без менеджера в сцене");
    }

    // ---------- 7. Окно «Что нового»: панель ждёт его закрытия ----------

    [UnityTest]
    public IEnumerator WhatsNewOpen_PanelWaits_UntilWindowClosed()
    {
        // Окно «Что нового» открыто.
        DifficultySelector.IsWhatsNewOpen = true;

        var go = new GameObject("Selector");
        go.AddComponent<DifficultySelector>();
        yield return null;
        yield return null;   // два кадра — убедимся, что панель не построилась

        Assert.IsNull(Object.FindFirstObjectByType<Canvas>(),
            "Пока открыто «Что нового», панель сложности строиться не должна");
        Assert.IsTrue(DifficultySelector.Blocking, "Игра всё равно заблокирована");
        Assert.AreEqual(0f, Time.timeScale,
            "Пауза держится и в ожидании «Что нового», и при выборе сложности");

        // Закрываем «Что нового» — панель должна появиться.
        DifficultySelector.IsWhatsNewOpen = false;
        yield return null;
        yield return null;

        Assert.IsNotNull(Object.FindFirstObjectByType<Canvas>(),
            "После закрытия «Что нового» панель сложности должна появиться");
        Assert.IsFalse(DifficultySelector.SelectionDone, "Выбор ещё не сделан");
        Assert.AreEqual(0f, Time.timeScale, "Пауза сохраняется до выбора сложности");
    }

        // ---------- 8. После выбора из-под «Что нового» всё работает как обычно ----------

    [UnityTest]
    public IEnumerator WhatsNewThenClick_FullFlow_Works()
    {
        DifficultySelector.IsWhatsNewOpen = true;

        var go = new GameObject("Selector");
        go.AddComponent<DifficultySelector>();

        // Ждём, пока панель появится после закрытия окна.
        yield return null;
        DifficultySelector.IsWhatsNewOpen = false;
        yield return null;
        yield return null;

        var buttons = Object.FindObjectsByType<DifficultyButtonFx>(FindObjectsSortMode.None);
        Assert.AreEqual(3, buttons.Length,
            "После закрытия «Что нового» на панели три кнопки сложности");

        var easy = System.Array.Find(buttons, b => b.index == 0);
        easy.OnPointerClick(new UnityEngine.EventSystems.PointerEventData(
            UnityEngine.EventSystems.EventSystem.current));

        Assert.IsTrue(DifficultySelector.SelectionDone);
        Assert.AreEqual(0, DifficultySelector.Index);
        Assert.AreEqual(0, PlayerPrefs.GetInt(DiffKey, -1));

        // Фейд закрытия идёт 0.4 с реального времени — ждём его честно,
        // с запасом, а не считаем кадры.
        yield return new WaitForSecondsRealtime(0.8f);

        Assert.AreEqual(1f, Time.timeScale,
            "После выбора сложности игра должна разморозиться");
        Assert.IsNull(Object.FindFirstObjectByType<Canvas>(),
            "Панель после выбора должна закрыться");
    }
}
