using NUnit.Framework;
using UnityEngine;

public class EngineManagerTests
{
    private GameObject _go;
    private EngineManager _manager;
    private EngineDesign _engine;

    [SetUp]
    public void SetUp()
    {
        _go = new GameObject("EngineManagerTest");
        _manager = _go.AddComponent<EngineManager>();

        _engine = ScriptableObject.CreateInstance<EngineDesign>();
        _engine.engineName = "TestEngine";
        _engine.maxLevel = 5;
        _engine.developmentCosts = new[] { 3000, 8000, 18000, 40000, 80000 };
        _engine.powerBonus = new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.30f };
        _engine.economyBonus = new[] { 0.03f, 0.06f, 0.10f, 0.15f, 0.20f };
        _engine.reliabilityBonus = new[] { 0.02f, 0.04f, 0.06f, 0.10f, 0.15f };
        _engine.baseProductionCost = 50f;
        _manager.allEngines = new[] { _engine };
    }

    [TearDown]
    public void TearDown()
    {
        if (_engine != null) Object.DestroyImmediate(_engine);
        if (_go != null) Object.DestroyImmediate(_go);
    }

    [Test] public void GetEngineByName_Found() { Assert.AreEqual(_engine, _manager.GetEngineByName("TestEngine")); }
    [Test] public void GetEngineByName_NotFound_Null() { Assert.IsNull(_manager.GetEngineByName("NoSuchEngine")); }
    [Test] public void GetEngineByName_Null_ReturnsNull() { Assert.IsNull(_manager.GetEngineByName(null)); }

    [Test]
    public void ResetEngines_ResetsLevels()
    {
        _engine.currentLevel = 3;
        _manager.ResetEngines();
        Assert.AreEqual(0, _engine.currentLevel);
    }

    [Test]
    public void ResetEngines_NullArray_DoesNotThrow()
    {
        _manager.allEngines = null;
        Assert.DoesNotThrow(() => _manager.ResetEngines());
    }

    [Test] public void TryDevelopEngine_NullEngine_False() { Assert.IsFalse(_manager.TryDevelopEngine(null)); }

    [Test]
    public void TryDevelopEngine_MaxLevel_False()
    {
        _engine.currentLevel = 5;
        Assert.IsFalse(_manager.TryDevelopEngine(_engine));
    }

    [Test]
    public void TryDevelopEngine_NoManager_False()
    {
        // В EditMode CarCompanyManager.Instance == null → TryDevelopEngine возвращает false
        Assert.IsFalse(_manager.TryDevelopEngine(_engine));
    }

    [Test] public void GetModelsUsingEngine_Null_EmptyList() { var list = _manager.GetModelsUsingEngine(null); Assert.IsNotNull(list); Assert.AreEqual(0, list.Count); }
    [Test] public void GetModelCount_Null_Zero() { Assert.AreEqual(0, _manager.GetModelCount(null)); }
}