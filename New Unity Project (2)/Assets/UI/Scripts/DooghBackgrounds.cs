using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class DooghBackgrounds
{
    public const int CustomPrice = 2000;
    const string Key = "SelectedDooghBackground";
    const string Catalog = "CustomBackgroundCatalog1";
    const string Owned = "OwnedDooghBackground.";
    static readonly List<string> ids = new List<string> { "Classic", "Original-Kitchen", "Oak-Daylight", "Copper-Loft", "Sage-Studio", "Turquoise", "Courtyard", "Teahouse", "NorthernKitchen", "Falafel", "Yalda", "Mashhad", "Marvdasht", "Tabriz", "Shiraz", "Tehran", "Isfahan" };
    static readonly List<string> names = new List<string> { "CLASSIC", "ORIGINAL KITCHEN", "OAK DAYLIGHT", "COPPER LOFT", "SAGE STUDIO", "TURQUOISE", "COURTYARD", "TEAHOUSE", "NORTHERN KITCHEN", "FALAFEL SHOP", "SHAB-E CHELLEH (YALDA)", "MASHHAD", "MARVDASHT", "TABRIZ", "SHIRAZ", "TEHRAN", "ISFAHAN" };
    public static string[] Ids { get; private set; }
    public static string[] Names { get; private set; }
    static readonly Dictionary<string,int> prices = new Dictionary<string,int> {
        { "Original-Kitchen", 200 }, { "Oak-Daylight", 200 }, { "Copper-Loft", 200 }, { "Sage-Studio", 200 },
        { "Turquoise", 1000 }, { "Courtyard", 1000 }, { "Teahouse", 1000 }, { "NorthernKitchen", 1000 }, { "Falafel", 1000 }, { "Classic", 0 },
        { "Yalda", 1000 }, { "Mashhad", 700 }, { "Marvdasht", 700 }, { "Tabriz", 700 }, { "Shiraz", 700 }, { "Tehran", 700 }, { "Isfahan", 700 }
    };
    public static readonly CosmeticInventory Inventory = new CosmeticInventory(Key, Owned, "Classic", prices);
    static string FileFor(string id, bool thumb) => Path.Combine(Application.persistentDataPath, id + (thumb ? "-small.jpg" : ".jpg"));
    public static bool IsCustom(string id) => id.StartsWith("photo-", StringComparison.Ordinal);

    static DooghBackgrounds()
    {
        foreach (var id in PlayerPrefs.GetString(Catalog, "").Split('|'))
            if (IsCustom(id) && Guid.TryParseExact(id.Substring(6), "N", out _) && File.Exists(FileFor(id, false)))
                Register(id, PlayerPrefs.GetString(id, "CUSTOM"));
        Snapshot();
    }

    static void Register(string id, string name)
    {
        ids.Add(id);
        names.Add(name);
        prices[id] = CustomPrice;
    }

    static void Snapshot() { Ids = ids.ToArray(); Names = names.ToArray(); }

    public static Vector2 Pan(string id) => new Vector2(PlayerPrefs.GetFloat(id + ".panX", .5f), PlayerPrefs.GetFloat(id + ".panY", 1f));

    public static Sprite LoadPhoto(string id, bool thumb)
    {
        var texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
        try {
            if (texture.LoadImage(File.ReadAllBytes(FileFor(id, thumb)), true))
            {
                Rect rect = new Rect(0, 0, texture.width, texture.height);
                float aspect = PlayerPrefs.GetFloat(id + ".aspect", 0);
                if (thumb && aspect > 0)
                {
                    Vector2 original = rect.size;
                    rect.size = new Vector2(Mathf.Min(original.x, original.y * aspect), Mathf.Min(original.y, original.x / aspect));
                    rect.position = Vector2.Scale(original - rect.size, Vector2.one - Pan(id));
                }
                return Sprite.Create(texture, rect, Vector2.one * .5f);
            }
        } catch (IOException) { }
        UnityEngine.Object.Destroy(texture);
        return null;
    }

    public static Sprite Preview(string id) => IsCustom(id) ? LoadPhoto(id, true) : Resources.Load<Sprite>("DooghBackgrounds/Previews/" + id);
    public static Sprite SelectedArt() => IsCustom(Inventory.Current) ? LoadPhoto(Inventory.Current, false) : Resources.Load<Sprite>("DooghBackgrounds/" + Inventory.Current);

    public static byte[] Jpeg(Texture source, int maxSize)
    {
        float scale = Mathf.Min(1f, (float)maxSize / Mathf.Max(source.width, source.height));
        var target = RenderTexture.GetTemporary(Mathf.Max(1, Mathf.RoundToInt(source.width * scale)), Mathf.Max(1, Mathf.RoundToInt(source.height * scale)), 0, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        Texture2D copy = null;
        try {
            Graphics.Blit(source, target);
            RenderTexture.active = target;
            copy = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            copy.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            copy.Apply();
            return copy.EncodeToJPG(85);
        } finally {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            if (copy != null) UnityEngine.Object.Destroy(copy);
        }
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void SugarSyncPhotos();
#endif
    public static void DeletePhoto(string id)
    {
        int index = ids.IndexOf(id);
        if (index < 0 || !IsCustom(id)) throw new ArgumentException("Unknown custom photo");
        File.Delete(FileFor(id, false));
        if (Inventory.Current == id) Inventory.Select("Classic");
        ids.RemoveAt(index);
        names.RemoveAt(index);
        prices.Remove(id);
        Snapshot();
        PlayerPrefs.SetString(Catalog, string.Join("|", ids.FindAll(IsCustom)));
        foreach (string key in new[] { id, Owned + id, id + ".panX", id + ".panY", id + ".aspect" })
            PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
        try { File.Delete(FileFor(id, true)); }
        catch (IOException ex) { Debug.LogWarning(ex.Message); }
        catch (UnauthorizedAccessException ex) { Debug.LogWarning(ex.Message); }
#if UNITY_WEBGL && !UNITY_EDITOR
        SugarSyncPhotos();
#endif
    }

    public static bool Confirm(string id, string name, Texture photo, Vector2 pan, float aspect)
    {
        int cost = id != null && Inventory.Current == id ? 0 : CustomPrice;
        if (Coin_Counter.WalletBalance < cost) return false;
        if (id == null)
        {
            id = "photo-" + Guid.NewGuid().ToString("N");
            try {
                File.WriteAllBytes(FileFor(id, false), Jpeg(photo, 1600));
                File.WriteAllBytes(FileFor(id, true), Jpeg(photo, 192));
            } catch {
                File.Delete(FileFor(id, false));
                File.Delete(FileFor(id, true));
                throw;
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            SugarSyncPhotos();
#endif
            Register(id, name);
            Snapshot();
            PlayerPrefs.SetString(Catalog, string.Join("|", ids.FindAll(IsCustom)));
            PlayerPrefs.SetString(id, name);
            PlayerPrefs.SetInt(Owned + id, 1);
        }
        PlayerPrefs.SetString(Key, id);
        PlayerPrefs.SetFloat(id + ".panX", pan.x);
        PlayerPrefs.SetFloat(id + ".panY", pan.y);
        PlayerPrefs.SetFloat(id + ".aspect", aspect);
        if (cost > 0) Coin_Counter.WalletBalance -= cost;
        PlayerPrefs.Save();
        return true;
    }
}
