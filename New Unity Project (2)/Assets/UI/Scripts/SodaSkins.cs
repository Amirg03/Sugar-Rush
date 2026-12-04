using System.Collections.Generic;
using UnityEngine;

public static class SodaSkins
{
    public const string Classic = "Classic";
    public static readonly EnemySkinCollection Cans = new EnemySkinCollection("Soda", 2000,
        new[] { Classic, "Sprat", "Fonta", "Winster" }, new[] { "CLASSIC", "SPRAT", "FONTA", "WINSTER" });
    public static readonly EnemySkinCollection Cubes = new EnemySkinCollection("Sugar", 1000,
        new[] { Classic, "Bandit", "Pahlavan" }, new[] { "CLASSIC", "BANDIT", "PAHLAVAN" });

    public static string ZeroVariant(string id) => id + "-Zero";
    public static string[] EnabledSkins() => Cans.EnabledSkins();

    public static Sprite Art(string id, int damage = 0)
    {
        string suffix = damage == 0 ? "" : "-Damage" + damage;
        return Resources.Load<Sprite>("SodaSkins/" + id + suffix);
    }
}

public sealed class EnemySkinCollection
{
    public readonly string[] Ids, Names;
    public readonly CosmeticInventory Inventory;
    readonly string enabledPrefix;

    public EnemySkinCollection(string kind, int price, string[] ids, string[] names)
    {
        Ids = ids;
        Names = names;
        enabledPrefix = "Enabled" + kind + "Skin.";
        var prices = new Dictionary<string, int>();
        foreach (var id in ids) prices[id] = id == SodaSkins.Classic ? 0 : price;
        Inventory = new CosmeticInventory("Selected" + kind + "Skin", "Owned" + kind + "Skin.", SodaSkins.Classic, prices);
    }

    public string[] EnabledSkins() => System.Array.FindAll(Ids, id => Inventory.IsOwned(id) &&
        PlayerPrefs.GetInt(enabledPrefix + id, id == SodaSkins.Classic ? 1 : 0) == 1);

    public void SaveEnabled(HashSet<string> selected)
    {
        if (!System.Array.Exists(Ids, id => Inventory.IsOwned(id) && selected.Contains(id))) return;
        foreach (var id in Ids)
            PlayerPrefs.SetInt(enabledPrefix + id, Inventory.IsOwned(id) && selected.Contains(id) ? 1 : 0);
        PlayerPrefs.Save();
    }
}
