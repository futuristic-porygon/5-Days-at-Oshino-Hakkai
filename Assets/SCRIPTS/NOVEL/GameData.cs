using System.Collections.Generic;
using UnityEngine;

public static class GameData
{
    public static int afecto_hana;
    public static int afecto_ruka;

    public static HashSet<string> flags = new HashSet<string>();
    public static bool minigameFinished = false;
    public static string PlayerName = "";

    public static void AddAffection(string change)
    {
        if (string.IsNullOrWhiteSpace(change)) return;

        string[] parts = change.Trim().Split(' ');
        if (parts.Length < 2) return;

        string name = parts[0];
        if (!int.TryParse(parts[1], out int amount)) return;

        switch (name)
        {
            case "afecto_hana": afecto_hana += amount; break;
            case "afecto_ruka": afecto_ruka += amount; break;
        }
    }

    public static void SetFlag(string flag)
    {
        if (!string.IsNullOrWhiteSpace(flag))
            flags.Add(flag.Trim());
    }

    public static bool HasFlag(string flag) => flags.Contains(flag);
}