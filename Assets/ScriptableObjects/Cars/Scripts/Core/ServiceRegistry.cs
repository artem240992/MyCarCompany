using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Лёгкий сервис-локатор. Регистрация в CarCompanyManager.Awake(),
/// разрешение — в контроллерах и других классах.
/// </summary>
public static class ServiceRegistry
{
    private static readonly Dictionary<Type, object> _services = new();

    public static void Register<T>(T instance) where T : class
    {
        if (instance == null)
        {
            Debug.LogWarning($"[ServiceRegistry] Попытка зарегистрировать null для {typeof(T).Name}");
            return;
        }
        _services[typeof(T)] = instance;
    }

    public static T Resolve<T>() where T : class
    {
        if (_services.TryGetValue(typeof(T), out var svc) && svc is T t)
            return t;

        // Fallback: если T — UnityEngine.Object, ищем в сцене
        if (typeof(UnityEngine.Object).IsAssignableFrom(typeof(T)))
        {
            var found = UnityEngine.Object.FindAnyObjectByType(typeof(T));
            if (found != null && found is T tFound)
            {
                _services[typeof(T)] = tFound;
                return tFound;
            }
        }

        Debug.LogError($"[ServiceRegistry] Сервис {typeof(T).Name} не зарегистрирован!");
        return null;
    }

    public static bool TryResolve<T>(out T service) where T : class
    {
        if (_services.TryGetValue(typeof(T), out var svc) && svc is T t)
        {
            service = t;
            return true;
        }
        service = null;
        return false;
    }

    public static void Clear()
    {
        _services.Clear();
    }
}