using NUnit.Framework;
using UnityEngine;

// ============================================================
// CAR STOCK ENTRY — группировка партий на складе
// ============================================================
public class CarStockEntryTests
{
    private CarBlueprint MakeCar(string name = "TestCar", int level = 0)
    {
        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        car.carName = name;
        car.currentLevel = level;
        return car;
    }

    [Test]
    public void GetGroupKey_NullBlueprint_EmptyString()
    {
        var entry = new CarStockEntry { blueprint = null };
        Assert.AreEqual("", entry.GetGroupKey());
    }

    [Test]
    public void GetGroupKey_SameConfig_IdenticalKeys()
    {
        var car = MakeCar("Sedan", 1);
        var e1 = new CarStockEntry { blueprint = car, trimName = "Base", transmissionType = "АКПП", count = 3 };
        var e2 = new CarStockEntry { blueprint = car, trimName = "Base", transmissionType = "АКПП", count = 5 };

        Assert.AreEqual(e1.GetGroupKey(), e2.GetGroupKey());
    }

    [Test]
    public void GetGroupKey_DifferentTrim_DifferentKeys()
    {
        var car = MakeCar("Sedan");
        var e1 = new CarStockEntry { blueprint = car, trimName = "Base", transmissionType = "АКПП" };
        var e2 = new CarStockEntry { blueprint = car, trimName = "Sport", transmissionType = "АКПП" };

        Assert.AreNotEqual(e1.GetGroupKey(), e2.GetGroupKey());
    }

    [Test]
    public void GetGroupKey_DifferentTransmission_DifferentKeys()
    {
        var car = MakeCar("Sedan");
        var e1 = new CarStockEntry { blueprint = car, trimName = "Base", transmissionType = "АКПП" };
        var e2 = new CarStockEntry { blueprint = car, trimName = "Base", transmissionType = "МКПП" };

        Assert.AreNotEqual(e1.GetGroupKey(), e2.GetGroupKey());
    }

    [Test]
    public void GetGroupKey_DifferentLevel_DifferentKeys()
    {
        var carL0 = MakeCar("Sedan", 0);
        var carL1 = MakeCar("Sedan", 1);
        var e1 = new CarStockEntry { blueprint = carL0, trimName = "Base", transmissionType = "АКПП" };
        var e2 = new CarStockEntry { blueprint = carL1, trimName = "Base", transmissionType = "АКПП" };

        Assert.AreNotEqual(e1.GetGroupKey(), e2.GetGroupKey(),
            "Машины разных уровней — разные партии");
    }

    [Test]
    public void GetGroupKey_Format_ContainsAllParts()
    {
        var car = MakeCar("Sedan", 2);
        var entry = new CarStockEntry
        {
            blueprint = car,
            trimName = "Luxury",
            transmissionType = "АКПП"
        };

        string key = entry.GetGroupKey();
        Assert.IsTrue(key.Contains("Sedan"), $"Ожидалось 'Sedan' в '{key}'");
        Assert.IsTrue(key.Contains("2"), $"Ожидалось '2' в '{key}'");
        Assert.IsTrue(key.Contains("Luxury"), $"Ожидалось 'Luxury' в '{key}'");
        Assert.IsTrue(key.Contains("АКПП"), $"Ожидалось 'АКПП' в '{key}'");
    }
}