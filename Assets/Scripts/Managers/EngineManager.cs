using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Менеджер разработки и улучшения собственных двигателей.
/// Аналог PlatformManager, но для двигателей.
/// </summary>
public class EngineManager : MonoBehaviour
{
    public static EngineManager Instance { get; private set; }

    [Header("Все двигатели (заполнить в инспекторе)")]
    public EngineDesign[] allEngines;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    /// <summary>Двигатели, доступные для установки в машину: только разработанные (уровень ≥ 1).</summary>
    public List<EngineDesign> GetDevelopedEngines()
    {
        return GetAllEngines().Where(e => e != null && e.isDeveloped).ToList();
    }


    // ========== ПОИСК ==========
    public EngineDesign GetEngineByName(string engineName)
    {
        if (string.IsNullOrEmpty(engineName)) return null;
        var all = GetAllEngines();
        return all.FirstOrDefault(e => e != null && e.engineName == engineName);
    }

    // ========== РАЗРАБОТКА / УЛУЧШЕНИЕ ==========
    /// <summary>
    /// Улучшает двигатель на следующий уровень (уровень 0→1 = «разработка», 1→2+ = «улучшение»).
    /// Списывает деньги через EconomyManager. Безопасен в EditMode (нет менеджера → false).
    /// </summary>
    public bool TryDevelopEngine(EngineDesign engine)
    {
        if (engine == null || engine.currentLevel >= engine.maxLevel) return false;

        // 🆕 Нельзя разработать, если уже идёт медленная разработка
        if (InnovationDepartment.Instance?.IsInDevelopment(engine) == true)
        {
            CarCompanyManager.Instance?.UIManager?.ShowNotification(
                $"Двигатель «{engine.engineName}» уже в разработке — используйте «Ускорить»");
            return false;
        }

        int cost = engine.NextLevelCost;
        if (cost < 0) return false;

        var economy = CarCompanyManager.Instance?.EconomyManager;
        if (economy == null) return false;
        if (!economy.SpendMoney(cost)) return false;

        bool wasNotDeveloped = engine.currentLevel == 0;
        engine.currentLevel++;
        // Апгрейд реально произошёл: жалобы снимаем у всех машин с этим двигателем
        foreach (var c in GetModelsUsingEngine(engine))
            CarReviewManager.Instance?.ClearReliabilityComplaints(c.carName);


        if (wasNotDeveloped)
            CarCompanyManager.Instance?.UIManager?.ShowNotification(
                $"Двигатель «{engine.engineName}» разработан!");
        else
            CarCompanyManager.Instance?.UIManager?.ShowNotification(
                $"Двигатель «{engine.engineName}» улучшен до уровня {engine.currentLevel}!");

        CarCompanyManager.Instance?.DemandManager?.UpdateDemand();
        return true;
    }

    // ========== СБРОС ==========
    public void ResetEngines()
    {
        if (allEngines != null)
            foreach (var e in allEngines) if (e != null) e.currentLevel = 0;
        createdEngines?.Clear();
    }

    // ========== МОДЕЛЬНЫЙ РЯД (какие машины используют этот двигатель) ==========
    public List<CarBlueprint> GetModelsUsingEngine(EngineDesign engine)
    {
        if (engine == null) return new List<CarBlueprint>();

        var tech = CarCompanyManager.Instance?.TechManager;
        if (tech == null || tech.AvailableCars == null) return new List<CarBlueprint>();

        return tech.AvailableCars
            .Where(c => c != null && c.engineDesign == engine)
            .ToList();
    }

    public int GetModelCount(EngineDesign engine) => GetModelsUsingEngine(engine).Count;


    [Header("Созданные игроком двигатели (runtime)")]
public List<EngineDesign> createdEngines = new List<EngineDesign>();

public event System.Action<EngineDesign> OnEngineCreated;

/// <summary>Все двигатели: ассеты + созданные игроком.</summary>
public List<EngineDesign> GetAllEngines()
{
    var all = new List<EngineDesign>();
    if (allEngines != null) all.AddRange(allEngines);
    if (createdEngines != null) all.AddRange(createdEngines);
    return all;
}

public void RegisterCreatedEngine(EngineDesign engine)
{
    if (engine == null) return;
    if (createdEngines == null) createdEngines = new List<EngineDesign>();
    if (!createdEngines.Contains(engine)) createdEngines.Add(engine);
    OnEngineCreated?.Invoke(engine);
}

public List<EngineDesignSaveData> GetCreatedEnginesData()
{
    var list = new List<EngineDesignSaveData>();
    if (createdEngines == null) return list;
    foreach (var e in createdEngines)
    {
        if (e == null) continue;
        list.Add(new EngineDesignSaveData
        {
            engineName = e.engineName,
            description = e.description,
            engineType = (int)e.type,
            currentLevel = e.currentLevel,
            maxLevel = e.maxLevel,
            developmentCosts = (int[])e.developmentCosts.Clone(),
            powerBonus = (float[])e.powerBonus.Clone(),
            economyBonus = (float[])e.economyBonus.Clone(),
            reliabilityBonus = (float[])e.reliabilityBonus.Clone(),
            baseProductionCost = e.baseProductionCost,
            monthsForLevel = (int[])e.monthsForLevel.Clone()
        });
    }
    return list;
}

public void LoadCreatedEngines(List<EngineDesignSaveData> dataList)
{
    createdEngines = new List<EngineDesign>();
    if (dataList == null) return;

    foreach (var d in dataList)
    {
        if (d == null) continue;
        var e = ScriptableObject.CreateInstance<EngineDesign>();
        e.engineName = d.engineName;
        e.description = d.description;
        e.type = (EngineDesign.EngineType)d.engineType;
        e.currentLevel = d.currentLevel;
        e.maxLevel = d.maxLevel;
        e.developmentCosts = d.developmentCosts ?? new[] { 3000, 8000, 18000, 40000, 80000 };
        e.powerBonus = d.powerBonus ?? new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.30f };
        e.economyBonus = d.economyBonus ?? new[] { 0.03f, 0.06f, 0.10f, 0.15f, 0.20f };
        e.reliabilityBonus = d.reliabilityBonus ?? new[] { 0.02f, 0.04f, 0.06f, 0.10f, 0.15f };
        e.baseProductionCost = d.baseProductionCost;
        e.monthsForLevel = d.monthsForLevel ?? new[] { 4, 6, 9, 12, 18 };
        createdEngines.Add(e);
    }
}

public void FillSaveData(SaveData data)
{
    if (data == null) return;
    data.createdEnginesData = GetCreatedEnginesData();
}

public void LoadFromSave(SaveData data)
{
    if (data == null) return;
    LoadCreatedEngines(data.createdEnginesData);
}
}