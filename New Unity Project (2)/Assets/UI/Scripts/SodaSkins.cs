using System.Collections.Generic;
using UnityEngine;

public static class SodaSkins
{
    public const string Classic = "Classic";
    const string EnabledPrefix = "EnabledSodaSkin.";
    public static readonly string[] Ids = { Classic, "Sprat", "Fonta", "Winster" };
    public static readonly string[] Names = { "CLASSIC", "SPRAT", "FONTA", "WINSTER" };

    static readonly CosmeticInventory Inventory = new CosmeticInventory(
        "SelectedSodaSkin", "OwnedSodaSkin.", Classic, new Dictionary<string, int>
        {
            { Classic, 0 }, { "Sprat", 2000 }, { "Fonta", 2000 }, { "Winster", 2000 }
        });

    public static bool IsOwned(string id) => Inventory.IsOwned(id);
    public static int Price(string id) => Inventory.Price(id);
    public static bool TryBuy(string id) => Inventory.TryBuy(id);
    public static string ZeroVariant(string id) => id + "-Zero";

    public static bool IsEnabled(string id)
    {
        return IsOwned(id) && PlayerPrefs.GetInt(EnabledPrefix + id, id == Classic ? 1 : 0) == 1;
    }

    public static void SaveEnabled(HashSet<string> selected)
    {
        if (!System.Array.Exists(Ids, id => IsOwned(id) && selected.Contains(id))) return;
        foreach (var id in Ids)
            PlayerPrefs.SetInt(EnabledPrefix + id, IsOwned(id) && selected.Contains(id) ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static string[] EnabledSkins() => System.Array.FindAll(Ids, IsEnabled);

    public static Sprite Art(string id, int damage = 0)
    {
        string suffix = damage == 0 ? "" : "-Damage" + damage;
        return Resources.Load<Sprite>("SodaSkins/" + id + suffix);
    }
}
