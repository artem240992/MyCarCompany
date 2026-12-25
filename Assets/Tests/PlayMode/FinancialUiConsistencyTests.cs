using System;
using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;          // UnitySetUp / UnityTearDown / UnityTest
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Button = UnityEngine.UIElements.Button;

public class FinancialUiConsistencyTests
{
    [UnitySetUp]
    public IEnumerator SetUp()
    {
        SceneManager.LoadScene("SampleScene");
        yield return null;
        yield return null;
        yield return CloseWhatsNewWindow();

        // Замораживаем время — фоновые списания не искажают проверку баланса.
        // Отключаем компонент: Update() не вызывается — AdvanceMonth() стоит на паузе.
        var time = UnityEngine.Object.FindAnyObjectByType<GameTimeManager>();
        if (time != null) time.enabled = false;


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

    // ---------- Закрытие окна «Что нового» ----------

    static IEnumerator CloseWhatsNewWindow()
    {
        yield return null;
        yield return null; // UI может достраиваться пару кадров после загрузки сцены

        // Основной путь: официальный метод закрытия UIManager
        var ui = GetUi();
        if (ui != null)
        {
            var m = ui.GetType().GetMethod("CloseNewsWindow",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
                null, Type.EmptyTypes, null);
            if (m != null)
            {
                Debug.Log("[TEST] Закрываю «Что нового» методом UIManager.CloseNewsWindow()");
                m.Invoke(ui, null);
            }
        }

        // Страховка: если после метода окно всё ещё где-то видно — ищем и гасим принудительно
        foreach (var doc in UnityEngine.Object.FindObjectsByType<UIDocument>())
        {
            var root = doc != null ? doc.rootVisualElement : null;
            if (root == null) continue;

            VisualElement overlay = null;
            root.Query<Label>().ForEach(label =>
            {
                if (string.IsNullOrEmpty(label.text) || !label.text.Contains("Что нового")) return;
                VisualElement top = label;
                while (top.parent != null && top.parent != root) top = top.parent;
                overlay = top;
            });

            if (overlay == null) continue;

            if (overlay.resolvedStyle.display != DisplayStyle.None)
            {
                Debug.Log($"[TEST] Окно «Что нового» скрыто принудительно (doc={doc.name})");
                overlay.style.display = DisplayStyle.None;
            }
        }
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
        Assert.AreEqual(displayed, spent, 2,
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
        yield return null; // уведомление может прийти с задержкой на кадр


        StringAssert.Contains(
            displayed.ToString(),
            FinancialAudit.LastNotification,
            "Сообщение о нехватке денег должно называть ту же сумму, что и кнопка");
        yield break;
    }
}
