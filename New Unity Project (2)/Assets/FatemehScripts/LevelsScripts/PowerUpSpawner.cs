using System.Collections;
using UnityEngine;

public class PowerUpSpawner : MonoBehaviour
{
    public float cooldown = 20f;
    public float chance = 0.07f;

    void Start()
    {
        StartCoroutine(DropSchedule(PowerUpItem.Kind.Mint, DooghSkins.DropMultiplier("Mint")));
        StartCoroutine(DropSchedule(PowerUpItem.Kind.Gas, DooghSkins.DropMultiplier("Gas")));
    }

    IEnumerator DropSchedule(PowerUpItem.Kind kind, float rate)
    {
        var rest = new WaitForSeconds(cooldown / rate);
        var retry = new WaitForSeconds(1f / rate);
        while (true)
        {
            yield return rest;
            while (Random.value >= chance) yield return retry;

            // Each classic prize opportunity was a 50/50 choice. Keep that
            // distribution on each independent clock and scale the whole interval.
            if (Random.value >= 0.5f) continue;
            Camera cam = Camera.main;
            if (cam == null) continue;
            float top = cam.transform.position.y + cam.orthographicSize;
            PowerUpItem.Create(kind, new Vector3(Random.Range(-2.8f, 2.8f), top + 1f, 0f));
        }
    }
}
