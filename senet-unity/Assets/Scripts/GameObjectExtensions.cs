using UnityEngine;

internal static class GameObjectExtensions
{
    public static int BlockIndex(this Transform t)
    {
        if (!t.name.StartsWith("Square ")) return -1;
        return int.Parse(t.name.Substring("Square ".Length));
    }

    public static bool HasDancer(this GameObject go, string dancerName) => HasDancer(go.transform, dancerName);

    public static bool HasDancer(this Transform t, string dancerName)
    {
        var transform = t.Find(dancerName);
        return transform;
    }
}