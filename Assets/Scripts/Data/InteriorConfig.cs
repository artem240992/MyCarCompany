using UnityEngine;

/// <summary>
/// Конфигурация интерьера автомобиля.
/// Хранится в CarBlueprint, влияет на цену, себестоимость и спрос.
/// </summary>
[System.Serializable]
public class InteriorConfig
{
    public int colorIndex = 0;       // 0=Чёрный, 1=Бежевый, 2=Серый, 3=Коричневый
    public int trimIndex = 0;        // 0=Ткань, 1=Кожа, 2=Премиум кожа
    public int dashboardIndex = 0;   // 0=Базовая, 1=Комфорт, 2=Спорт

    public bool hasDisplay = false;
    public bool hasAmbientLighting = false;
    public bool hasPremiumAudio = false;

    public static readonly string[] ColorNames = { "Чёрный", "Бежевый", "Серый", "Коричневый" };
    public static readonly string[] TrimNames = { "Ткань", "Кожа", "Премиум кожа" };
    public static readonly string[] DashboardNames = { "Базовая", "Комфорт", "Спорт" };

    /// <summary>Стоимость опций интерьера (прибавляется к себестоимости).</summary>
    public float GetTotalCost()
    {
        float cost = 0f;
        cost += trimIndex * 150f;
        cost += dashboardIndex * 200f;
        if (hasDisplay) cost += 300f;
        if (hasAmbientLighting) cost += 200f;
        if (hasPremiumAudio) cost += 400f;
        return cost;
    }

    /// <summary>Бонус к спросу от интерьера (0..0.25).</summary>
    public float GetDemandBonus()
    {
        float bonus = 0f;
        bonus += trimIndex * 0.03f;
        bonus += dashboardIndex * 0.02f;
        if (hasDisplay) bonus += 0.05f;
        if (hasAmbientLighting) bonus += 0.02f;
        if (hasPremiumAudio) bonus += 0.03f;
        return Mathf.Min(bonus, 0.25f);
    }

    public InteriorConfig Clone() => new InteriorConfig
    {
        colorIndex = this.colorIndex,
        trimIndex = this.trimIndex,
        dashboardIndex = this.dashboardIndex,
        hasDisplay = this.hasDisplay,
        hasAmbientLighting = this.hasAmbientLighting,
        hasPremiumAudio = this.hasPremiumAudio
    };

    /// <summary>Краткая строка для UI (например, в карточке авто).</summary>
    public string GetSummary()
    {
        string c = colorIndex >= 0 && colorIndex < ColorNames.Length ? ColorNames[colorIndex] : "?";
        string t = trimIndex >= 0 && trimIndex < TrimNames.Length ? TrimNames[trimIndex] : "?";
        string d = hasDisplay ? ", дисплей" : "";
        return $"{c}, {t}{d}";
    }
}