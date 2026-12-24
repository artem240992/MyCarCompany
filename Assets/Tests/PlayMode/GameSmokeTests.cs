using System;                          // StringComparison, Type, EventBase-параметры
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

// ==================== ОБЩИЙ СТАРТ ТЕСТА ====================
// Единый порядок для всех PlayMode-тестов: загрузить сцену,
// дать менеджерам инициализироваться (30 кадров), закрыть все окна.
public static class PlayScene
{
    public const string GameSceneName = "SampleScene";

    public static IEnumerator LoadGame()
    {
        var load = SceneManager.LoadSceneAsync(GameSceneName);
        if (load == null)
            Assert.Fail(
                $"Сцена '{GameSceneName}' не найдена. Проверьте имя файла сцены в Assets/Scenes — " +
                "оно должно совпадать буква в букву.");
        yield return load;

        // Даём CarCompanyManager.Start отработать и менеджерам инициализироваться.
        for (int i = 0; i < 30; i++) yield return null;

        // Только после инициализации закрываем «Что нового» и панель сложности:
        // раньше их кнопки ещё не построены, позже — могут перехватить клики теста.
        yield return UiCleanup.CloseAll(
            UnityEngine.Object.FindAnyObjectByType<UIManager>());
    }
}

// ==================== ЗАКРЫТИЕ ОКОН ПЕРЕД ТЕСТОМ ====================
// «Что нового» и панель сложности открываются сами при старте сцены
// и могут перехватывать клики/паузить игру. Перед проверками закрываем всё.
public static class UiCleanup
{
    // Имена и тексты кнопок, которыми закрываются окна и панели в этой игре.
    static readonly string[] CloseMarkers =
    {
        "CloseButton", "closeButton", "BtnClose", "btnClose", "Close",
        "Понятно", "Закрыть", "Продолжить", "Continue", "×"
    };

    public static IEnumerator CloseAll(UIManager ui, int maxRounds = 10)
    {
        if (ui == null) yield break;

        // Панель сложности ставит Time.timeScale = 0 — возвращаем ход времени.
        Time.timeScale = 1f;

        var doc = ui.GetComponent<UIDocument>();
        var root = doc != null ? doc.rootVisualElement : null;
        if (root == null) yield break;

        // Закрываем в несколько заходов: одно окно может открыть следующее.
        for (int round = 0; round < maxRounds; round++)
        {
            bool clickedSomething = false;

            var buttons = root.Query<Button>().ToList();
            foreach (var b in buttons)
            {
                if (b == null || !b.visible) continue;
                if (!MatchesClose(b)) continue;

                ClickThroughClickable(b);
                clickedSomething = true;
                yield return null; // даём окну закрыться и панелям перестроиться
            }

            if (!clickedSomething) yield break;
        }
    }

    static bool MatchesClose(Button b)
    {
        string name = b.name ?? "";
        string text = b.text ?? "";
        foreach (var marker in CloseMarkers)
            if (name.IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        return false;
    }

    static void ClickThroughClickable(Button b)
    {
        var clickable = b.clickable;
        if (clickable == null) return;

        var type = clickable.GetType();
        var m = type.GetMethod("Invoke",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
            null, Type.EmptyTypes, null);
        if (m == null)
            m = type.GetMethod("Invoke",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
                null, new[] { typeof(EventBase) }, null);
        m?.Invoke(clickable, m.GetParameters().Length == 0 ? null : new object[] { null });
    }
}

// ==================== REFLECTION-ХЕЛПЕР ДЛЯ PLAYMODE ====================
// Копия логики GameReflection из EditMode: PlayMode-сборка не ссылается
// на EditMode-тесты, поэтому хелпер живёт здесь под своим именем.
public static class PlayReflection
{
    public static System.Type FindType(string simpleName)
    {
        var assemblies = System.AppDomain.CurrentDomain.GetAssemblies();

        foreach (var asm in assemblies)
        {
            var name = asm.GetName().Name;
            if (name != "GameCode" && name != "Assembly-CSharp") continue;
            var found = TryGetType(asm, simpleName, allowNoNamespace: true);
            if (found != null) return found;
        }

        foreach (var asm in assemblies)
        {
            var name = asm.GetName().Name;
            if (name.StartsWith("System") || name.StartsWith("mscorlib") ||
                name.StartsWith("Unity") || name.StartsWith("netstandard"))
                continue;
            var found = TryGetType(asm, simpleName, allowNoNamespace: false);
            if (found != null) return found;
        }

        return null;
    }

    private static System.Type TryGetType(System.Reflection.Assembly asm, string simpleName, bool allowNoNamespace)
    {
        System.Type[] types;
        try { types = asm.GetTypes(); } catch { return null; }
        foreach (var t in types)
        {
            if (t.Name != simpleName) continue;
            if (t.Namespace != null &&
                (t.Namespace.StartsWith("System") || t.Namespace.StartsWith("Unity") ||
                 t.Namespace.StartsWith("Microsoft")))
                continue;
            if (string.IsNullOrEmpty(t.Namespace) && !allowNoNamespace) continue;
            return t;
        }
        return null;
    }

    public static MethodInfo FindMethod(System.Type type, string methodName, int paramCount = -1)
    {
        var candidates = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            .Where(m => m.Name == methodName)
            .ToArray();
        if (candidates.Length == 0) return null;
        if (candidates.Length == 1) return candidates[0];
        if (paramCount >= 0)
        {
            var exact = candidates.FirstOrDefault(m => m.GetParameters().Length == paramCount);
            if (exact != null) return exact;
        }
        return candidates[0];
    }

    public static object Get(object obj, string memberName)
    {
        Assert.That(obj, Is.Not.Null, $"Объект null — нечего читать {memberName}");
        var type = obj.GetType();
        var prop = type.GetProperty(memberName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (prop != null) return prop.GetValue(obj);
        var field = type.GetField(memberName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.That(field, Is.Not.Null,
            $"В {type.Name} нет поля/свойства '{memberName}'. Пришлите исходник — поправлю тест.");
        return field.GetValue(obj);
    }

    public static void Set(object obj, string memberName, object value)
    {
        var type = obj.GetType();
        var prop = type.GetProperty(memberName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (prop != null) { prop.SetValue(obj, value); return; }
        var field = type.GetField(memberName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.That(field, Is.Not.Null,
            $"В {type.Name} нет поля/свойства '{memberName}'. Пришлите исходник — поправлю тест.");
        field.SetValue(obj, value);
    }

    public static object Call(object obj, string methodName, params object[] args)
    {
        Assert.That(obj, Is.Not.Null, $"Объект null — нечего вызывать {methodName}");
        var method = FindMethod(obj.GetType(), methodName, args != null ? args.Length : 0);
        Assert.That(method, Is.Not.Null,
            $"В {obj.GetType().Name} нет метода '{methodName}'. Пришлите исходник — поправлю тест.");
        return method.Invoke(obj, args);
    }
}

// ==================== СМОУК: ИГРА СТАРТУЕТ И ЖИВЁТ ====================
// В Unity Test Framework любое неожиданное Error/Assert в консоли
// автоматически роняет тест — отдельной проверки не требуется.
public class GameSmokeTests
{
    [UnityTest]
    public IEnumerator MainScene_Loads_AndSimulates30Frames_WithoutErrors()
    {
        // Загрузка + 30 кадров на инициализацию + закрытие окон — единый старт.
        yield return PlayScene.LoadGame();

        // Ещё пара тактов апдейтов на живой сцене.
        for (int i = 0; i < 30; i++) yield return null;
    }

    [UnityTest]
    public IEnumerator SimulatedMinutes_GameDoesNotThrow()
    {
        // 600 кадров при Timescale 10 — ловим ошибки, которые вылезают
        // не при старте, а в процессе симуляции. Окна уже закрыты,
        // так что симуляция идёт в «чистой» игре, как у игрока после старта.
        yield return PlayScene.LoadGame();

        Time.timeScale = 10f;
        for (int i = 0; i < 600; i++) yield return null;
        Time.timeScale = 1f;
    }
}

// ==================== СОХРАНЕНИЯ: PLAYMODE ====================
// Файловые SaveGame/LoadGame требуют инициализированного CarCompanyManager,
// поэтому выполняются на живой сцене. Имена методов сверены с дампом:
// SaveGame(Int32), LoadGame(Int32), HasSaveFile(Int32), GetSavePath(Int32).
// Слоты 99/98 — тестовые, вне игровых 1-3 и автослота 0; файлы удаляются после прогона.
public class SaveLoadPlayModeTests
{
    private const int SlotA = 99;
    private const int SlotB = 98;

    [UnityTest]
    public IEnumerator SaveLoad_FullRoundTrip_OnRunningScene()
    {
        yield return PlayScene.LoadGame();

        object ccm, slm, economy;
        if (!GetManagers(out ccm, out slm, out economy)) yield break;

        PlayReflection.Set(economy, "Money", 7777.0);
        PlayReflection.Call(slm, "SaveGame", SlotA);

        PlayReflection.Set(economy, "Money", 123.0);
        PlayReflection.Call(slm, "SaveGame", SlotB);

        PlayReflection.Set(economy, "Money", 0.0);

        PlayReflection.Call(slm, "LoadGame", SlotA);
        Assert.AreEqual(7777d, MoneyOf(economy), "Слот 99 должен хранить 7777");

        PlayReflection.Call(slm, "LoadGame", SlotB);
        Assert.AreEqual(123d, MoneyOf(economy), "Слот 98 должен хранить 123 — слоты независимы");
    }

    [UnityTest]
    public IEnumerator HasSaveFile_Truthful_AfterRealSave()
    {
        yield return PlayScene.LoadGame();   // 🆕 теперь и здесь окна закрыты

        object ccm, slm, economy;
        if (!GetManagers(out ccm, out slm, out economy)) yield break;

        PlayReflection.Call(slm, "SaveGame", SlotA);
        Assert.AreEqual(true, PlayReflection.Call(slm, "HasSaveFile", SlotA),
            "После реального SaveGame слот должен существовать");
    }

    [TearDown]
    public void TearDown()
    {
        // Убираем тестовые сейвы, чтобы не оставлять мусор у игрока.
        object ccm, slm, economy;
        if (!GetManagersQuiet(out ccm, out slm, out economy)) return;
        foreach (var slot in new[] { SlotA, SlotB })
        {
            try
            {
                var path = (string)PlayReflection.Call(slm, "GetSavePath", slot);
                if (File.Exists(path)) File.Delete(path);
            }
            catch { }
        }
    }

    private static bool GetManagers(out object ccm, out object slm, out object economy)
    {
        ccm = null; slm = null; economy = null;

        var ccmType = PlayReflection.FindType("CarCompanyManager");
        if (ccmType == null) { Assert.Ignore("Тип CarCompanyManager не найден"); return false; }

        var instanceProp = ccmType.GetProperty("Instance",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        ccm = instanceProp != null ? instanceProp.GetValue(null) : null;
        if (ccm == null)
        {
            Assert.Ignore("CarCompanyManager.Instance не инициализирован в сцене");
            return false;
        }

        slm = PlayReflection.Get(ccm, "SaveLoadManager");
        economy = PlayReflection.Get(ccm, "EconomyManager");
        if (slm == null || economy == null)
        {
            Assert.Ignore("SaveLoadManager или EconomyManager не привязаны к CarCompanyManager");
            return false;
        }
        return true;
    }

    private static bool GetManagersQuiet(out object ccm, out object slm, out object economy)
    {
        try { return GetManagers(out ccm, out slm, out economy); }
        catch { ccm = null; slm = null; economy = null; return false; }
    }

    private static double MoneyOf(object e) =>
        System.Convert.ToDouble(PlayReflection.Get(e, "Money"));
}
