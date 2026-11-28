using UnityEngine;

// A bullet flies straight up. Bullets are reused (not created and destroyed every shot),
// which avoids small hiccups on slow phones.
public class Bullet2 : MonoBehaviour
{
    const float LifeTime = 1f;
    Vector2 dir;
    float bornAt;

    internal void Launch(Vector3 position, Vector2 direction)
    {
        bornAt = Time.time;
        dir = direction.normalized;
        transform.SetPositionAndRotation(position, Quaternion.FromToRotation(Vector3.up, dir));
        gameObject.SetActive(true);
    }

    // Put a bullet back in the pool (or destroy it if it isn't a pooled bullet)
    public static void Recycle(GameObject bullet)
    {
        if (bullet == null) return;
        if (bullet.GetComponent<Bullet2>() != null || bullet.GetComponent<SkinProjectile>() != null) bullet.SetActive(false);
        else Object.Destroy(bullet);
    }

    // (A hit is handled by the enemy: it counts the bullet once and turns it off.)

    void FixedUpdate()
    {
        if (Time.time - bornAt >= LifeTime) { gameObject.SetActive(false); return; }
        transform.Translate(dir * 0.17f, Space.World);
    }
}
