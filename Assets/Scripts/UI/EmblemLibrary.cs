using UnityEngine;

public static class EmblemLibrary
{
    public const int Count = 5;

    private static Sprite[] cached;

    public static Sprite Get(int index)
    {
        var all = GetAll();
        return (index >= 0 && all != null && index < all.Length) ? all[index] : null;
    }

    public static Sprite[] GetAll()
    {
        if (cached == null)
        {
            cached = Resources.LoadAll<Sprite>("Emblems");
            Debug.Log($"[EmblemLibrary] Найдено спрайтов в Resources/Emblems: {(cached != null ? cached.Length : 0)}");
        }
        return cached;
    }
}
