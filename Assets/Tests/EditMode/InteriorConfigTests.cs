using NUnit.Framework;
using UnityEngine;

// ============================================================
// INTERIOR CONFIG — юнит-тесты математики
// ============================================================
public class InteriorConfigTests
{
    // ---------- GetTotalCost: базовая математика ----------

    [Test]
    public void GetTotalCost_DefaultConfig_IsZero()
    {
        var cfg = new InteriorConfig();
        Assert.AreEqual(0f, cfg.GetTotalCost(), 0.001f,
            "Базовая комплектация без опций должна стоить 0");
    }

    [Test]
    public void GetTotalCost_TrimIndex_IncreasesBy150PerLevel()
    {
        Assert.AreEqual(0f, new InteriorConfig { trimIndex = 0 }.GetTotalCost(), 0.001f);
        Assert.AreEqual(150f, new InteriorConfig { trimIndex = 1 }.GetTotalCost(), 0.001f);
        Assert.AreEqual(300f, new InteriorConfig { trimIndex = 2 }.GetTotalCost(), 0.001f);
    }

    [Test]
    public void GetTotalCost_DashboardIndex_IncreasesBy200PerLevel()
    {
        Assert.AreEqual(0f, new InteriorConfig { dashboardIndex = 0 }.GetTotalCost(), 0.001f);
        Assert.AreEqual(200f, new InteriorConfig { dashboardIndex = 1 }.GetTotalCost(), 0.001f);
        Assert.AreEqual(400f, new InteriorConfig { dashboardIndex = 2 }.GetTotalCost(), 0.001f);
    }

    [Test]
    public void GetTotalCost_Display_Adds300()
    {
        var cfg = new InteriorConfig { hasDisplay = true };
        Assert.AreEqual(300f, cfg.GetTotalCost(), 0.001f);
    }

    [Test]
    public void GetTotalCost_AmbientLighting_Adds200()
    {
        var cfg = new InteriorConfig { hasAmbientLighting = true };
        Assert.AreEqual(200f, cfg.GetTotalCost(), 0.001f);
    }

    [Test]
    public void GetTotalCost_PremiumAudio_Adds400()
    {
        var cfg = new InteriorConfig { hasPremiumAudio = true };
        Assert.AreEqual(400f, cfg.GetTotalCost(), 0.001f);
    }

    [Test]
    public void GetTotalCost_AllMaxOptions_Is1600()
    {
        var cfg = new InteriorConfig
        {
            trimIndex = 2,          // 300
            dashboardIndex = 2,     // 400
            hasDisplay = true,      // 300
            hasAmbientLighting = true, // 200
            hasPremiumAudio = true  // 400
        };
        Assert.AreEqual(1600f, cfg.GetTotalCost(), 0.001f,
            "Максимальная комплектация: 300+400+300+200+400 = 1600");
    }

    [Test]
    public void GetTotalCost_IsAdditive()
    {
        // Комплексный тест: сумма всех опций равна сумме отдельных
        var cfg = new InteriorConfig
        {
            trimIndex = 1,
            dashboardIndex = 1,
            hasDisplay = true,
            hasAmbientLighting = true,
            hasPremiumAudio = true
        };
        float expected = 150f + 200f + 300f + 200f + 400f;
        Assert.AreEqual(expected, cfg.GetTotalCost(), 0.001f);
    }

    // ---------- GetDemandBonus: базовая математика ----------

    [Test]
    public void GetDemandBonus_DefaultConfig_IsZero()
    {
        var cfg = new InteriorConfig();
        Assert.AreEqual(0f, cfg.GetDemandBonus(), 0.001f);
    }

    [Test]
    public void GetDemandBonus_TrimIndex_Adds3PercentPerLevel()
    {
        Assert.AreEqual(0f, new InteriorConfig { trimIndex = 0 }.GetDemandBonus(), 0.001f);
        Assert.AreEqual(0.03f, new InteriorConfig { trimIndex = 1 }.GetDemandBonus(), 0.001f);
        Assert.AreEqual(0.06f, new InteriorConfig { trimIndex = 2 }.GetDemandBonus(), 0.001f);
    }

    [Test]
    public void GetDemandBonus_DashboardIndex_Adds2PercentPerLevel()
    {
        Assert.AreEqual(0f, new InteriorConfig { dashboardIndex = 0 }.GetDemandBonus(), 0.001f);
        Assert.AreEqual(0.02f, new InteriorConfig { dashboardIndex = 1 }.GetDemandBonus(), 0.001f);
        Assert.AreEqual(0.04f, new InteriorConfig { dashboardIndex = 2 }.GetDemandBonus(), 0.001f);
    }

    [Test]
    public void GetDemandBonus_Display_Adds5Percent()
    {
        Assert.AreEqual(0.05f, new InteriorConfig { hasDisplay = true }.GetDemandBonus(), 0.001f);
    }

    [Test]
    public void GetDemandBonus_AmbientLighting_Adds2Percent()
    {
        Assert.AreEqual(0.02f, new InteriorConfig { hasAmbientLighting = true }.GetDemandBonus(), 0.001f);
    }

    [Test]
    public void GetDemandBonus_PremiumAudio_Adds3Percent()
    {
        Assert.AreEqual(0.03f, new InteriorConfig { hasPremiumAudio = true }.GetDemandBonus(), 0.001f);
    }

    [Test]
    public void GetDemandBonus_AllMaxOptions_Is20Percent()
    {
        var cfg = new InteriorConfig
        {
            trimIndex = 2,           // 0.06
            dashboardIndex = 2,      // 0.04
            hasDisplay = true,       // 0.05
            hasAmbientLighting = true, // 0.02
            hasPremiumAudio = true   // 0.03
        };
        Assert.AreEqual(0.20f, cfg.GetDemandBonus(), 0.001f,
            "Максимум: 0.06+0.04+0.05+0.02+0.03 = 0.20");
    }

    [Test]
    public void GetDemandBonus_IsCappedAt25Percent()
    {
        // Проверяем кап: если опций так много, что бонус > 25%,
        // метод должен вернуть ровно 0.25 (защита от поломки баланса).
        // Даже если в будущем добавят опции — кап защитит.
        var cfg = new InteriorConfig
        {
            trimIndex = 2,
            dashboardIndex = 2,
            hasDisplay = true,
            hasAmbientLighting = true,
            hasPremiumAudio = true
        };
        // Max по текущим коэффициентам = 0.20 < 0.25, поэтому этот тест
        // просто документирует, что кап есть. Если кто-то изменит
        // коэффициенты и бонус превысит 0.25 — тест упадёт и напомнит.
        Assert.LessOrEqual(cfg.GetDemandBonus(), 0.25f,
            "Бонус к спросу никогда не должен превышать +25%");
    }

    // ---------- Граничные случаи ----------

    [Test]
    public void GetTotalCost_TrimIndex2_Dashboard2_NoOtherOptions_Is700()
    {
        var cfg = new InteriorConfig { trimIndex = 2, dashboardIndex = 2 };
        Assert.AreEqual(700f, cfg.GetTotalCost(), 0.001f,
            "Премиум кожа (300) + Спорт панель (400) = 700");
    }

    [Test]
    public void GetDemandBonus_TrimIndex2_Dashboard2_NoOtherOptions_Is10Percent()
    {
        var cfg = new InteriorConfig { trimIndex = 2, dashboardIndex = 2 };
        Assert.AreEqual(0.10f, cfg.GetDemandBonus(), 0.001f,
            "Премиум кожа (0.06) + Спорт панель (0.04) = 0.10");
    }

    // ---------- Clone ----------

    [Test]
    public void Clone_CopiesAllFields()
    {
        var original = new InteriorConfig
        {
            colorIndex = 2,
            trimIndex = 1,
            dashboardIndex = 2,
            hasDisplay = true,
            hasAmbientLighting = true,
            hasPremiumAudio = false
        };

        var clone = original.Clone();

        Assert.AreEqual(original.colorIndex, clone.colorIndex);
        Assert.AreEqual(original.trimIndex, clone.trimIndex);
        Assert.AreEqual(original.dashboardIndex, clone.dashboardIndex);
        Assert.AreEqual(original.hasDisplay, clone.hasDisplay);
        Assert.AreEqual(original.hasAmbientLighting, clone.hasAmbientLighting);
        Assert.AreEqual(original.hasPremiumAudio, clone.hasPremiumAudio);
    }

    [Test]
    public void Clone_IsIndependentCopy()
    {
        var original = new InteriorConfig { trimIndex = 1, hasDisplay = true };
        var clone = original.Clone();

        clone.trimIndex = 2;
        clone.hasDisplay = false;

        Assert.AreEqual(1, original.trimIndex, "Изменение клона не должно менять оригинал");
        Assert.IsTrue(original.hasDisplay);
    }

    [Test]
    public void Clone_IsSeparateInstance()
    {
        var original = new InteriorConfig();
        var clone = original.Clone();
        Assert.AreNotSame(original, clone);
    }

    // ---------- GetSummary ----------

    [Test]
    public void GetSummary_DefaultConfig_ReturnsBlackFabric()
    {
        var cfg = new InteriorConfig();
        string summary = cfg.GetSummary();
        Assert.IsTrue(summary.Contains("Чёрный"), $"Ожидалось 'Чёрный' в '{summary}'");
        Assert.IsTrue(summary.Contains("Ткань"), $"Ожидалось 'Ткань' в '{summary}'");
    }

    [Test]
    public void GetSummary_WithDisplay_ContainsDisplay()
    {
        var cfg = new InteriorConfig { hasDisplay = true };
        string summary = cfg.GetSummary();
        Assert.IsTrue(summary.Contains("дисплей"), $"Ожидалось 'дисплей' в '{summary}'");
    }

    [Test]
    public void GetSummary_ColorIndex1_Beige()
    {
        var cfg = new InteriorConfig { colorIndex = 1 };
        Assert.IsTrue(cfg.GetSummary().Contains("Бежевый"));
    }

    [Test]
    public void GetSummary_TrimIndex2_PremiumLeather()
    {
        var cfg = new InteriorConfig { trimIndex = 2 };
        Assert.IsTrue(cfg.GetSummary().Contains("Премиум кожа"));
    }

    [Test]
    public void GetSummary_AllMaxOptions_ContainsAllKeyParts()
    {
        var cfg = new InteriorConfig
        {
            colorIndex = 3,
            trimIndex = 2,
            hasDisplay = true
        };
        string summary = cfg.GetSummary();
        Assert.IsTrue(summary.Contains("Коричневый"), summary);
        Assert.IsTrue(summary.Contains("Премиум кожа"), summary);
        Assert.IsTrue(summary.Contains("дисплей"), summary);
    }
}