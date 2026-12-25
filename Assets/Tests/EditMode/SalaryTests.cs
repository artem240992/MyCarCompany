using NUnit.Framework;
using UnityEngine;

public class SalaryTests
{
    private GameObject _go;
    private EconomyManager _eco;

    [SetUp]
    public void SetUp()
    {
        ServiceRegistry.Clear();
        _go = new GameObject("SalaryTest");
        _eco = _go.AddComponent<EconomyManager>();
        _eco.Money = 10000;
        _eco.CostMultiplier = 1f;
        _eco.basePriceMultiplier = 1f;
    }

    [TearDown]
    public void TearDown()
    {
        if (_go != null) Object.DestroyImmediate(_go);
        ServiceRegistry.Clear();
    }

    // ===== Базовые зарплаты =====

    [Test] public void TotalSalary_NoStaff_Zero()
    {
        Assert.AreEqual(0, _eco.GetTotalMonthlySalary());
    }

    [Test] public void TotalSalary_OneDesigner_Correct()
    {
        _eco.Money = 10000;
        _eco.HireDesigner();
        Assert.AreEqual(_eco.baseDesignerSalary, _eco.GetTotalMonthlySalary());
    }

    [Test] public void TotalSalary_OneEngineer_Correct()
    {
        _eco.Money = 10000;
        _eco.HireEngineer();
        Assert.AreEqual(_eco.baseEngineerSalary, _eco.GetTotalMonthlySalary());
    }

    [Test] public void TotalSalary_MultipleStaff_SumsCorrectly()
    {
        _eco.Money = 100000;
        _eco.HireDesigner();
        _eco.HireDesigner();
        _eco.HireMarketer();
        _eco.HireEngineer();
        _eco.HireEngineer();
        _eco.HireEngineer();
        _eco.HireScientist();
        _eco.HireManager();

        int expected = 2 * _eco.baseDesignerSalary
                     + 1 * _eco.baseMarketerSalary
                     + 3 * _eco.baseEngineerSalary
                     + 1 * _eco.baseScientistSalary
                     + 1 * _eco.baseManagerSalary;

        Assert.AreEqual(expected, _eco.GetTotalMonthlySalary());
    }

    // ===== Множитель сложности =====

    [Test] public void SalaryPerType_UsesDifficultyMultiplier_Easy()
    {
        // В EditMode DifficultyManager == null → множитель 1.0
        int salary = _eco.GetMonthlySalaryForDesigner();
        Assert.AreEqual(_eco.baseDesignerSalary, salary);
    }

    // ===== Нехватка денег =====

    [Test] public void FireRandomEmployee_NoStaff_ReturnsFalse()
    {
        // Через рефлексию: приватный метод
        var m = typeof(EconomyManager).GetMethod("FireRandomEmployee",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.IsNotNull(m, "FireRandomEmployee должен быть приватным методом");
        bool result = (bool)m.Invoke(_eco, null);
        Assert.IsFalse(result, "Без сотрудников возвращается false");
    }

    [Test] public void FireRandomEmployee_WithStaff_DecrementsOne()
    {
        _eco.Money = 10000;
        _eco.HireDesigner();
        _eco.HireMarketer();
        int beforeTotal = _eco.DesignerCount + _eco.MarketerCount + _eco.ManagerCount + _eco.EngineerCount + _eco.ScientistCount;

        var m = typeof(EconomyManager).GetMethod("FireRandomEmployee",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        bool result = (bool)m.Invoke(_eco, null);

        int afterTotal = _eco.DesignerCount + _eco.MarketerCount + _eco.ManagerCount + _eco.EngineerCount + _eco.ScientistCount;
        Assert.IsTrue(result);
        Assert.AreEqual(beforeTotal - 1, afterTotal, "Один сотрудник должен быть уволен");
    }
}