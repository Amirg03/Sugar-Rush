//using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Enemy : MonoBehaviour
{

    public static event System.Action<Enemy, Collider2D> PlayerHit;
    public float speed = 3f;
    private Rigidbody2D rb;
    EnemyFloorBounce canFloorBounce;
    public GameObject NextModel;
    public float health = 2f;

     void Start()
    {
        float turni = Random.Range(0, 2) * 2 - 1;
        rb = GetComponent<Rigidbody2D>();

        // How many bullets each enemy takes: red can 4, black can 3, sugar cube 2
        if (gameObject.CompareTag("Enemy3")) health = 4f;
        else if (gameObject.CompareTag("Enemy2")) health = 3f;
        else if (gameObject.CompareTag("Enemy1"))
        {
            health = 2f;
            var choices = SodaSkins.Cubes.EnabledSkins();
            if (choices.Length > 0)
            {
                var id = choices[Random.Range(0, choices.Length)];
                if (id != SodaSkins.Classic && TryGetComponent(out body))
                {
                    var sprite = Resources.Load<Sprite>("SugarSkins/" + id);
                    if (sprite != null)
                    {
                        body.sprite = sprite;
                        damagedSugar = Resources.Load<Sprite>("SugarSkins/" + id + "-Hit");
                        bodyColor = body.color;
                    }
                }
            }
        }
        maxHealth = health;

        // Cans use solid contacts with the playfield. Sugar and ghosts use the arcade bounds.
        StayInPlayfield bounds = null;
        if (CompareTag("Enemy2") || CompareTag("Enemy3"))
        {
            canFloorBounce = new EnemyFloorBounce(rb);
        }
        else
        {
            bounds = GetComponent<StayInPlayfield>();
            if (bounds == null) bounds = gameObject.AddComponent<StayInPlayfield>();
            if (CompareTag("Enemy1")) bounds.useCeiling = true;
        }

        if (gameObject.CompareTag("ghost"))
        {
            // The ghost floats around inside the screen, then disappears if nobody catches it
            bounds.useCeiling = true;
            rb.AddForce(new Vector2(9.8f * 25f * turni, 9.8f * 50f));
            StartCoroutine(GhostSafetyTimer());
            return;
        }

        rb.AddForce(new Vector2(9.8f * 25f * turni, 9.8f * 50f) * GameDifficulty.Speed);
        rb.gravityScale = GameDifficulty.Gravity;

        // About half of the cans and sugar cubes come down tilted and slowly spinning
        if (Random.value < 0.5f)
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(15f, 35f) * side);
            rb.angularVelocity = Random.Range(40f, 110f) * side;   // degrees per second
            rb.angularDrag = 0f;
        }
    }

    public float ghostLifetime = 7f;   // seconds the ghost stays after it first touches the ground

    bool ghostLanded;
    Collider2D groundCollider;

    // The countdown starts when the ghost touches the ground, not when it appears in the air
    void StartGhostCountdown()
    {
        if (ghostLanded) return;
        ghostLanded = true;
        StartCoroutine(GhostLifetime());
    }

    void OnCollisionEnter2D(Collision2D c)
    {
        if (!c.gameObject.CompareTag("Ground")) return;
        if (CompareTag("ghost")) StartGhostCountdown();
        else BounceCanOffFloor(c);
    }

    void OnCollisionStay2D(Collision2D c)
    {
        // A tilted can can keep one corner touching the floor after the initial impact.
        if (rb.velocity.y <= 0f && c.gameObject.CompareTag("Ground")) BounceCanOffFloor(c);
    }

    void BounceCanOffFloor(Collision2D contact)
    {
        if (!CompareTag("Enemy2") && !CompareTag("Enemy3")) return;
        if (contact.otherCollider is BoxCollider2D box)
        {
            for (int i = 0; i < contact.contactCount; i++)
            {
                if (contact.GetContact(i).normal.y < 0.5f) continue;
                if (canFloorBounce.TryGetVelocity(rb.velocity, box, contact.collider.bounds.max.y, 0f, out Vector2 velocity))
                    rb.velocity = velocity;
                return;
            }
        }
    }

    // ---- MINT: everything slows down. Speed and gravity are scaled together so the
    // path stays the same, only slower. (Skips the very first physics step so the
    // starting push is applied normally first.)
    bool slowed, firstStep = true;

    void ApplyMint()
    {
        if (rb == null) return;
        if (firstStep) { firstStep = false; return; }
        bool want = PowerUps.MintActive;
        if (want == slowed) return;
        float f = PowerUps.SlowFactor;
        if (want) { rb.velocity *= f; rb.angularVelocity *= f; rb.gravityScale *= f * f; }
        else { rb.velocity /= f; rb.angularVelocity /= f; rb.gravityScale /= f * f; }
        slowed = want;
    }

    void FixedUpdate()
    {
        ApplyMint();
        if (!gameObject.CompareTag("ghost") || ghostLanded) return;
        if (groundCollider == null)
        {
            GameObject g = GameObject.FindWithTag("Ground");
            if (g != null) groundCollider = g.GetComponent<Collider2D>();
            if (groundCollider == null) return;
        }
        // The playfield keeper bounces it off the ground without a physical hit, so check the height too
        foreach (Collider2D col in GetComponents<Collider2D>())
            if (col.enabled && col.bounds.min.y <= groundCollider.bounds.max.y + 0.05f) { StartGhostCountdown(); return; }
    }

    // Just in case it never reaches the ground (stuck somewhere): remove it after 30 s anyway
    IEnumerator GhostSafetyTimer()
    {
        yield return new WaitForSeconds(30f);
        StartGhostCountdown();
    }

    IEnumerator GhostLifetime()
    {
        // Visible for a while, blinks for the last 2 seconds, then is removed
        yield return new WaitForSeconds(Mathf.Max(0f, ghostLifetime - 2f));
        SpriteRenderer[] sprites = GetComponentsInChildren<SpriteRenderer>();
        float end = Time.time + 2f;
        bool on = true;
        while (Time.time < end)
        {
            on = !on;
            foreach (SpriteRenderer s in sprites) s.enabled = on;
            yield return new WaitForSeconds(Time.time > end - 0.8f ? 0.07f : 0.15f);
        }
        Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        bool isGhost = gameObject.CompareTag("ghost");
        bool isCan = gameObject.CompareTag("Enemy1") || gameObject.CompareTag("Enemy2") || gameObject.CompareTag("Enemy3");

        if (isCan && health <= 0f) return;
        if (isCan && other.isTrigger && other.transform.parent != null &&
            other.transform.parent.TryGetComponent<DooghSkinView>(out var player) && other == player.BodyHitbox)
        {
            if (!player.TryGetComponent<PlayerShield>(out var shield) || !shield.IsActive)
            {
                PlayerHit?.Invoke(this, other);
                player.gameObject.SetActive(false);
            }
            return;
        }

        if (other.gameObject.CompareTag("Shooter"))
        {
            if (isGhost)
            {
                // Ghost is a prize: catching it makes the player safe for 10 seconds
                PlayerShield shield = other.GetComponent<PlayerShield>();
                if (shield == null) shield = other.gameObject.AddComponent<PlayerShield>();
                shield.Activate(10f);
                PowerUpHud.ShowShield(shield, GetComponent<SpriteRenderer>().sprite);
                Sfx.Play("ghost", 1f, 0f);
                Destroy(gameObject);
            }
            return;
        }

        // Bullets fly through the ghost: only touching it with the bottle catches it
        if (isGhost) return;

        if (other.gameObject.CompareTag("Bullet") && isCan)
        {
            // Ignore subsequent contact callbacks for an already recycled bullet.
            if (!other.gameObject.activeSelf) return;
            other.TryGetComponent<SkinProjectile>(out var projectile);
            Vector3 impact = other.transform.position;
            Bullet2.Recycle(other.gameObject);
            if (projectile != null && projectile.IsCherry)
            {
                BurstCherry(impact);
                return;
            }
            if (health <= 1f || (projectile != null && projectile.IsOrangeSeed)) Pop();
            else
            {
                health -= 1f;
                ShowDamage(impact);
            }
        }
    }

    void BurstCherry(Vector3 impact)
    {
        const float radius = 1.8f;
        // Snapshot before splitting: this blast only affects enemies already on screen.
        var nearby = Physics2D.OverlapCircleAll(impact, radius);
        HitSpark.At(impact, GetComponent<SpriteRenderer>(), radius * 2f);
        Pop();
        foreach (var collider in nearby)
        {
            var enemy = collider.GetComponentInParent<Enemy>();
            if (enemy != null && !enemy.CompareTag("ghost") && enemy.health > 0f)
                enemy.Pop();
        }
    }

    void Pop()
    {
        if (health <= 0f) return;
        health = 0f;
        if (CompareTag("Enemy3")) Sfx.Play("can_big", 1f);
        else if (CompareTag("Enemy2")) Sfx.Play("can_small", 0.9f);
        else Sfx.Play("sugar", 0.8f);
        Destroy(gameObject);
        string nextSkin = sodaSkin != null && CompareTag("Enemy3") ? SodaSkins.ZeroVariant(sodaSkin) : null;
        SpawnNext(nextSkin);
        if (!CompareTag("Enemy1")) SpawnNext(nextSkin);
    }

    // ---- damage look: 3 stages for the cans (dented, squeezed + cracked, crushed + leaking)
    float maxHealth = 1f;
    SpriteRenderer body;
    Color bodyColor = Color.white;

    string sodaSkin;
    Sprite damagedSugar;

    public void ApplySodaSkin(string id)
    {
        var art = SodaSkins.Art(id);
        if (art == null || !TryGetComponent(out body)) return;
        sodaSkin = id;
        bodyColor = body.color;
        body.sprite = art;
    }

    void ShowDamage(Vector3 hitPoint)
    {
        HitSpark.At(hitPoint, body != null ? body : GetComponent<SpriteRenderer>());
        Sfx.Play("hit", 0.55f, 0.12f);
        if (body == null) { body = GetComponent<SpriteRenderer>(); if (body != null) bodyColor = body.color; }

        string kind = gameObject.CompareTag("Enemy3") ? "Red" : gameObject.CompareTag("Enemy2") ? "Black" : "Sugar";
        if (body != null)
        {
            string file;
            Sprite art = null;
            if (kind == "Sugar")
            {
                file = "Sugar1";
                art = damagedSugar;
            }
            else
            {
                float lost = (maxHealth - health) / maxHealth;            // 0..1
                int stage = Mathf.Clamp(Mathf.CeilToInt(lost * 3f), 1, 3); // red 4 hits: 1,2,3   black 3 hits: 1,2
                file = kind + stage;
                if (sodaSkin != null) art = SodaSkins.Art(sodaSkin, stage);
            }
            Sprite s = art ?? Resources.Load<Sprite>("Damage/" + file);
            if (s != null) body.sprite = s;
        }
        StopCoroutine("HitShake");
        StartCoroutine("HitShake");
    }

    Vector3 originalScale;
    bool scaleSaved;

    IEnumerator HitShake()
    {
        if (!scaleSaved) { originalScale = transform.localScale; scaleSaved = true; }
        float t = 0f;
        while (t < 0.15f)
        {
            t += Time.deltaTime;
            float k = 1f - t / 0.15f;
            transform.localScale = originalScale * (1f + 0.12f * k);
            if (body != null) body.color = Color.Lerp(bodyColor, new Color(1f, 0.55f, 0.55f, bodyColor.a), k);
            yield return null;
        }
        transform.localScale = originalScale;
        if (body != null) body.color = bodyColor;
    }

    void SpawnNext(string skin)
    {
        GameObject next = Instantiate(NextModel, transform.position, Quaternion.identity);
        if (skin != null && next.TryGetComponent<Enemy>(out var can))
            can.ApplySodaSkin(skin);
        next.SetActive(true);
    }
}




