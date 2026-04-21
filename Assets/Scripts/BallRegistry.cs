using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Static registry of all active balls. Avoids FindObjectsOfType at runtime.
/// </summary>
public static class BallRegistry
{
    public static readonly List<Ball> All = new List<Ball>(128);

    public static void Clear() => All.Clear();

    public static void Register(Ball b) => All.Add(b);

    /// <summary>Returns the nearest active enemy ball, or null if none.</summary>
    public static Ball GetNearestEnemy(Ball source)
    {
        Ball  nearest = null;
        float bestDist = float.MaxValue;

        foreach (Ball b in All)
        {
            if (b == null || !b.isActiveAndEnabled || b.teamId == source.teamId) continue;
            float d = Vector2.Distance(source.transform.position, b.transform.position);
            if (d < bestDist) { bestDist = d; nearest = b; }
        }

        return nearest;
    }

    public static (int blueAlive, int redAlive, float blueHp, float redHp) GetStats()
    {
        int   blueAlive = 0, redAlive = 0;
        float blueHp    = 0f, redHp   = 0f;

        foreach (Ball b in All)
        {
            if (b == null || !b.isActiveAndEnabled) continue;
            if (b.teamId == 0) { blueAlive++; blueHp += b.hp; }
            else               { redAlive++;  redHp  += b.hp; }
        }

        return (blueAlive, redAlive, blueHp, redHp);
    }
}
