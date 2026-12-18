using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// ==================== REFLECTION-ХЕЛПЕР ====================
// Классы ищутся по имени в игровых сборках, методы — с учётом перегрузок.
// Неверная сигнатура даёт понятное падение с пояснением, а не ошибку компиляции.
public static class GameReflection
{
    // Ищет тип по имени: сначала игровые сборки (там пустой namespace — норма),
    // затем прочие, но с фильтром, чтобы не ловить System.Platform и подобные.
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

    // Ищет метод с учётом перегрузок: если их несколько — выбирает по числу аргументов.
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

    public static object New(System.Type type, params object[] args) =>
        System.Activator.CreateInstance(type, args);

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

// ==================== ДИАГНОСТИКА: ЧТО ВНУТРИ КЛАССОВ ====================
// Запускается по правому клику в Test Runner. Вывод в Console с фильтром [Dump].
public class ReflectionDumpTests
{
    [Test]
    public void Dump_ManagersMembers()
    {
        foreach (var name in new[] { "SaveLoadManager", "EconomyManager", "CarCompanyManager" })
        {
            var type = GameReflection.FindType(name);
            if (type == null) { Debug.Log($"[Dump] {name}: НЕ НАЙДЕН"); continue; }

            Debug.Log($"[Dump] ===== {name} =====");

            foreach (var f in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
                Debug.Log($"[Dump] поле  {f.FieldType.Name} {f.Name}");

            foreach (var p in type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
                Debug.Log($"[Dump] св-во {p.PropertyType.Name} {p.Name}");

            foreach (var m in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                if (m.Name.StartsWith("get_") || m.Name.StartsWith("set_")) continue;
                var pars = string.Join(", ", System.Array.ConvertAll(m.GetParameters(), x => x.ParameterType.Name + " " + x.Name));
                Debug.Log($"[Dump] метод {m.ReturnType.Name} {m.Name}({pars})");
            }
        }
    }
}

// ==================== ЭКОНОМИКА ====================
// Имена полей/методов сверены с реальным классом:
// Money (Double), AddMoney(Double), SpendMoney(Double)->bool,
// Reputation (Int32), AddReputation(Int32).
public class EconomyTests
{
    private object _economy;

    [SetUp]
    public void SetUp()
    {
        var go = new GameObject("EconomyManagerUnderTest");
        _economy = go.AddComponent(GameReflection.FindType("EconomyManager"));
    }

    [TearDown]
    public void TearDown()
    {
        if (_economy != null) Object.DestroyImmediate(_economy as Object);
    }

    private double Money() => System.Convert.ToDouble(GameReflection.Get(_economy, "Money"));

    [Test]
    public void SpendMoney_WithinBalance_Succeeds_AndDecreases()
    {
        GameReflection.Set(_economy, "Money", 1000.0);
        var ok = GameReflection.Call(_economy, "SpendMoney", 400.0);
        Assert.AreEqual(true, ok, "Покупка при достаточном балансе должна пройти");
        Assert.AreEqual(600d, Money(), "После траты 400 из 1000 баланс должен стать 600");
    }

    [Test]
    public void SpendMoney_InsufficientFunds_Fails_AndMoneyUnchanged()
    {
        GameReflection.Set(_economy, "Money", 100.0);
        var ok = GameReflection.Call(_economy, "SpendMoney", 500.0);
        Assert.AreEqual(false, ok, "Трата сверх баланса должна вернуть false");
        Assert.AreEqual(100d, Money(), "При неудачной трате баланс меняться не должен");
    }

    [Test]
    public void SpendMoney_NeverNegativeBalance()
    {
        GameReflection.Set(_economy, "Money", 50.0);
        GameReflection.Call(_economy, "SpendMoney", 1000.0);
        Assert.GreaterOrEqual(Money(), 0d, "Баланс не должен уходить в минус");
    }

    [Test]
    public void AddMoney_IncreasesBalance()
    {
        GameReflection.Set(_economy, "Money", 100.0);
        GameReflection.Call(_economy, "AddMoney", 250.0);
        Assert.AreEqual(350d, Money());
    }

    [Test]
    public void AddReputation_ChangesReputation()
    {
        GameReflection.Set(_economy, "Reputation", 10);
        GameReflection.Call(_economy, "AddReputation", 5);
        Assert.AreEqual(15, System.Convert.ToInt32(GameReflection.Get(_economy, "Reputation")),
            "AddReputation(5) при 10 должен дать 15");
    }
}

// ==================== ПЛАТФОРМЫ: УРОВНИ И БОНУСЫ ====================
public class PlatformLevelsTests
{
    private static object MakePlatform()
    {
        var type = GameReflection.FindType("Platform");
        if (type == null) { Assert.Ignore("Тип Platform не найден"); return null; }
        object p;
        try { p = ScriptableObject.CreateInstance(type); }
        catch { p = System.Activator.CreateInstance(type); }
        return p;
    }

    [Test]
    public void NextLevelCost_AtMaxLevel_IsNegative()
    {
        var p = MakePlatform();
        int maxLevel = System.Convert.ToInt32(GameReflection.Get(p, "maxLevel"));
        Assert.Greater(maxLevel, 0, "У платформы должен быть положительный maxLevel");

        GameReflection.Set(p, "currentLevel", maxLevel);
        int cost = System.Convert.ToInt32(GameReflection.Call(p, "get_NextLevelCost"));
        Assert.Less(cost, 0,
            "При достижении maxLevel NextLevelCost должен быть < 0 (признак «максимум», так читает UI)");
    }

    [Test]
    public void NextLevelCost_GrowsWithLevel()
    {
        var p = MakePlatform();
        int maxLevel = System.Convert.ToInt32(GameReflection.Get(p, "maxLevel"));
        int prev = -100;
        for (int level = 0; level < maxLevel; level++)
        {
            GameReflection.Set(p, "currentLevel", level);
            int cost = System.Convert.ToInt32(GameReflection.Call(p, "get_NextLevelCost"));
            Assert.GreaterOrEqual(cost, prev,
                $"Стоимость улучшения не должна уменьшаться с ростом уровня (уровень {level})");
            prev = cost;
        }
    }

    [Test]
    public void Bonuses_NonNegative_AtAnyLevel()
    {
        var p = MakePlatform();
        int maxLevel = System.Convert.ToInt32(GameReflection.Get(p, "maxLevel"));
        for (int level = 0; level <= maxLevel; level++)
        {
            GameReflection.Set(p, "currentLevel", level);
            Assert.GreaterOrEqual(System.Convert.ToSingle(GameReflection.Call(p, "get_CurrentDiscount")), 0f,
                $"Скидка уровня не может быть отрицательной (уровень {level})");
            Assert.GreaterOrEqual(System.Convert.ToSingle(GameReflection.Call(p, "get_CurrentWinterBonus")), 0f,
                $"Зимний бонус не может быть отрицательным (уровень {level})");
            Assert.GreaterOrEqual(System.Convert.ToSingle(GameReflection.Call(p, "get_CurrentTuningBonus")), 0f,
                $"Бонус тюнинга не может быть отрицательным (уровень {level})");
        }
    }
}

// ==================== СОХРАНЕНИЯ: SERIALIZATION (EditMode) ====================
// Файловые SaveGame/LoadGame требуют инициализированного CarCompanyManager,
// поэтому в PlayMode (см. SaveLoadPlayModeTests). Здесь проверяем:
// 1) безопасное деградирование без менеджера;
// 2) сериализацию SaveData напрямую.
// Имена методов сверены с дампом SaveLoadManager:
// SaveGame(Int32), LoadGame(Int32), HasSaveFile(Int32), GetSavePath(Int32).
public class SaveLoadTests
{
    [Test]
    public void SaveGame_WithoutInitializedManager_IsDeferredSafely()
    {
        // В EditMode CarCompanyManager не инициализирован — SaveGame обязан
        // отложить сохранение, не бросая исключений и не создавая файл.
        var type = GameReflection.FindType("SaveLoadManager");
        if (type == null) Assert.Ignore("Тип SaveLoadManager не найден");

        object mgr;
        try { mgr = ScriptableObject.CreateInstance(type); }
        catch { mgr = new GameObject("SaveLoadManagerUnderTest").AddComponent(type); }

        Assert.DoesNotThrow(() => GameReflection.Call(mgr, "SaveGame", 99),
            "SaveGame без менеджера должен деградировать безопасно, а не падать");
        Assert.AreEqual(false, GameReflection.Call(mgr, "HasSaveFile", 99),
            "Отложенное сохранение не должно создавать файл");

        if (mgr is Object o) Object.DestroyImmediate(o);
    }

    [Test]
    public void SaveData_RoundTrip_EconomySurvives()
    {
        // Прямая проверка сериализации в обход файловой системы:
        // FillSaveData(SaveData) -> LoadFromSave(SaveData).
        var economyType = GameReflection.FindType("EconomyManager");
        if (economyType == null) Assert.Ignore("EconomyManager не найден");

        var dataType = GameReflection.FindType("SaveData");
        if (dataType == null) Assert.Ignore("Тип SaveData не найден — уточните имя класса сейв-модели");

        object data;
        try { data = System.Activator.CreateInstance(dataType); }
        catch { data = ScriptableObject.CreateInstance(dataType); }

        var economy = new GameObject("EconomyRoundTrip").AddComponent(economyType);
        GameReflection.Set(economy, "Money", 5555.0);
        GameReflection.Call(economy, "FillSaveData", data);

        GameReflection.Set(economy, "Money", 0.0);
        GameReflection.Call(economy, "LoadFromSave", data);
        Assert.AreEqual(5555d, System.Convert.ToDouble(GameReflection.Get(economy, "Money")),
            "Данные, записанные в SaveData, должны восстановиться через LoadFromSave");
    }
}

// ==================== ЗАЩИТА ОТ ДУБЛЕЙ МЕНЕДЖЕРОВ ====================
public class SingletonSafetyTests
{
    [Test]
    public void CarCompanyManager_Instance_Readable_WithoutException()
    {
        // В EditMode Instance обычно нет — поэтому тест только фиксирует,
        // что обращение к Instance не бросает исключение и не портит состояние.
        var type = GameReflection.FindType("CarCompanyManager");
        Assert.That(type, Is.Not.Null, "Тип CarCompanyManager не найден");
        var prop = type.GetProperty("Instance", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        Assert.That(prop, Is.Not.Null, "У CarCompanyManager нет статического свойства Instance");
        Assert.DoesNotThrow(() => prop.GetValue(null), "Чтение Instance не должно бросать исключений");
    }
}
