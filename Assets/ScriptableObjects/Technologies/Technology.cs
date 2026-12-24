using UnityEngine;

[System.Serializable]
public class Technology
{
    public string techName;
    public string description;
    public int researchCost;
    public bool isResearched;
    public string[] requiredTechNames;
    public CarBlueprint unlockedCar;

    public int availableYear = 2025;
    public int availableMonth = 1;

    public bool IsAvailable(int currentYear, int currentMonth)
    {
        return currentYear > availableYear || (currentYear == availableYear && currentMonth >= availableMonth);
    }

    [Tooltip("Открывать ли машину при изучении технологии. По умолчанию — нет; включается явно для технологий-«открывашек».")]
    public bool unlockCarOnResearch = false;

    // ---- НОВЫЕ ПОЛЯ ДЛЯ ВЛИЯНИЯ НА ЦЕНУ И СПРОС ----
    [Tooltip("Множитель цены (например, 1.1 = +10%)")]
    public float priceModifier = 1f;

    [Tooltip("Множитель спроса (например, 1.05 = +5%)")]
    public float demandModifier = 1f;

    [Header("Платформа (если технология открывает платформу)")]
    public Platform unlockedPlatform;

    [Header("Двигатель (если технология открывает двигатель)")]
    public EngineDesign unlockedEngine;
}