using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework; 
using UnityEngine;

/// <summary>
/// Автотест сохранения и загрузки.
/// 1. Полный roundtrip SaveData через JSON: заполняются ВСЕ сериализуемые поля
///    (рефлексией, включая вложенные классы и списки), затем сверяется каждое поле.
/// 2. Roundtrip состояния CarReviewManager: отзывы, ответы компании, goodwill,
///    пресса, жалобы на надёжность.
/// Тесты EditMode — запуск: Window → General → Test Runner.
/// </summary>
public class SaveRoundtripTests
{
    // ========== Тест 1: полный roundtrip SaveData ==========

    [Test]
    public void SaveData_JsonRoundtrip_PreservesAllSerializableFields()
    {
        var original = new SaveData();
        FillObject(original, 0);

        string json = JsonUtility.ToJson(original, false);
        Assert.IsNotEmpty(json, "JsonUtility.ToJson вернул пустую строку");

        var restored = JsonUtility.FromJson<SaveData>(json);
        Assert.IsNotNull(restored, "JsonUtility.FromJson вернул null");

        AssertDeepEqual(original, restored, "root");
    }

    // ========== Тест 2: состояние CarReviewManager ==========

        [Test]
    public void CarReviewManager_StateRoundtrip_PreservesReviewsGoodwillPressComplaints()
    {
        CarReviewManager.ResetInstance();
        var mgr = new CarReviewManager();

        // Отзыв с жалобой на надёжность (маркер ловится RegisterComplaint)
        mgr.AddReviewForTests(new CarReview
        {
            carName = "Седан X", authorName = "Тестер 1", rating = 2,
            text = "Надёжность хромает — стук в двигателе.", month = 3, year = 2026
        });
        // Ещё две жалобы — итого 3, должен включиться штраф −15%
        mgr.AddReviewForTests(new CarReview
        {
            carName = "Седан X", authorName = "Тестер 2", rating = 2,
            text = "Через пару недель заглохла на светофоре. Надёжность под вопросом.", month = 3, year = 2026
        });
        mgr.AddReviewForTests(new CarReview
        {
            carName = "Седан X", authorName = "Тестер 3", rating = 1,
            text = "Машина начала глохнуть на холодную.", month = 4, year = 2026
        });
        // Позитивный отзыв
        mgr.AddReviewForTests(new CarReview
        {
            carName = "Седан X", authorName = "Тестер 4", rating = 5,
            text = "Отличная машина!", month = 4, year = 2026
        });

        // Ответ компании на ВСЕ негативные отзывы — провальный вариант.
        // Три ответа × (−0.05) = goodwill −0.15 → модификатор 0.85.
        mgr.RespondToReview("Седан X", 0, 2);
        mgr.RespondToReview("Седан X", 1, 2);
        mgr.RespondToReview("Седан X", 2, 2);

        // Снимок полного состояния. Прессовый буст дописываем прямо в снимок —
        // как будто до сохранения менеджер успел разыграть автожурнал.
        // ВАЖНО: RestoreState НЕ вызываем на живом менеджере — он полностью
        // замещает состояние и стёр бы отзывы (именно это ломало тест раньше).
        var saved = mgr.CaptureState();
        saved.pressKeys.Add("Седан X");
        saved.pressMonthsLeft.Add(2);
        saved.monthsSincePress = 2;

        CarReviewManager.ResetInstance();
        var restored = new CarReviewManager();
        restored.RestoreStateForTests(saved);

        // Отзывы
        var reviews = restored.GetReviews("Седан X");
        Assert.AreEqual(4, reviews.Count, "Число отзывов после загрузки");
        Assert.AreEqual(2.5f, restored.GetAverageRating("Седан X"), 0.001f, "Средний рейтинг");

        // Ответ компании сохранился
        var negative = reviews[0];
        Assert.IsTrue(negative.companyResponded, "Флаг companyResponded");
        Assert.AreEqual(2, negative.responseIndex, "Вариант ответа");
        Assert.AreEqual(-1, restored.GetUnansweredNegativeReviewIndex("Седан X"),
            "Негативных отзывов без ответа не должно остаться");

        // Goodwill: три провальных ответа по −0.05 = −0.15 (на границе клэмпа) → 0.85
        Assert.AreEqual(0.85f, restored.GetGoodwillModifier("Седан X"), 0.001f, "Goodwill после загрузки");

        // Жалобы: 3 жалобы → штраф −15% сохранён
        Assert.AreEqual(0.85f, restored.GetComplaintModifier("Седан X"), 0.001f, "Штраф жалоб");

        // Пресса: буст и фаза сохранились
        Assert.AreEqual(1.10f, restored.GetPressModifier("Седан X"), 0.001f, "Буст автожурнала");
    }


    // ========== Тест 3 (PlayMode): SaveLoadManager пишет файл и грузит без ошибок ==========

    // Раскомментируй, когда будешь гонять в PlayMode с игровой сценой:
    // требует, чтобы в сцене жили SaveLoadManager и CarCompanyManager с менеджерами.
    //
    // [UnityTest]
    // public IEnumerator SaveLoadManager_WritesFileAndRestoresWithoutErrors()
    // {
    //     var slm = UnityEngine.Object.FindAnyObjectByType<SaveLoadManager>();
    //     Assume.That(slm, Is.Not.Null, "SaveLoadManager отсутствует в сцене");
    //
    //     slm.SaveGame(0);
    //     Assert.IsTrue(System.IO.File.Exists(slm.GetSavePath(0)), "Файл сейва не создан");
    //
    //     slm.LoadGame(0);
    //     Assert.IsNotNull(slm.GetCurrentSaveData(), "currentSaveData не заполнен после загрузки");
    //     yield break;
    // }

    // ================= Наполнение тестовыми данными =================

    private static readonly System.Random Rng = new System.Random(42); // детерминированный набор

    private static void FillObject(object obj, int depth)
    {
        if (obj == null || depth > 8) return;

        foreach (var f in GetSerializableFields(obj.GetType()))
        {
            object value = MakeTestValue(f.FieldType, depth);
            if (value != SkipValue)
                f.SetValue(obj, value);
        }
    }

    private static readonly object SkipValue = new object();

    private static object MakeTestValue(Type t, int depth)
    {
        if (t == typeof(int)) return Rng.Next(1, 5000);
        if (t == typeof(float)) return (float)(Rng.NextDouble() * 900 + 100);
        if (t == typeof(double)) return Rng.NextDouble() * 900 + 100;
        if (t == typeof(long)) return Rng.Next(1, 5000);
        if (t == typeof(bool)) return Rng.Next(2) == 0;
        if (t == typeof(string)) return $"Тест_{Rng.Next(10000)}";
        if (t.IsEnum) return Enum.GetValues(t).GetValue(Rng.Next(Enum.GetValues(t).Length));

        if (t.IsArray)
        {
            int len = 2;
            var arr = (Array)Activator.CreateInstance(t, len);
            for (int i = 0; i < len; i++)
                arr.SetValue(MakeTestValue(t.GetElementType(), depth + 1), i);
            return arr;
        }

        if (IsList(t))
        {
            var list = (IList)Activator.CreateInstance(t);
            Type itemType = t.GetGenericArguments()[0];
            for (int i = 0; i < 2; i++)
            {
                object item = MakeTestValue(itemType, depth + 1);
                if (item != SkipValue) list.Add(item);
            }
            return list;
        }

        if (t.IsValueType) // структуры вроде Color, Vector2
        {
            try
            {
                object boxed = Activator.CreateInstance(t);
                FillObject(boxed, depth + 1);
                return boxed;
            }
            catch { return SkipValue; }
        }

        if (t.IsClass)
        {
            if (typeof(UnityEngine.Object).IsAssignableFrom(t))
                return null; // ссылки на ассеты не заполняем и не сравниваем

            try
            {
                var inst = Activator.CreateInstance(t);
                FillObject(inst, depth + 1);
                return inst;
            }
            catch { return SkipValue; } // нет конструктора без параметров — пропускаем
        }

        return SkipValue;
    }

    private static bool IsList(Type t) =>
        t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>);

    private static IEnumerable<FieldInfo> GetSerializableFields(Type type)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        for (var t = type; t != null && t != typeof(object); t = t.BaseType)
        {
            foreach (var f in t.GetFields(flags))
            {
                bool serializable = f.IsPublic || f.IsDefined(typeof(SerializeField), true);
                if (serializable && !f.IsInitOnly && !f.IsLiteral &&
                    !f.IsDefined(typeof(NonSerializedAttribute), true))
                    yield return f;
            }
        }
    }

    // ================= Сравнение =================

    private static void AssertDeepEqual(object expected, object actual, string path)
    {
        if (expected == null || actual == null)
        {
            Assert.AreEqual(expected, actual, path);
            return;
        }

        Type t = expected.GetType();
        if (t != actual.GetType())
            Assert.Fail($"{path}: типы различаются: {t.Name} vs {actual.GetType().Name}");

        if (t == typeof(float))
        {
            Assert.AreEqual((float)expected, (float)actual, 0.0001f, path);
            return;
        }
        if (t == typeof(double))
        {
            Assert.AreEqual((double)expected, (double)actual, 0.0001, path);
            return;
        }
        if (t.IsPrimitive || t.IsEnum || t == typeof(string))
        {
            Assert.AreEqual(expected, actual, path);
            return;
        }

        if (t.IsArray)
        {
            var ea = (Array)expected;
            var aa = (Array)actual;
            Assert.AreEqual(ea.Length, aa.Length, $"{path}: длина массива");
            for (int i = 0; i < ea.Length; i++)
                AssertDeepEqual(ea.GetValue(i), aa.GetValue(i), $"{path}[{i}]");
            return;
        }

        if (IsList(t))
        {
            var el = (IList)expected;
            var al = (IList)actual;
            Assert.AreEqual(el.Count, al.Count, $"{path}: число элементов списка");
            for (int i = 0; i < el.Count; i++)
                AssertDeepEqual(el[i], al[i], $"{path}[{i}]");
            return;
        }

        if (typeof(UnityEngine.Object).IsAssignableFrom(t))
            return; // ассеты сравниваем только на null

        foreach (var f in GetSerializableFields(t))
            AssertDeepEqual(f.GetValue(expected), f.GetValue(actual), $"{path}.{f.Name}");
    }
}
