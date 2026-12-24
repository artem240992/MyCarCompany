using UnityEngine;
using System.Collections;
using System.Linq;

public class ProductionManager : MonoBehaviour
{
    private GameObject carDisplay;
    private Transform startPoint;
    private Transform endPoint;
    private int productionCount = 1;
    private bool isProductionInProgress = false;
    private GameObject currentCarInstance;

    private EconomyManager economy => CarCompanyManager.Instance.EconomyManager;
    private UIManager ui => CarCompanyManager.Instance.UIManager;
    private TechManager tech => CarCompanyManager.Instance.TechManager;

    public void Initialize(GameObject carDisplayPrefab, Transform start, Transform end)
    {
        if (carDisplayPrefab == null)
        {
            GameObject container = new GameObject("CarDisplay");
            container.transform.parent = CarCompanyManager.Instance.transform;
            carDisplay = container;
        }
        else
        {
            carDisplay = Instantiate(carDisplayPrefab, CarCompanyManager.Instance.transform);
        }

        if (start == null)
        {
            GameObject s = new GameObject("StartPoint");
            s.transform.parent = carDisplay.transform;
            s.transform.localPosition = new Vector3(-3, 0, 0);
            startPoint = s.transform;
        }
        else
        {
            startPoint = start;
        }

        if (end == null)
        {
            GameObject e = new GameObject("EndPoint");
            e.transform.parent = carDisplay.transform;
            e.transform.localPosition = new Vector3(3, 0, 0);
            endPoint = e.transform;
        }
        else
        {
            endPoint = end;
        }

        productionCount = 1;
        ui.UpdateCountLabel(productionCount);
        UpdateButtons();
        
    }

    public void DecreaseCount()
    {
        if (productionCount > 1) productionCount--;
        ui.UpdateCountLabel(productionCount);
        UpdateButtons();
    }

    public void IncreaseCount()
    {
        int max = tech.IsBulkProductionUnlocked() ? 10 : 1;
        if (productionCount >= max)
        {
            if (max == 1)
                ui.ShowNotification($"Для производства более 1 машины за раз изучите технологию '{CarCompanyManager.Instance.BulkProductionTechName}'");
            else
                ui.ShowNotification("Достигнут максимум (10)");
            return;
        }
        productionCount++;
        ui.UpdateCountLabel(productionCount);
        UpdateButtons();
    }

    public void UpdateButtons()
    {
        int max = tech.IsBulkProductionUnlocked() ? 10 : 1;
        ui.UpdateProductionButtons(productionCount < max);
    }

    public void ClampProductionCount()
    {
        int max = tech.IsBulkProductionUnlocked() ? 10 : 1;
        if (productionCount > max) productionCount = max;
        ui.UpdateCountLabel(productionCount);
        UpdateButtons();
    }

    // ---- Единственный метод для производства базовой машины (возвращает bool) ----
    public bool ProduceBasicCar()
    {
        var availableCars = CarCompanyManager.Instance.TechManager.AvailableCars;
        if (availableCars == null || availableCars.Length == 0)
            return false;
        return ProduceSpecificCar(availableCars[0]);
    }

        // ---- Производство конкретной машины: берёт выбранную комплектацию и коробку из car ----
    public bool ProduceSpecificCar(CarBlueprint car)
        => ProduceSpecificCar(car, car.selectedTrimName ?? "", ConvertTransmissionToTech(car.selectedTransmission));

    // Конвертация имени коробки из UI ("МКПП") в техническое ("MKPP")
    private string ConvertTransmissionToTech(string uiName)
    {
        if (string.IsNullOrEmpty(uiName)) return "MKPP";
        switch (uiName)
        {
            case "АКПП": return "AKPP";
            case "МКПП": return "MKPP";
            case "Робот": return "ROBOT";
            case "Вариатор": return "VARIATOR";
            default: return "MKPP";
        }
    }

        // ---- Основная логика: с комплектацией, коробкой и учётом количества ----
    public bool ProduceSpecificCar(CarBlueprint car, string trimName, string transmissionType)
    {
        if (car == null) return false;

        var recipe = car.GetCurrentRecipe();
        if (recipe == null) return false;

        int count = Mathf.Max(1, productionCount);

        // ---- РАСЧЁТ СТОИМОСТИ ЗА ОДНУ МАШИНУ С УЧЁТОМ ПЛАТФОРМЫ ----
        int baseCost = car.GetModifiedAssemblyCost();
        float discount = 0f;
        if (car.platform != null && car.platform.isDeveloped)
        {
            discount = PlatformManager.Instance.GetPlatformDiscount(car);
        }
        int unitCost = Mathf.RoundToInt(baseCost * (1f - discount));
        int totalCost = unitCost * count;

        if (!CarCompanyManager.Instance.EconomyManager.SpendMoney(totalCost))
        {
            UIManager.Instance?.ShowNotification($"Не хватает денег для производства! Нужно ${totalCost}");
            return false;
        }

        if (car.platform != null && car.platform.isDeveloped)
            PlatformManager.Instance.RegisterModelOnPlatform(car);

        if (trimName == null) trimName = "";
        if (string.IsNullOrEmpty(transmissionType)) transmissionType = "MKPP";

        // ---- Производим count машин, с проверкой деталей перед каждой ----
        int produced = 0;
        for (int i = 0; i < count; i++)
        {
            if (!WarehouseManager.Instance.CanProduceCar(recipe))
            {
                // Детали кончились посреди партии: откатываем деньги за непроизведённое
                int refund = unitCost * (count - i);
                CarCompanyManager.Instance.EconomyManager.AddMoney(refund);
                if (produced == 0)
                {
                    UIManager.Instance?.ShowNotification("Не хватает деталей для производства!");
                    return false;
                }
                UIManager.Instance?.ShowNotification($"Детали закончились: произведено {produced} из {count}, деньги за остаток возвращены");
                break;
            }

            WarehouseManager.Instance.ConsumePartsForCar(recipe);

            if (!WarehouseManager.Instance.AddCar(car, trimName, transmissionType, 1))
            {
                // Откат: деньги за эту единицу
                CarCompanyManager.Instance.EconomyManager.AddMoney(unitCost);
                UIManager.Instance?.ShowNotification("Не удалось добавить машину на склад!");
                break;
            }

            produced++;
            if (ContractManager.Instance != null)
                ContractManager.Instance.RegisterDeliveredCar(car);
        }

        if (produced > 0)
            SpawnCar(car);

        return produced > 0;
    }


    private void SpawnCar(CarBlueprint car)
    {
        if (car == null || car.carPrefab == null)
        {
            ui.ShowNotification("Ошибка: нет префаба для отображения!");
            return;
        }

        if (isProductionInProgress)
        {
            ui.ShowNotification("Производство занято!");
            return;
        }

        if (currentCarInstance != null)
            Destroy(currentCarInstance);

        isProductionInProgress = true;

        GameObject prefabToSpawn = car.carPrefab;
        currentCarInstance = Instantiate(prefabToSpawn, carDisplay.transform);
        currentCarInstance.transform.localPosition = Vector3.zero;
        currentCarInstance.transform.localRotation = Quaternion.identity;
        currentCarInstance.transform.localScale = Vector3.one;

        ApplyCarColor(currentCarInstance, car);

        CarAnimation anim = currentCarInstance.GetComponent<CarAnimation>();
        if (anim == null)
            anim = currentCarInstance.AddComponent<CarAnimation>();
        anim.startPoint = startPoint;
        anim.endPoint = endPoint;
        anim.duration = 2f;
        anim.OnProductionComplete += () => { isProductionInProgress = false; };
        anim.PlayProduction();
    }

    private void ApplyCarColor(GameObject carObject, CarBlueprint car)
    {
        if (carObject == null || car == null) return;

        var renderers = carObject.GetComponentsInChildren<Renderer>();
        foreach (var renderer in renderers)
        {
            if (renderer.material == null) continue;
            Material mat = renderer.material;
            mat.color = car.bodyColor;
            if (car.hasTint && mat.shader.name.Contains("Standard"))
            {
                Color tintColor = new Color(0.1f, 0.1f, 0.1f, 0.7f);
                mat.color = Color.Lerp(mat.color, tintColor, 0.5f);
            }
        }
    }

    public int ProductionCount => productionCount;

    public void SetProductionCount(int count)
    {
        productionCount = count;
        ClampProductionCount();
    }
}