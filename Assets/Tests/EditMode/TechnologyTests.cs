using NUnit.Framework;

// ============================================================
// TECHNOLOGY — доступность по дате, базовые поля
// ============================================================
public class TechnologyTests
{
    [Test]
    public void IsAvailable_ExactDate_True()
    {
        var tech = new Technology { availableYear = 2025, availableMonth = 6 };
        Assert.IsTrue(tech.IsAvailable(2025, 6));
    }

    [Test]
    public void IsAvailable_FutureYear_False()
    {
        var tech = new Technology { availableYear = 2030, availableMonth = 1 };
        Assert.IsFalse(tech.IsAvailable(2025, 6));
    }

    [Test]
    public void IsAvailable_FutureMonthSameYear_False()
    {
        var tech = new Technology { availableYear = 2025, availableMonth = 12 };
        Assert.IsFalse(tech.IsAvailable(2025, 6));
    }

    [Test]
    public void IsAvailable_PastDate_True()
    {
        var tech = new Technology { availableYear = 2020, availableMonth = 1 };
        Assert.IsTrue(tech.IsAvailable(2025, 6));
    }

    [Test]
    public void IsAvailable_LaterMonthSameYear_True()
    {
        var tech = new Technology { availableYear = 2025, availableMonth = 3 };
        Assert.IsTrue(tech.IsAvailable(2025, 6));
    }

    [Test]
    public void IsAvailable_EarlierMonthSameYear_False()
    {
        var tech = new Technology { availableYear = 2025, availableMonth = 9 };
        Assert.IsFalse(tech.IsAvailable(2025, 6));
    }

    [Test]
    public void DefaultTech_NotResearched()
    {
        var tech = new Technology();
        Assert.IsFalse(tech.isResearched);
    }

    [Test]
    public void DefaultTech_NoRequirements()
    {
        var tech = new Technology();
        Assert.That(tech.requiredTechNames, Is.Null.Or.Empty);
    }

    [Test]
    public void DefaultTech_DemoUnlockOff()
    {
        var tech = new Technology();
        Assert.IsFalse(tech.unlockCarOnResearch);
    }

    [Test]
    public void Tech_AllFieldsSettable()
    {
        var tech = new Technology
        {
            techName = "TestTech",
            description = "Desc",
            researchCost = 500,
            isResearched = true,
            requiredTechNames = new[] { "Req1", "Req2" },
            priceModifier = 1.1f,
            demandModifier = 1.2f,
            unlockCarOnResearch = true,
            availableYear = 2026,
            availableMonth = 3
        };

        Assert.AreEqual("TestTech", tech.techName);
        Assert.AreEqual(500, tech.researchCost);
        Assert.IsTrue(tech.isResearched);
        Assert.AreEqual(2, tech.requiredTechNames.Length);
        Assert.AreEqual(1.1f, tech.priceModifier, 0.001f);
        Assert.AreEqual(1.2f, tech.demandModifier, 0.001f);
        Assert.IsTrue(tech.unlockCarOnResearch);
        Assert.AreEqual(2026, tech.availableYear);
        Assert.AreEqual(3, tech.availableMonth);
    }
}