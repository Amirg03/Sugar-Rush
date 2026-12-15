using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class TeaVisit : MonoBehaviour
{
    const float RefillSeconds = 30f;
    const float TravelSeconds = 2f;
    int fillProperty;
    readonly List<SpriteRenderer> snacks = new List<SpriteRenderer>();
    SpriteRenderer glass, uncle;
    readonly List<UnityEngine.EventSystems.RaycastResult> uiHits = new List<UnityEngine.EventSystems.RaycastResult>();
    Camera cam;
    float elapsed;

    void Awake()
    {
        glass = GetComponent<SpriteRenderer>();
        fillProperty = Shader.PropertyToID("_TeaFill");
        cam = Camera.main;
    }

    void OnEnable() => DrawFill();

    void DrawFill()
    {
        // DooghSkinView owns a per-player instance of FeatherFlap.
        glass.sharedMaterial.SetFloat(fillProperty, Mathf.Clamp01(elapsed / RefillSeconds));
    }

    void Update()
    {
        if (Time.timeScale <= 0f) return;
        if (elapsed < RefillSeconds)
        {
            elapsed = Mathf.Min(RefillSeconds, elapsed + Time.deltaTime);
            DrawFill();
            if (elapsed >= RefillSeconds) Sfx.Play("tea_ready", .55f, 0f);
        }
        if (elapsed < RefillSeconds || cam == null || !TappedGlass()) return;
        elapsed = 0f;
        DrawFill();
        StartCoroutine(Visit());
    }

    bool TappedGlass()
    {
        if (Input.touchCount == 0)
            return Input.GetMouseButtonDown(0) && HitsGlass(Input.mousePosition);
        for (int i = 0; i < Input.touchCount; i++)
        {
            var touch = Input.GetTouch(i);
            if (touch.phase == TouchPhase.Began && HitsGlass(touch.position)) return true;
        }
        return false;
    }

    bool HitsGlass(Vector2 screen)
    {
        float depth = cam.WorldToScreenPoint(glass.bounds.center).z;
        Vector3 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
        if (!glass.bounds.Contains(new Vector3(world.x, world.y, glass.bounds.center.z))) return false;
        var events = UnityEngine.EventSystems.EventSystem.current;
        if (events == null) return true;
        uiHits.Clear();
        events.RaycastAll(new UnityEngine.EventSystems.PointerEventData(events) { position = screen }, uiHits);
        foreach (var hit in uiHits)
            if (hit.gameObject.GetComponentInParent<UnityEngine.UI.Selectable>() != null) return false;
        return true;
    }

    IEnumerator Visit()
    {
        if (uncle == null)
        {
            uncle = new GameObject("Tea Uncle").AddComponent<SpriteRenderer>();
            uncle.sprite = Resources.Load<Sprite>("SkinAbilities/TeaUncle");
            uncle.sortingLayerID = glass.sortingLayerID;
            uncle.sortingOrder = glass.sortingOrder + 4;
        }
        uncle.gameObject.SetActive(true);
        float height = cam.orthographicSize * .67f;
        uncle.transform.localScale = Vector3.one * (height / uncle.sprite.bounds.size.y);
        float depth = cam.WorldToViewportPoint(glass.bounds.center).z;
        float margin = uncle.bounds.extents.x / (2f * cam.orthographicSize * cam.aspect) + .02f;
        Vector3 start = cam.ViewportToWorldPoint(new Vector3(-margin, .5f, depth));
        Vector3 end = cam.ViewportToWorldPoint(new Vector3(1f + margin, .5f, depth));
        uncle.transform.position = start;
        Sfx.Play("tea_uncle_laugh", .85f, .025f);

        // Keep each reward at the position of the enemy it replaces.
        var rewards = new List<(GameObject coin, Vector3 position, int count)>();
        var planes = GeometryUtility.CalculateFrustumPlanes(cam);
        foreach (var can in FindObjectsByType<Enemy>(UnityEngine.FindObjectsSortMode.InstanceID))
        {
            if (can.health <= 0 || !can.TryGetComponent<SpriteRenderer>(out var art) ||
                !GeometryUtility.TestPlanesAABB(planes, art.bounds)) continue;
            var stage = can;
            int count = 1;
            while ((stage.CompareTag("Enemy3") || stage.CompareTag("Enemy2")) &&
                   stage.NextModel != null && count < 4 && stage.NextModel.TryGetComponent<Enemy>(out var child))
            {
                count *= 2;
                stage = child;
            }
            if (!stage.CompareTag("Enemy1") || stage.NextModel == null) continue;
            rewards.Add((stage.NextModel, can.transform.position, count));
            var snack = new GameObject("Soda snack").AddComponent<SpriteRenderer>();
            snack.sprite = art.sprite;
            snack.sortingLayerID = art.sortingLayerID;
            snack.sortingOrder = art.sortingOrder;
            snack.transform.SetPositionAndRotation(art.transform.position, art.transform.rotation);
            snack.transform.localScale = art.transform.lossyScale;
            snacks.Add(snack);
            can.gameObject.SetActive(false);
            Destroy(can.gameObject);
        }
        for (float t = 0; t < TravelSeconds; t += Time.deltaTime)
        {
            uncle.transform.position = Vector3.Lerp(start, end, t / TravelSeconds);
            Vector3 mouth = uncle.bounds.center + Vector3.up * height * .30f;
            for (int i = snacks.Count - 1; i >= 0; i--)
            {
                var snack = snacks[i];
                if (snack.transform.position.x > mouth.x + uncle.bounds.extents.x) continue;
                snack.transform.position = Vector3.MoveTowards(snack.transform.position, mouth, height * 6f * Time.deltaTime);
                if ((snack.transform.position - mouth).sqrMagnitude < .01f)
                {
                    Destroy(snack.gameObject);
                    snacks.RemoveAt(i);
                }
            }
            yield return null;
        }
        EndVisit();
        foreach (var reward in rewards)
            for (int i = 0; i < reward.count; i++)
                Instantiate(reward.coin, reward.position, Quaternion.identity).SetActive(true);
    }

    void EndVisit()
    {
        foreach (var snack in snacks) if (snack != null) Destroy(snack.gameObject);
        snacks.Clear();
        if (uncle != null) uncle.gameObject.SetActive(false);
    }
    void OnDisable() { StopAllCoroutines(); EndVisit(); }
    void OnDestroy() { if (uncle != null) Destroy(uncle.gameObject); }
}