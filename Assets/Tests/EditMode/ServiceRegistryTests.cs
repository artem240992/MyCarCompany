using NUnit.Framework;
using UnityEngine;

// ============================================================
// SERVICEREGISTRY — лёгкий сервис-локатор
// ============================================================
public class ServiceRegistryTests
{
    private class TestService
    {
        public string Name { get; set; }
    }

    private class AnotherService
    {
        public int Value { get; set; }
    }

    [SetUp]
    public void SetUp()
    {
        ServiceRegistry.Clear();
    }

    [TearDown]
    public void TearDown()
    {
        ServiceRegistry.Clear();
    }

    [Test]
    public void RegisterAndResolve_ReturnsSameInstance()
    {
        var svc = new TestService { Name = "test" };
        ServiceRegistry.Register(svc);

        var resolved = ServiceRegistry.Resolve<TestService>();
        Assert.IsNotNull(resolved);
        Assert.AreSame(svc, resolved);
    }

    [Test]
    public void TryResolve_NotFound_ReturnsFalse()
    {
        bool found = ServiceRegistry.TryResolve<TestService>(out var svc);
        Assert.IsFalse(found);
        Assert.IsNull(svc);
    }

    [Test]
    public void TryResolve_Found_ReturnsTrue()
    {
        var svc = new TestService { Name = "test" };
        ServiceRegistry.Register(svc);

        bool found = ServiceRegistry.TryResolve<TestService>(out var resolved);
        Assert.IsTrue(found);
        Assert.AreSame(svc, resolved);
    }

    [Test]
    public void Register_OverwritesPrevious()
    {
        var svc1 = new TestService { Name = "first" };
        var svc2 = new TestService { Name = "second" };

        ServiceRegistry.Register(svc1);
        ServiceRegistry.Register(svc2);

        var resolved = ServiceRegistry.Resolve<TestService>();
        Assert.AreSame(svc2, resolved, "Повторная регистрация должна перезаписать");
    }

    [Test]
    public void Clear_RemovesAllServices()
    {
        ServiceRegistry.Register(new TestService());
        ServiceRegistry.Clear();

        bool found = ServiceRegistry.TryResolve<TestService>(out _);
        Assert.IsFalse(found);
    }

    [Test]
    public void Register_DifferentTypes_AreIsolated()
    {
        var svcA = new TestService { Name = "A" };
        var svcB = new AnotherService { Value = 42 };

        ServiceRegistry.Register(svcA);
        ServiceRegistry.Register(svcB);

        Assert.AreSame(svcA, ServiceRegistry.Resolve<TestService>());
        Assert.AreSame(svcB, ServiceRegistry.Resolve<AnotherService>());
    }

    [Test]
    public void Register_Null_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => ServiceRegistry.Register<TestService>(null));
    }

    [Test]
    public void Resolve_NullRegistered_ReturnsFallbackOrNull()
    {
        // После регистрации null сервис не найден
        ServiceRegistry.Register<TestService>(null);
        bool found = ServiceRegistry.TryResolve<TestService>(out _);
        Assert.IsFalse(found);
    }
}