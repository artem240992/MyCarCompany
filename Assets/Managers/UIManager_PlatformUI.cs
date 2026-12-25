using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System.Linq;

// Частичное дополнение UIManager: панель "Производственная линия".
public partial class UIManager : MonoBehaviour
{
    private VisualElement prodLineOverlay;
    private ScrollView prodLineContent;
    private DropdownField prodPlatformDropdown;
    private bool prodLineRefreshing;

    public void ShowProductionLine()
    {
        if (prodLineOverlay == null)
        {
            prodLineOverlay = BuildOverlayBase("Производственная линия", out prodLineContent);
            if (prodLineOverlay == null) return;

            prodPlatformDropdown = new DropdownField("Платформа") { index = 0 };
            prodPlatformDropdown.RegisterValueChangedCallback(_ =>
            {
                if (prodLineOverlay != null && prodLineOverlay.style.display == DisplayStyle.Flex)
                    RefreshProductionLine();
            });
            prodLineContent.Add(prodPlatformDropdown);
        }
        RefreshProductionLine();
        prodLineOverlay.style.display = DisplayStyle.Flex;
    }

    private void RefreshProductionLine()
    {
        if (prodLineContent == null || prodPlatformDropdown == null) return;
        if (prodLineRefreshing) return;
        prodLineRefreshing = true;
        try
        {
            prodLineContent.Clear();
            prodLineContent.Add(prodPlatformDropdown);

            var platforms = GetDevelopedPlatformsSafe();
            if (platforms.Count == 0)
            {
                prodLineContent.Add(new Label("Нет разработанных платформ. Сначала разработайте платформу."));
                return;
            }

            prodPlatformDropdown.choices = platforms.Select(p => p.platformName).ToList();
            if (prodPlatformDropdown.index < 0 || prodPlatformDropdown.index >= platforms.Count)
                prodPlatformDropdown.index = 0;
            Platform platform = platforms[Mathf.Clamp(prodPlatformDropdown.index, 0, platforms.Count - 1)];

            var cars = CarCompanyManager.Instance != null ? CarCompanyManager.Instance.TechManager : null;
            var lineup = cars != null && cars.AvailableCars != null
                ? cars.AvailableCars.Where(c => c != null && c.platform == platform).ToList()
                : new List<CarBlueprint>();

            // Список моделей — единственный источник правды: синхронизируем счётчик.
            // Это чинит расхождение после снятия моделей и «прилипшие» значения ассета.
            platform.usedModelsCount = lineup.Count;

            prodLineContent.Add(new Label(
                $"{platform.platformName} — уровень {platform.currentLevel}/{platform.maxLevel}\n" +
                $"Скидка уровня: {platform.CurrentDiscount:P0} · Скидка масштаба: {GetScaleDiscount(lineup.Count):P0}\n" +
                $"Зимний бонус спроса: +{platform.CurrentWinterBonus:P0} · Бонус скорости тюнинга: +{platform.CurrentTuningBonus:P0}"));

            if (lineup.Count == 0)
                prodLineContent.Add(new Label("На этой платформе пока нет моделей."));

            double totalSaving = 0;
            foreach (var car in lineup)
            {
                float scale = GetScaleDiscount(lineup.Count);
                float discount = Mathf.Min(platform.CurrentDiscount + scale, MbMaxCombinedDiscount);
                int finalCost = Mathf.RoundToInt(car.productionCost * (1f - discount));
                int saving = car.productionCost - finalCost;
                totalSaving += saving;

                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                row.style.justifyContent = Justify.SpaceBetween;
                row.Add(new Label($"{car.GetDisplayName()} · {car.carType}"));
                row.Add(new Label($"цена ${car.currentPrice:N0} · себестоимость ${finalCost:N0} · экономия ${saving:N0}"));
                prodLineContent.Add(row);

                var unregisterBtn = new Button(() => UnregisterModelFromPlatform(car))
                { text = $"Снять «{car.carName}» с платформы" };
                prodLineContent.Add(unregisterBtn);
            }

            prodLineContent.Add(new Label(
                $"Моделей: {lineup.Count} · Экономия при выпуске по 1 шт. каждой модели: ${totalSaving:N0}"));

            int cost = platform.NextLevelCost;
            var upgradeBtn = new Button(UpgradeSelectedProdLinePlatform)
            { text = cost < 0 ? "Максимальный уровень" : $"Улучшить платформу — ${cost:N0}" };
            upgradeBtn.SetEnabled(cost >= 0);
            prodLineContent.Add(upgradeBtn);
        }
        finally
        {
            prodLineRefreshing = false;
        }
    }

    private void UpgradeSelectedProdLinePlatform()
    {
        var platforms = GetDevelopedPlatformsSafe();
        if (platforms.Count == 0 || prodPlatformDropdown == null) return;
        Platform platform = platforms[Mathf.Clamp(prodPlatformDropdown.index, 0, platforms.Count - 1)];

        int cost = platform.NextLevelCost;
        if (cost < 0)
        {
            ShowNotification("Платформа уже на максимальном уровне");
            return;
        }

        if (!PlatformManager.Instance.IsPlatformTechUnlocked(platform))
        {
            ShowNotification($"Технология платформы «{platform.platformName}» не изучена");
            return;
        }

        var economy = CarCompanyManager.Instance.EconomyManager;
        if (!economy.SpendMoney(cost))
        {
            ShowNotification("Недостаточно средств!");
            return;
        }

        platform.currentLevel++;
        // Апгрейд реально произошёл: жалобы снимаем у всех машин платформы
        foreach (var c in PlatformManager.Instance.GetModelsOnPlatform(platform))
            CarReviewManager.Instance?.ClearReliabilityComplaints(c.carName);
        ShowNotification($"«{platform.platformName}» улучшена до уровня {platform.currentLevel}");
        RefreshProductionLine();
    }

    private void UnregisterModelFromPlatform(CarBlueprint car)
    {
        if (car == null || car.platform == null) return;

        var tech = CarCompanyManager.Instance != null ? CarCompanyManager.Instance.TechManager : null;
        if (tech == null)
        {
            ShowNotification("TechManager недоступен — снятие невозможно");
            return;
        }

        // ЗАПОМИНАЕМ платформу ДО удаления: UnregisterCustomCar сбрасывает
        // car.platform = null, и обращение car.platform после этого упало бы с NRE.
        Platform platform = car.platform;
        string carName = car.carName;

        // Полное удаление: из createdCars, со сбросом привязки и пересборкой списка
        tech.UnregisterCustomCar(car);

        // Счётчик подстраховочно уменьшаем; при RefreshProductionLine он
        // всё равно синхронизируется с реальным списком моделей
        if (platform.usedModelsCount > 0) platform.usedModelsCount--;

        ShowNotification($"Модель «{carName}» снята с платформы «{platform.platformName}»");

        // Обновляем все окна, где модель могла отображаться
        RefreshProductionLine();
        CreateCarCards(tech.AvailableCars);
        RefreshCarList();
        UpdateCarCards();

        // Спрос пересчитываем: снятая модель больше не должна влиять на рынок
        if (CarCompanyManager.Instance.DemandManager != null)
            CarCompanyManager.Instance.DemandManager.UpdateDemand();
    }
}
