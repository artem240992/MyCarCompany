using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

public class InnovationDepartmentTests
{
    private GameObject _go;
    private InnovationDepartment _dept;
    private EngineDesign _engine;
    private Platform _platform;

    [SetUp]
    public void SetUp()
    {
        // EditMode-тесты идут без игровой сцены: менеджеры-синглтоны отсутствуют.
        // Ослабляем проверки, зависящие от них, — только для этого фикстуры.
        PlatformManager.StrictTechChecks = false;

        _go = new GameObject("InnovationTest");
        _dept = _go.AddComponent<InnovationDepartment>();
        _dept.maxConcurrentProjects = 3;
        _dept.requireScientists = false;

        _engine = ScriptableObject.CreateInstance<EngineDesign>();
        _engine.engineName = "TestEngine";
        _engine.maxLevel = 5;
        _engine.currentLevel = 0;
        _engine.developmentCosts = new[] { 3000, 8000, 18000, 40000, 80000 };
        _engine.monthsForLevel = new[] { 4, 6, 9, 12, 18 };
        _engine.powerBonus = new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.30f };
        _engine.economyBonus = new[] { 0.03f, 0.06f, 0.10f, 0.15f, 0.20f };
        _engine.reliabilityBonus = new[] { 0.02f, 0.04f, 0.06f, 0.10f, 0.15f };

        _platform = ScriptableObject.CreateInstance<Platform>();
        _platform.platformName = "TestPlatform";
        _platform.maxLevel = 5;
        _platform.currentLevel = 0;
        _platform.developmentCosts = new[] { 5000, 12000, 25000, 50000, 100000 };
        _platform.monthsForLevel = new[] { 6, 9, 13, 18, 24 };
        _platform.productionDiscount = new[] { 0.10f, 0.15f, 0.20f, 0.25f, 0.30f };
        _platform.tuningSpeedBonus = new[] { 0f, 0.05f, 0.10f, 0.15f, 0.20f };
        _platform.winterDemandBonus = new[] { 0f, 0.05f, 0.10f, 0.15f, 0.20f };
    }

    [TearDown]
    public void TearDown()
    {
        // Возвращаем строгий режим до уничтожения фикстуры, чтобы не протечь в другие тесты
        PlatformManager.StrictTechChecks = true;

        if (_engine != null) Object.DestroyImmediate(_engine);
        if (_platform != null) Object.DestroyImmediate(_platform);
        if (_go != null) Object.DestroyImmediate(_go);
    }

    // ===== Start =====

    [Test]
    public void StartEngineProject_Success()
    {
        Assert.IsTrue(_dept.TryStartEngineProject(_engine));
        Assert.IsTrue(_dept.IsInDevelopment(_engine));
        Assert.AreEqual(1, _dept.GetSlotsUsed());
    }

    [Test]
    public void StartPlatformProject_Success()
    {
        Assert.IsTrue(_dept.TryStartPlatformProject(_platform));
        Assert.IsTrue(_dept.IsInDevelopment(_platform));
    }

    [Test]
    public void StartProject_Null_False()
    {
        Assert.IsFalse(_dept.TryStartEngineProject(null));
        Assert.IsFalse(_dept.TryStartPlatformProject(null));
    }

    [Test]
    public void StartProject_AlreadyInDevelopment_False()
    {
        _dept.TryStartEngineProject(_engine);
        Assert.IsFalse(_dept.TryStartEngineProject(_engine));
    }

    [Test]
    public void StartProject_MaxSlots_False()
    {
        _dept.maxConcurrentProjects = 1;
        Assert.IsTrue(_dept.TryStartEngineProject(_engine));

        var engine2 = ScriptableObject.CreateInstance<EngineDesign>();
        engine2.engineName = "SecondEngine";
        engine2.maxLevel = 5;
        engine2.monthsForLevel = new[] { 4 };
        Assert.IsFalse(_dept.TryStartEngineProject(engine2));
        Object.DestroyImmediate(engine2);
    }

    // ===== Cancel =====

    [Test]
    public void CancelProject_RemovesFromList()
    {
        _dept.TryStartEngineProject(_engine);
        var proj = _dept.GetProjectForEngine(_engine);
        Assert.IsTrue(_dept.CancelProject(proj));
        Assert.IsFalse(_dept.IsInDevelopment(_engine));
        Assert.AreEqual(0, _dept.GetSlotsUsed());
    }

    [Test]
    public void CancelProject_Null_False()
    {
        Assert.IsFalse(_dept.CancelProject(null));
    }

    // ===== Progress =====

    [Test]
    public void Progress_InitiallyZero()
    {
        _dept.TryStartEngineProject(_engine);
        var proj = _dept.GetProjectForEngine(_engine);
        Assert.AreEqual(0f, proj.Progress, 0.001f);
    }

    [Test]
    public void Progress_AfterMonthIncreases()
    {
        _dept.TryStartEngineProject(_engine);
        var proj = _dept.GetProjectForEngine(_engine);
        int total = proj.totalMonths;

        // Симулируем: прошёл 1 месяц
        typeof(InnovationDepartment)
            .GetMethod("OnMonthChanged", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            .Invoke(_dept, null);

        Assert.AreEqual(1f / total, proj.Progress, 0.01f);
    }

    // ===== Reset =====

    [Test]
    public void ResetDepartment_ClearsAll()
    {
        _dept.TryStartEngineProject(_engine);
        _dept.TryStartPlatformProject(_platform);
        Assert.AreEqual(2, _dept.GetSlotsUsed());

        _dept.ResetDepartment();

        Assert.AreEqual(0, _dept.GetSlotsUsed());
        Assert.IsFalse(_dept.IsInDevelopment(_engine));
        Assert.IsFalse(_dept.IsInDevelopment(_platform));
    }

    // ===== Save/Load =====

    [Test]
    public void SaveLoad_RoundTrip()
    {
        _dept.TryStartEngineProject(_engine);
        _dept.TryStartPlatformProject(_platform);

        var data = new SaveData();
        _dept.FillSaveData(data);

        Assert.IsNotNull(data.innovationProjects);
        Assert.AreEqual(2, data.innovationProjects.Count);

        _dept.ResetDepartment();
        Assert.AreEqual(0, _dept.GetSlotsUsed());

        _dept.LoadFromSave(data);
        Assert.AreEqual(2, _dept.GetSlotsUsed());
        Assert.IsTrue(_dept.IsInDevelopment(_engine));
        Assert.IsTrue(_dept.IsInDevelopment(_platform));
    }

    [Test]
    public void LoadFromSave_NullData_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => _dept.LoadFromSave(null));
    }

    [Test]
    public void LoadFromSave_NullProjects_DoesNotThrow()
    {
        var data = new SaveData();
        data.innovationProjects = null;
        Assert.DoesNotThrow(() => _dept.LoadFromSave(data));
    }

    // ===== GetMonthsForNextLevel =====

    [Test]
    public void Engine_MonthsForNextLevel_LevelZero_Returns4()
    {
        Assert.AreEqual(4, _engine.GetMonthsForNextLevel());
    }

    [Test]
    public void Engine_MonthsForNextLevel_LevelFive_Returns0()
    {
        _engine.currentLevel = 5;
        Assert.AreEqual(0, _engine.GetMonthsForNextLevel());
    }

    [Test]
    public void Platform_MonthsForNextLevel_LevelZero_Returns6()
    {
        Assert.AreEqual(6, _platform.GetMonthsForNextLevel());
    }

    [Test]
    public void Platform_MonthsForNextLevel_LevelFive_Returns0()
    {
        _platform.currentLevel = 5;
        Assert.AreEqual(0, _platform.GetMonthsForNextLevel());
    }

    // ===== Slots =====

    [Test]
    public void Slots_Free_DecreasesWhenProjectStarts()
    {
        Assert.AreEqual(3, _dept.GetSlotsFree());
        _dept.TryStartEngineProject(_engine);
        Assert.AreEqual(2, _dept.GetSlotsFree());
    }
}
