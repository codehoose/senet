using UnityEngine;

internal static class GameObjectExtensions
{
    public static int BlockIndex(this Transform t)
    {
        if (!t.name.StartsWith("Square ")) return -1;
        return int.Parse(t.name.Substring("Square ".Length));
    }

    public static bool HasDancer(this GameObject go, string dancerName)
        => HasDancer(go.transform, dancerName);

    public static bool HasDancer(this Transform t, string dancerName)
    {
        var transform = t.Find(dancerName);
        return transform;
    }

    public static bool IsOccupied(this GameObject go, out Transform dancer)
        => IsOccupied(go.transform, out dancer);

    public static bool IsOccupied(this Transform t, out Transform dancer)
    {
        if (t.HasDancer("Red") || t.HasDancer("Blue"))
        {
            dancer = t.Find("Red") ?? t.Find("Blue");
        }
        else
        {
            dancer = default(Transform);
        }

        return dancer;
    }
}
