using System.Collections.Generic;
using UnityEngine;

public class Shooter : MonoBehaviour
{
    SkinAbility ability;
    Renderer bottleRenderer;

    void Awake()
    {
        gameObject.AddComponent<DooghSkinView>();
        ability = gameObject.AddComponent<SkinAbility>();
        bottleRenderer = GetComponentInChildren<Renderer>();
    }

    Vector3 bulletSpawnPoint;
    public GameObject bulletPrefab;
    // Time between two shots while the finger is held down (in seconds).
    const float FireInterval = 0.15f;    // roughly 6.7 shots per second
    const float GasFireInterval = 0.1f;  // CO2: 10 shots per second
    float nextFizz;

    internal void ShootStandard(Vector3 position, Vector2 direction)
    {
        GetBullet(position).Launch(position, direction);
    }
    float lastShot = -10f;

    // Phones run games at 30 frames per second by default; ask for 60 so movement is smooth
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void SmoothFrameRate()
    {
        Application.targetFrameRate = 60;
    }

    bool pressOnUI;

    // ---- bullet pool: bullets are reused instead of created/destroyed every shot
    readonly List<Bullet2> pool = new List<Bullet2>();

    Bullet2 GetBullet(Vector3 pos)
    {
        foreach (Bullet2 shot in pool)
        {
            if (shot != null && !shot.gameObject.activeSelf) return shot;
        }
        var bullet = Instantiate(bulletPrefab, pos, Quaternion.identity);
        // A bullet must never be pushed or turned by anything (the bottle, coins, other bullets):
        // no physics pushing, no rotation, and its colliders only detect hits.
        var rb = bullet.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.freezeRotation = true;
        }
        foreach (var c in bullet.GetComponents<Collider2D>()) c.isTrigger = true;
        var visual = bullet.GetComponent<SpriteRenderer>();
        switch (DooghSkins.Current)
        {
            case "Juice": visual.color = new Color32(255, 151, 43, 255); break;
            case "Water": visual.color = new Color32(201, 239, 255, 255); break;
            case "Tea": visual.color = new Color32(179, 86, 36, 255); break;
        }
        var projectile = bullet.AddComponent<Bullet2>();
        pool.Add(projectile);
        return projectile;
    }

    // Bullets start at the top of the bottle (works wherever the doogh is placed)
    float MuzzleY()
    {
        return bottleRenderer != null ? bottleRenderer.bounds.max.y - 0.1f : 0.3f;
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;   // paused / game over
        if (Input.GetMouseButtonDown(0)) pressOnUI = PauseMenu.PointerOverUI();
        bulletSpawnPoint = new Vector3(transform.position.x, MuzzleY(), transform.position.z);
        bool gas = PowerUps.GasActive;

        // CO2: the doogh fizzes over
        if (gas && Time.time >= nextFizz)
        {
            nextFizz = Time.time + 0.04f;
            FizzBubble.At(new Vector3(transform.position.x + Random.Range(-0.15f, 0.15f), bulletSpawnPoint.y, 0f));
        }

        float interval = gas ? GasFireInterval : FireInterval;
        if (Input.GetKey(KeyCode.Mouse0) && !pressOnUI && Time.time - lastShot >= interval)
        {
            lastShot = Time.time;
            bool fruit = ability.RollFruitShot();
            if (gas)
            {
                FirePlayerShot(new Vector2(-0.32f, 1f), fruit);
                FirePlayerShot(new Vector2(0.32f, 1f), fruit);
            }
            FirePlayerShot(Vector2.up, fruit);
            Sfx.Play("shoot", 0.35f, 0.08f);
        }
    }

    void FirePlayerShot(Vector2 direction, bool fruit)
    {
        if (fruit) ability.FireFruit(bulletSpawnPoint, direction);
        else ShootStandard(bulletSpawnPoint, direction);
    }
}
