using NUnit.Framework;
using UnityEngine;

// ============================================================
// WAREHOUSE MANAGER — склад деталей и машин
// ============================================================
public class WarehouseManagerTests
{
    private GameObject _go;
    private WarehouseManager _wh;

    [SetUp]
    public void SetUp()
    {
        _go = new GameObject("WarehouseTest");
        _wh = _go.AddComponent<WarehouseManager>();
        _wh.warehouseLevel = 0;
        _wh.maxCapacity = 100;
        _wh.maxCarCapacity = 100;
    }

    [TearDown]
    public void TearDown()
    {
        if (_go != null) Object.DestroyImmediate(_go);
    }

    private CarBlueprint MakeCar(string name = "TestCar")
    {
        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        car.carName = name;
        car.currentLevel = 0;
        car.currentPrice = 1000;
        car.basePrice = 1000;
        // platform = null — отключает проверку совместимости
        return car;
    }

    // ========== ДЕТАЛИ: получение ==========

    [Test]
    public void GetPartCount_Empty_ReturnsZero()
    {
        Assert.AreEqual(0, _wh.GetPartCount(PartType.Engine));
        Assert.AreEqual(0, _wh.GetPartCount(PartType.Body));
        Assert.AreEqual(0, _wh.GetPartCount(PartType.Wheels));
        Assert.AreEqual(0, _wh.GetPartCount(PartType.Electronics));
        Assert.AreEqual(0, _wh.GetPartCount(PartType.Battery));
    }

    // ========== ДЕТАЛИ: добавление ==========

    [Test]
    public void AddParts_WithinCapacity_IncreasesCount()
    {
        bool result = _wh.AddParts(PartType.Engine, 5);
        Assert.IsTrue(result);
        Assert.AreEqual(5, _wh.GetPartCount(PartType.Engine));
    }

    [Test]
    public void AddParts_ExceedsCapacity_False_CountUnchanged()
    {
        _wh.maxCapacity = 10;
        bool result = _wh.AddParts(PartType.Engine, 15);
        Assert.IsFalse(result);
        Assert.AreEqual(0, _wh.GetPartCount(PartType.Engine));
    }

    [Test]
    public void AddParts_ExactlyCapacity_True()
    {
        _wh.maxCapacity = 10;
        bool result = _wh.AddParts(PartType.Engine, 10);
        Assert.IsTrue(result);
        Assert.AreEqual(10, _wh.GetPartCount(PartType.Engine));
    }

    [Test]
    public void AddParts_MultipleBatches_Stacks()
    {
        _wh.AddParts(PartType.Engine, 3);
        _wh.AddParts(PartType.Engine, 4);
        _wh.AddParts(PartType.Engine, 2);
        Assert.AreEqual(9, _wh.GetPartCount(PartType.Engine));
    }

    [Test]
    public void AddParts_SecondBatchExceeds_False_FirstUnchanged()
    {
        _wh.maxCapacity = 10;
        _wh.AddParts(PartType.Engine, 7);
        bool result = _wh.AddParts(PartType.Engine, 5);
        Assert.IsFalse(result);
        Assert.AreEqual(7, _wh.GetPartCount(PartType.Engine));
    }

    // ========== ДЕТАЛИ: удаление ==========

    [Test]
    public void RemoveParts_WithEnough_Deducts()
    {
        _wh.AddParts(PartType.Engine, 5);
        bool result = _wh.RemoveParts(PartType.Engine, 3);
        Assert.IsTrue(result);
        Assert.AreEqual(2, _wh.GetPartCount(PartType.Engine));
    }

    [Test]
    public void RemoveParts_MoreThanAvailable_False_CountUnchanged()
    {
        _wh.AddParts(PartType.Engine, 3);
        bool result = _wh.RemoveParts(PartType.Engine, 5);
        Assert.IsFalse(result);
        Assert.AreEqual(3, _wh.GetPartCount(PartType.Engine));
    }

    [Test]
    public void RemoveParts_ExactlyAvailable_DeductsToZero()
    {
        _wh.AddParts(PartType.Body, 4);
        bool result = _wh.RemoveParts(PartType.Body, 4);
        Assert.IsTrue(result);
        Assert.AreEqual(0, _wh.GetPartCount(PartType.Body));
    }

    // ========== ДЕТАЛИ: HasParts ==========

    [Test]
    public void HasParts_ExactAmount_True()
    {
        _wh.AddParts(PartType.Wheels, 4);
        Assert.IsTrue(_wh.HasParts(PartType.Wheels, 4));
    }

    [Test]
    public void HasParts_MoreThanAvailable_False()
    {
        _wh.AddParts(PartType.Wheels, 3);
        Assert.IsFalse(_wh.HasParts(PartType.Wheels, 4));
    }

    [Test]
    public void PartsTypes_AreIsolated()
    {
        _wh.AddParts(PartType.Engine, 5);
        _wh.AddParts(PartType.Body, 3);
        Assert.AreEqual(5, _wh.GetPartCount(PartType.Engine));
        Assert.AreEqual(3, _wh.GetPartCount(PartType.Body));
        Assert.AreEqual(0, _wh.GetPartCount(PartType.Wheels));
    }

    // ========== CanProduceCar ==========

    [Test]
    public void CanProduceCar_AllPartsAvailable_True()
    {
        var recipe = ScriptableObject.CreateInstance<CarRecipe>();
        recipe.engineRequired = 1;
        recipe.bodyRequired = 1;
        recipe.wheelsRequired = 4;
        recipe.electronicsRequired = 1;
        recipe.isElectric = false;

        _wh.AddParts(PartType.Engine, 1);
        _wh.AddParts(PartType.Body, 1);
        _wh.AddParts(PartType.Wheels, 4);
        _wh.AddParts(PartType.Electronics, 1);

        Assert.IsTrue(_wh.CanProduceCar(recipe));
    }

    [Test]
    public void CanProduceCar_MissingEngine_False()
    {
        var recipe = ScriptableObject.CreateInstance<CarRecipe>();
        recipe.engineRequired = 1;
        recipe.bodyRequired = 1;
        recipe.wheelsRequired = 4;
        recipe.electronicsRequired = 1;

        _wh.AddParts(PartType.Body, 1);
        _wh.AddParts(PartType.Wheels, 4);
        _wh.AddParts(PartType.Electronics, 1);

        Assert.IsFalse(_wh.CanProduceCar(recipe));
    }

    [Test]
    public void CanProduceCar_NullRecipe_False()
    {
        Assert.IsFalse(_wh.CanProduceCar(null));
    }

    [Test]
    public void CanProduceCar_ElectricWithoutBattery_False()
    {
        var recipe = ScriptableObject.CreateInstance<CarRecipe>();
        recipe.engineRequired = 0;
        recipe.bodyRequired = 1;
        recipe.wheelsRequired = 4;
        recipe.electronicsRequired = 3;
        recipe.isElectric = true;
        recipe.batteryRequired = 1;

        _wh.AddParts(PartType.Body, 1);
        _wh.AddParts(PartType.Wheels, 4);
        _wh.AddParts(PartType.Electronics, 3);
        // Battery нет

        Assert.IsFalse(_wh.CanProduceCar(recipe));
    }

    [Test]
    public void CanProduceCar_ElectricWithBattery_True()
    {
        var recipe = ScriptableObject.CreateInstance<CarRecipe>();
        recipe.engineRequired = 0;
        recipe.bodyRequired = 1;
        recipe.wheelsRequired = 4;
        recipe.electronicsRequired = 3;
        recipe.isElectric = true;
        recipe.batteryRequired = 1;

        _wh.AddParts(PartType.Body, 1);
        _wh.AddParts(PartType.Wheels, 4);
        _wh.AddParts(PartType.Electronics, 3);
        _wh.AddParts(PartType.Battery, 1);

        Assert.IsTrue(_wh.CanProduceCar(recipe));
    }

    // ========== ConsumePartsForCar ==========

    [Test]
    public void ConsumePartsForCar_AllRequired_DeductsExactly()
    {
        var recipe = ScriptableObject.CreateInstance<CarRecipe>();
        recipe.engineRequired = 1;
        recipe.bodyRequired = 1;
        recipe.wheelsRequired = 4;
        recipe.electronicsRequired = 1;

        _wh.AddParts(PartType.Engine, 2);
        _wh.AddParts(PartType.Body, 2);
        _wh.AddParts(PartType.Wheels, 8);
        _wh.AddParts(PartType.Electronics, 2);

        _wh.ConsumePartsForCar(recipe);

        Assert.AreEqual(1, _wh.GetPartCount(PartType.Engine));
        Assert.AreEqual(1, _wh.GetPartCount(PartType.Body));
        Assert.AreEqual(4, _wh.GetPartCount(PartType.Wheels));
        Assert.AreEqual(1, _wh.GetPartCount(PartType.Electronics));
    }

    [Test]
    public void ConsumePartsForCar_NoParts_DoesNothing()
    {
        var recipe = ScriptableObject.CreateInstance<CarRecipe>();
        recipe.engineRequired = 1;

        _wh.ConsumePartsForCar(recipe);
        Assert.AreEqual(0, _wh.GetPartCount(PartType.Engine));
    }

    // ========== МАШИНЫ: добавление ==========

    [Test]
    public void GetCarCount_Empty_Zero()
    {
        Assert.AreEqual(0, _wh.GetCarCount(MakeCar()));
    }

    [Test]
    public void AddCar_NewModel_IncreasesTotal()
    {
        var car = MakeCar();
        bool result = _wh.AddCar(car, "Base", "АКПП", 1);
        Assert.IsTrue(result);
        Assert.AreEqual(1, _wh.GetCarCount(car));
        Assert.AreEqual(1, _wh.GetTotalCarCount());
    }

    [Test]
    public void AddCar_SameConfig_StacksIntoOneEntry()
    {
        var car = MakeCar();
        _wh.AddCar(car, "Base", "АКПП", 2);
        _wh.AddCar(car, "Base", "АКПП", 3);
        Assert.AreEqual(5, _wh.GetCarCount(car));
        Assert.AreEqual(1, _wh.GetAllEntries().Count,
            "Партии с одинаковой конфигурацией должны складываться");
    }

    [Test]
    public void AddCar_DifferentTrim_CreatesSeparateEntry()
    {
        var car = MakeCar();
        _wh.AddCar(car, "Base", "АКПП", 2);
        _wh.AddCar(car, "Sport", "АКПП", 1);
        Assert.AreEqual(3, _wh.GetCarCount(car));
        Assert.AreEqual(2, _wh.GetAllEntries().Count,
            "Разные комплектации — разные партии");
    }

    [Test]
    public void AddCar_ExceedsCapacity_False()
    {
        _wh.maxCarCapacity = 5;
        var car = MakeCar();
        bool result = _wh.AddCar(car, "", "АКПП", 10);
        Assert.IsFalse(result);
        Assert.AreEqual(0, _wh.GetCarCount(car));
    }

    [Test]
    public void AddCar_NullCar_False()
    {
        Assert.IsFalse(_wh.AddCar(null, "", "АКПП", 1));
    }

    [Test]
    public void AddCar_ZeroCount_False()
    {
        var car = MakeCar();
        Assert.IsFalse(_wh.AddCar(car, "", "АКПП", 0));
    }

    // ========== МАШИНЫ: удаление ==========

    [Test]
    public void RemoveCar_PartialAvailable_True()
    {
        var car = MakeCar();
        _wh.AddCar(car, "", "АКПП", 5);
        bool result = _wh.RemoveCar(car, 3);
        Assert.IsTrue(result);
        Assert.AreEqual(2, _wh.GetCarCount(car));
    }

    [Test]
    public void RemoveCar_NotEnough_False_Unchanged()
    {
        var car = MakeCar();
        _wh.AddCar(car, "", "АКПП", 2);
        bool result = _wh.RemoveCar(car, 5);
        Assert.IsFalse(result);
        Assert.AreEqual(2, _wh.GetCarCount(car));
    }

    [Test]
    public void RemoveCar_ExactAmount_DeductsToZero()
    {
        var car = MakeCar();
        _wh.AddCar(car, "", "АКПП", 3);
        bool result = _wh.RemoveCar(car, 3);
        Assert.IsTrue(result);
        Assert.AreEqual(0, _wh.GetCarCount(car));
        Assert.AreEqual(0, _wh.GetTotalCarCount());
    }

    // ========== GetAllEntries ==========

    [Test]
    public void GetAllEntries_ReturnsCopy_OriginalUnchanged()
    {
        var car = MakeCar();
        _wh.AddCar(car, "", "АКПП", 1);
        var entries = _wh.GetAllEntries();
        entries.Clear();
        Assert.AreEqual(1, _wh.GetTotalCarCount(),
            "Очистка копии не должна менять склад");
    }

    [Test]
    public void GetTotalCarCount_MultipleEntries_Summed()
    {
        var car1 = MakeCar("Car1");
        var car2 = MakeCar("Car2");
        _wh.AddCar(car1, "", "АКПП", 2);
        _wh.AddCar(car2, "", "АКПП", 3);
        Assert.AreEqual(5, _wh.GetTotalCarCount());
    }
}