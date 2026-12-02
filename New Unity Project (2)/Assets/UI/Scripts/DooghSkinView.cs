using UnityEngine;

public class DooghSkinView : MonoBehaviour
{
    SpriteRenderer body, left, right;
    Sprite originalBody;
    Vector3 originalScale;
    Material originalMaterial, flapMaterial;
    public PolygonCollider2D BodyHitbox { get; private set; }

    // Body contours in percentages of the source image, measured from its top left.
    // The contact area stays on the stationary artwork throughout a wing flap.
    static readonly Vector2[] ClassicOutline = {
        new(29,2), new(68,2), new(78,28), new(92,50), new(86,71), new(91,88),
        new(86,92), new(15,92), new(10,88), new(15,70), new(8,51), new(21,28)
    };
    static readonly Vector2[] BottleOutline = {
        new(42,3), new(57,3), new(59,13), new(64,29), new(69,54), new(66,71),
        new(69,93), new(65,97), new(35,97), new(32,94), new(35,71), new(31,54), new(36,30)
    };
    static readonly Vector2[] PersianOutline = {
        new(23,18), new(31,14), new(68,14), new(76,18), new(76,23), new(71,32),
        new(66,79), new(62,86), new(38,86), new(33,79), new(28,32), new(23,23)
    };
    static readonly Vector2[] AyranOutline = {
        new(26,24), new(31,13), new(47,4), new(55,5), new(67,19), new(69,29),
        new(64,48), new(66,67), new(63,81), new(59,88), new(59,95),
        new(36,95), new(36,88), new(32,81), new(29,67), new(32,49)
    };
    static readonly Vector2[] WaterOutline = {
        new(38,4), new(60,4), new(60,19), new(67,28), new(69,36), new(67,48),
        new(67,91), new(63,96), new(33,96), new(29,91), new(30,48), new(28,37),
        new(31,28), new(40,19)
    };
    static readonly Vector2[] JuiceOutline = {
        new(40,23), new(60,23), new(60,34), new(64,40), new(70,47), new(70,90),
        new(66,95), new(33,95), new(29,90), new(29,49), new(33,42), new(41,34)
    };
    static readonly Vector2[] MilkshakeOutline = {
        new(44,12), new(49,9), new(55,13), new(61,8), new(64,10), new(61,26),
        new(66,33), new(65,40), new(60,66), new(54,86), new(59,94), new(58,98),
        new(39,98), new(38,94), new(44,86), new(37,65), new(32,35), new(35,27)
    };
    static readonly Vector2[] MilkOutline = {
        new(35,9), new(64,9), new(69,31), new(69,84), new(60,91),
        new(28,91), new(28,33), new(35,17)
    };

    static readonly Vector2[] TeaOutline = {
        new(33,25), new(38,22), new(62,22), new(66,25), new(61,42), new(60,54),
        new(66,72), new(65,78), new(61,84), new(39,84), new(33,78), new(33,72), new(38,54), new(38,42)
    };

    void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        var hitArea = new GameObject("Body hit area");
        hitArea.layer = gameObject.layer;
        hitArea.transform.SetParent(transform, false);
        BodyHitbox = hitArea.AddComponent<PolygonCollider2D>();
        BodyHitbox.isTrigger = true;
        left = transform.Find("LeftWing").GetComponent<SpriteRenderer>();
        right = transform.Find("RightWing").GetComponent<SpriteRenderer>();
        originalBody = body.sprite;
        originalScale = transform.localScale;
        originalMaterial = body.sharedMaterial;
        flapMaterial = new Material(Resources.Load<Shader>("DooghSkins/FeatherFlap"));
    }

    void OnEnable() { DooghSkins.Changed += Apply; Apply(); }
    void OnDisable() { DooghSkins.Changed -= Apply; }
    void OnDestroy() { Destroy(flapMaterial); }

    void Apply()
    {
        string id = DooghSkins.Current;
        bool compact = id == "Tea" || id == "Ayran" || id == "Milk" || id == "Juice" || id == "Milkshake" || id == "Persian";
        transform.localScale = compact ? originalScale * 0.85f : originalScale;
        bool classic = id == "Classic";
        body.sprite = classic ? originalBody : DooghSkins.Art(id);
        SetBodyOutline(id, body.sprite);
        left.enabled = right.enabled = classic;
        body.sharedMaterial = classic ? originalMaterial : flapMaterial;
        if (classic) return;
        flapMaterial.SetFloat("_TeaFill", id == "Tea" ? 0f : -1f);

        // UV coordinates of the stationary body, including its widest outline.
        Vector4 roots = new Vector4(.27f, .74f, 0, 0);
        Vector4 band = new Vector4(.06f, .96f, 0, 0);
        switch (id)
        {
            case "Persian": roots = new Vector4(.19f, .81f, 0, 0); break;
            case "Ayran":
                roots = new Vector4(.265f, .72f, 0, 0);
                // Keep the copper handle fixed above the right wing.
                band = new Vector4(.10f, .40f, .20f, 0);
                break;
            case "Tea":
                roots = new Vector4(.33f, .67f, 0, 0);
                band = new Vector4(.31f, .72f, 0, 0);
                break;
            case "Milkshake": roots = new Vector4(.32f, .66f, 0, 0); break;
            case "Water":
            case "Juice":
            case "Milk": roots = new Vector4(.24f, .76f, 0, 0); break;
        }
        flapMaterial.SetVector("_Roots", roots);
        flapMaterial.SetVector("_Band", band);
    }

    void SetBodyOutline(string id, Sprite sprite)
    {
        Vector2[] outline = id switch
        {
            "Classic" => ClassicOutline, "Persian" => PersianOutline, "Ayran" => AyranOutline,
            "Tea" => TeaOutline, "Water" => WaterOutline, "Juice" => JuiceOutline, "Milk" => MilkOutline, "Milkshake" => MilkshakeOutline,
            _ => BottleOutline
        };
        var points = new Vector2[outline.Length];
        Vector2 size = sprite.rect.size;
        for (int i = 0; i < points.Length; i++)
        {
            Vector2 pixel = new Vector2(size.x * outline[i].x, size.y * (100f - outline[i].y)) * 0.01f;
            points[i] = (pixel - sprite.pivot) / sprite.pixelsPerUnit;
        }
        BodyHitbox.SetPath(0, points);
    }
}
