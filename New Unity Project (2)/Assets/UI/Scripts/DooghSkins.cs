using UnityEngine;
using System.Collections.Generic;

public static class DooghSkins
{
    public static readonly string[] Ids = { "Classic", "Mint", "Gas", "Herbs", "Persian", "Ayran", "Water", "Juice", "Milk", "Milkshake", "Tea" };
    public static readonly string[] Names = { "CLASSIC", "MINT", "SPARKLING", "PENNYROYAL & HERBS", "TRADITIONAL", "AYRAN", "WATER", "ORANGE JUICE", "MILK", "VANILLA SHAKE", "PERSIAN TEA" };
    const string Key = "SelectedDooghSkin";
    const string OwnedPrefix = "OwnedDooghSkin.";
    static readonly Dictionary<string, int> Prices = new Dictionary<string, int>
    {
        { "Classic", 0 }, { "Mint", 100 }, { "Gas", 100 }, { "Herbs", 100 },
        { "Persian", 1500 }, { "Ayran", 2000 }, { "Water", 1000 },
        { "Juice", 1000 }, { "Milk", 1500 }, { "Milkshake", 1500 }, { "Tea", 2000 }
    };
    public static readonly CosmeticInventory Inventory = new CosmeticInventory(Key, OwnedPrefix, "Classic", Prices);
    public static float DropMultiplier(string specialistSkin)
    {
        string skin = Current;
        if (skin == "Persian") return 1.5f;
        return skin == specialistSkin ? 2f : 1f;
    }

    public static string Current => Inventory.Current;
    public static event System.Action Changed
    {
        add => Inventory.Changed += value;
        remove => Inventory.Changed -= value;
    }
    public static Sprite Art(string id) => Resources.Load<Sprite>("DooghSkins/" + id);
}
