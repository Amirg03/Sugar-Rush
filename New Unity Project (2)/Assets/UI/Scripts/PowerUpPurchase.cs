using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PowerUpPurchase : MonoBehaviour
{
    const int Price = 500;
    const float OfferCooldown = 20f;
    const float ScanInterval = 0.4f;
    const float VisibleSeconds = 8f;

    enum Power { Mint, Gas, Shield }
    static readonly string[] Names = { "MINT", "GAS", "SHIELD" };

    Shooter player;
    PolygonCollider2D playerHitbox;
    Camera playCamera;
    Button button;
    TMP_Text nameLabel;
    Sprite shieldIcon;
    const float DangerThreshold = 1.1f;
    const int CrowdedCanCount = 3;
    const float DirectThreat = 0.65f;
    const float Horizon = 2f;
    Power offeredPower;
    readonly List<Observation> observations = new List<Observation>();
    // Bias, stationary-player trajectory, moving-player trajectory, current proximity.
    static readonly Vector4 Prior = new Vector4(-5f, 4f, 3f, 1.5f);
    Vector4 weights;
    Vector2 previousCenter;
    float previousScanTime = -1f;
    bool learned;

    struct Observation
    {
        public Enemy enemy;
        public Vector4 features;
        public float deadline;
    }

    void OnEnable() => Enemy.PlayerHit += LearnHit;
    void OnDisable()
    {
        Enemy.PlayerHit -= LearnHit;
        ResetObservations();
        SaveModel();
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) SaveModel();
    }

    void SaveModel()
    {
        if (!learned) return;
        for (int i = 0; i < 4; i++) PlayerPrefs.SetFloat("OfferRiskLogitV1_" + i, weights[i]);
        PlayerPrefs.Save();
        learned = false;
    }

    void ResetObservations()
    {
        observations.Clear();
        previousScanTime = -1f;
    }

    float nextOffer, nextScan, expires;

    void Start()
    {
        for (int i = 0; i < 4; i++) weights[i] = PlayerPrefs.GetFloat("OfferRiskLogitV1_" + i, Prior[i]);
        player = FindFirstObjectByType<Shooter>();
        if (player == null) { enabled = false; return; }
        playerHitbox = player.GetComponent<DooghSkinView>().BodyHitbox;
        playCamera = Camera.main;
        shieldIcon = Resources.Load<Sprite>("PowerUps/Ghost");
        Build();
    }

    void Update()
    {
        bool canPlay = player != null && player.isActiveAndEnabled && Time.timeScale > 0f;
        float now = Time.time;
        if (player == null || !player.isActiveAndEnabled)
        {
            ResetObservations();
            expires = 0f;
            nextOffer = 0f;
        }
        if (canPlay && now >= nextScan)
        {
            nextScan = now + ScanInterval;
            bool danger = TryRecommend(out var recommendation);
            if (danger && now >= expires && now >= nextOffer)
            {
                offeredPower = recommendation;
                nameLabel.text = Names[(int)offeredPower];
                expires = now + VisibleSeconds;
                nextOffer = now + OfferCooldown;
                Sfx.Play("offer_ready", 0.36f, 0f);
            }
        }

        bool visible = canPlay && now < expires;
        if (visible && !Available(offeredPower))
        {
            expires = 0f;
            visible = false;
        }
        button.gameObject.SetActive(visible);
        button.interactable = Coin_Counter.WalletBalance >= Price;
    }

    bool Available(Power power)
    {
        if (power == Power.Mint) return !PowerUps.MintActive;
        if (power == Power.Gas) return !PowerUps.GasActive;
        return player != null && (!player.TryGetComponent<PlayerShield>(out var shield) || !shield.IsActive);
    }

    bool TryRecommend(out Power power)
    {
        power = Power.Shield;
        if (playCamera == null || playerHitbox == null) return false;
        bool vulnerable = Available(Power.Shield);
        if (!vulnerable) ResetObservations();
        float now = Time.time;
        ResolveObservations(now, null);
        Bounds target = playerHitbox.bounds;
        Vector2 center = target.center;
        Vector2 playerVelocity = previousScanTime >= 0f && now > previousScanTime
            ? (center - previousCenter) / (now - previousScanTime) : Vector2.zero;
        previousCenter = center;
        previousScanTime = now;
        Vector3 playerViewport = playCamera.WorldToViewportPoint(center);
        int visibleCans = 0;
        float total = 0f;
        float strongestApproach = 0f;
        float weightedHealth = 0f;
        foreach (var enemy in FindObjectsByType<Enemy>(UnityEngine.FindObjectsSortMode.InstanceID))
        {
            if (enemy.health <= 0f || enemy.CompareTag("ghost") ||
                !enemy.TryGetComponent<Rigidbody2D>(out var body) ||
                !enemy.TryGetComponent<Collider2D>(out var collider) || !collider.enabled) continue;
            Bounds bounds = collider.bounds;
            Vector3 viewport = playCamera.WorldToViewportPoint(bounds.center);
            if (viewport.z <= 0 || viewport.x < 0 || viewport.x > 1 || viewport.y < 0 || viewport.y > 1) continue;
            if (enemy.CompareTag("Enemy2") || enemy.CompareTag("Enemy3")) visibleCans++;
            Vector2 gravity = Physics2D.gravity * body.gravityScale;
            float stationaryRisk = CollisionRisk(target, bounds, body.velocity, gravity);
            float movingRisk = CollisionRisk(target, bounds, body.velocity - playerVelocity, gravity);
            float distance = Gap(bounds.center - target.center, bounds.extents + target.extents);
            float proximity = 1f / (1f + distance / Mathf.Max(target.extents.x, 0.01f));
            var features = new Vector4(1f, stationaryRisk, movingRisk, proximity);
            // Nearby enemies also occupy escape routes, even if they currently miss the bottle.
            float verticalPressure = 1f - Mathf.Clamp01(Mathf.Abs(viewport.y - playerViewport.y) / 0.46f);
            float horizontalPressure = 1f - Mathf.Clamp01(Mathf.Abs(viewport.x - playerViewport.x) / 0.80f);
            float crowdRisk = verticalPressure * horizontalPressure;
            float risk = Mathf.Max(Probability(features), crowdRisk);
            total += risk;
            weightedHealth += risk * enemy.health;
            strongestApproach = Mathf.Max(strongestApproach, movingRisk);
            if (vulnerable)
                observations.Add(new Observation { enemy = enemy, features = features, deadline = now + Horizon });
        }
        if (total < DangerThreshold && visibleCans < CrowdedCanCount && strongestApproach < DirectThreat) return false;
        if (vulnerable && strongestApproach >= DirectThreat) return true;
        bool gasReady = Available(Power.Gas);
        if (gasReady && weightedHealth >= 2.8f * total) power = Power.Gas;
        else if (Available(Power.Mint)) power = Power.Mint;
        else if (gasReady) power = Power.Gas;
        else return vulnerable;
        return true;
    }

    float Probability(Vector4 features) => 1f / (1f + Mathf.Exp(-Vector4.Dot(weights, features)));

    void LearnHit(Enemy enemy, Collider2D hitbox)
    {
        if (playerHitbox != hitbox) return;
        ResolveObservations(Time.time, enemy);
        ResetObservations(); // The death ended the observation window for all other enemies.
        SaveModel();
    }

    void ResolveObservations(float now, Enemy hit)
    {
        // Online logistic regression with cross-entropy loss and a weak prior for sparse early data.
        Vector4 gradient = Vector4.zero;
        int count = 0;
        for (int i = observations.Count - 1; i >= 0; i--)
        {
            var sample = observations[i];
            bool positive = hit != null && sample.enemy == hit && now <= sample.deadline;
            if (!positive && now < sample.deadline && sample.enemy != null) continue;
            float label = positive ? 1f : 0f;
            gradient += (label - Probability(sample.features)) * sample.features;
            count++;
            int last = observations.Count - 1;
            observations[i] = observations[last];
            observations.RemoveAt(last);
        }
        if (count == 0) return;
        weights += 0.04f * (gradient / count - 0.015f * (weights - Prior));
        learned = true;
    }

    static float CollisionRisk(Bounds target, Bounds enemy, Vector2 velocity, Vector2 gravity)
    {
        // Predict separation between the two hitboxes if the player holds position.
        Vector2 offset = enemy.center - target.center;
        Vector2 reach = target.extents + enemy.extents;
        float margin = Mathf.Max(target.extents.x, 0.01f);
        float previous = Gap(offset, reach);
        if (previous <= 0f) return 1f;
        float best = 0f;
        for (int step = 1; step <= 40; step++)
        {
            float t = Horizon * step / 40f;
            Vector2 predicted = offset + velocity * t + 0.5f * gravity * t * t;
            float gap = Gap(predicted, reach);
            if (gap < previous)
            {
                float proximity = 1f - Mathf.Clamp01(gap / margin);
                best = Mathf.Max(best, proximity * (1f - t / Horizon));
            }
            previous = gap;
        }
        return best;
    }

    static float Gap(Vector2 delta, Vector2 reach)
    {
        return new Vector2(Mathf.Max(0f, Mathf.Abs(delta.x) - reach.x),
            Mathf.Max(0f, Mathf.Abs(delta.y) - reach.y)).magnitude;
    }

    void Buy()
    {
        if (player == null || !player.isActiveAndEnabled || Time.timeScale <= 0f ||
            !Available(offeredPower) || Time.time >= expires || Coin_Counter.WalletBalance < Price) return;

        expires = 0f;
        button.gameObject.SetActive(false);
        Coin_Counter.WalletBalance -= Price;
        PlayerPrefs.Save();

        switch (offeredPower)
        {
            case Power.Mint:
                PowerUps.Mint();
                break;
            case Power.Gas:
                PowerUps.Gas();
                break;
            case Power.Shield:
                if (!player.TryGetComponent<PlayerShield>(out var shield))
                    shield = player.gameObject.AddComponent<PlayerShield>();
                shield.Activate(Mathf.Max(PowerUps.Duration, shield.SecondsLeft));
                PowerUpHud.ShowShield(shield, shieldIcon);
                Sfx.Play("ghost", 1f, 0f);
                break;
        }
    }

    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(900f, 1600f);
        gameObject.AddComponent<GraphicRaycaster>();

        var card = Rect("Power-up purchase button", transform, new Vector2(0f, 1f),
            new Vector2(135f, -294f), new Vector2(222f, 114f));
        var background = card.gameObject.AddComponent<Image>();
        background.color = new Color32(22, 23, 32, 235);
        button = card.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(Buy);

        var icon = Rect("Price tag", card, new Vector2(0.5f, 0.5f),
            new Vector2(-66f, 0f), new Vector2(86f, 86f)).gameObject.AddComponent<Image>();
        icon.sprite = Resources.Load<Sprite>("PowerUps/PurchaseTag");
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        var score = FindFirstObjectByType<Coin_Counter>();
        var font = score != null && score.label != null ? score.label.font : null;
        nameLabel = Label(card, "Power", 22f, 31f, Color.white, font);
        Label(card, "Price", -20f, 27f, new Color32(255, 211, 0, 255), font).text = Price + " COINS";
        card.gameObject.SetActive(false);
    }

    static TMP_Text Label(RectTransform parent, string name, float y, float size, Color color, TMP_FontAsset font)
    {
        var label = Rect(name, parent, new Vector2(0.5f, 0.5f),
            new Vector2(39f, y), new Vector2(126f, 39f)).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        label.color = color;
        label.raycastTarget = false;
        return label;
    }

    static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }
}

