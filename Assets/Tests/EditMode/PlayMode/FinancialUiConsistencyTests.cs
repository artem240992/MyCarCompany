using System;
using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;          // 🆕 UnitySetUp / UnityTearDown / UnityTest
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Button = UnityEngine.UIElements.Button;


public class FinancialUiConsistencyTests
{
    [UnitySetUp]
    public IEnumerator SetUp()
    {
        // Замените на имя вашей игровой сцены с живыми менеджерами:
        SceneManager.LoadScene("SampleScene");
        yield return null;
        yield return null; // даём менеджерам инициализироваться
        FinancialAudit.Reset();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        FinancialAudit.Reset();
        yield break;
    }

    // ---------- Помощники ----------

    static UIManager GetUi() => UnityEngine.Object.FindAnyObjectByType<UIManager>();

    static EconomyManager GetEconomy() =>
        CarCompanyManager.Instance != null ? CarCompanyManager.Instance.EconomyManager : null;

    static int MoneyOf(EconomyManager econ) => (int)econ.Money;
    static void SetMoney(EconomyManager econ, int value) => econ.Money = value;

    /// <summary>Читает приватное поле (включая базовые классы).</summary>
    static T GetField<T>(object owner, string name)
    {
        if (owner == null) return default;
        var type = owner.GetType();
        while (type != null)
        {
            var f = type.GetField(name,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (f != null) return (T)f.GetValue(owner);
            type = type.BaseType;
        }
        return default;
    }

    /// <summary>Нажимает UI Toolkit-кнопку «как игрок»: поднимает событие clicked.</summary>
        /// <summary>Нажимает UI Toolkit-кнопку: сначала через clickable.Invoke(),
    /// затем — отправкой ClickEvent (покрывает RegisterCallback-подписки).</summary>
        /// <summary>Нажимает UI Toolkit-кнопку «как игрок»: отправляет
    /// PointerDown + PointerUp в центр кнопки. Это ровно та пара событий,
    /// на которую реагирует Clickable и по которой поднимается clicked.</summary>
        /// <summary>Нажимает UI Toolkit-кнопку программно: вызывает Clickable.Invoke
    /// через Reflection — сигнатура Invoke различается между версиями Unity,
    /// поэтому пробуем вариант без параметров, затем вариант с EventBase.</summary>
    static void Click(Button b)
    {
        Assert.That(b, Is.Not.Null, "Кнопка не найдена");
        var clickable = b.clickable;
        Assert.That(clickable, Is.Not.Null, "У кнопки нет clickable");

        var type = clickable.GetType();
        var m = type.GetMethod("Invoke",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
            null, Type.EmptyTypes, null);
        if (m == null)
            m = type.GetMethod("Invoke",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
                null, new[] { typeof(EventBase) }, null);
        Assert.That(m, Is.Not.Null, "Не найден метод Invoke у Clickable");

        m.Invoke(clickable, m.GetParameters().Length == 0 ? null : new object[] { null });
    }




    static int ParseCost(string text)
    {
        Assert.IsFalse(string.IsNullOrEmpty(text), "Текст кнопки пуст — кнопка не построена");
        var m = Regex.Match(text, @"\$\s?([0-9\u00A0\s][0-9\u00A0\s,\.]*)");
        Assert.IsTrue(m.Success, $"В тексте «{text}» нет цены в формате $число");
        string digits = Regex.Replace(m.Groups[1].Value, @"[\s\u00A0,\.]", "");
        return int.Parse(digits);
    }

    // ---------- Тест: конвейер ----------

    [UnityTest]
    public IEnumerator ConveyorUpgrade_ButtonText_MatchesDeduction()
    {
        var ui = GetUi();
        Assume.That(ui, Is.Not.Null, "UIManager не найден в сцене");
        var economy = GetEconomy();
        Assume.That(economy, Is.Not.Null, "EconomyManager не найден");

        SetMoney(economy, 10_000_000);
        ui.UpdateUpgradeUI();
        yield return null;

        var btn = GetField<Button>(ui, "buyConveyorButton");
        Assume.That(btn, Is.Not.Null,
            "buyConveyorButton не найден в UIManager — проверьте имя поля");

        int displayed = ParseCost(btn.text);
        int before = MoneyOf(economy);

        Click(btn);

        int spent = before - MoneyOf(economy);
        Assert.AreEqual(displayed, spent,
            $"На кнопке «{btn.text}» (${displayed}), а списано ${spent}");

        yield return null;

        // Путь отказа: при нехватке денег сообщение обязано назвать ту же сумму
        yield return CheckFailureNotification(economy, ui, btn);
    }

    IEnumerator CheckFailureNotification(EconomyManager economy, UIManager ui, Button btn)
    {
        SetMoney(economy, 0);
        ui.UpdateUpgradeUI();
        FinancialAudit.Reset();

        int displayed = ParseCost(btn.text);
        Click(btn);
        yield return null;

        StringAssert.Contains(
            displayed.ToString(),
            FinancialAudit.LastNotification,
            "Сообщение о нехватке денег должно называть ту же сумму, что и кнопка");
        yield break;
    }
}
