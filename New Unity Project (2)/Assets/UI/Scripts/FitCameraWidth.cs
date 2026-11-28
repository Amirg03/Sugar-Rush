using UnityEngine;

// The game was designed for a 9:16 screen. On taller phones (19.5:9, 20:9 ...) a normal camera
// keeps the height and cuts the sides, so the game looks zoomed in and the doogh can leave the screen.
// This keeps the full width visible and adds the extra space at the top (the bottom stays where it was).
[DefaultExecutionOrder(-1000)]
[RequireComponent(typeof(Camera))]
public class FitCameraWidth : MonoBehaviour
{
    public float designAspect = 9f / 16f;
    Camera cam;
    float baseSize, baseY, lastAspect;

    void Awake()
    {
        cam = GetComponent<Camera>();
        baseSize = cam.orthographicSize;
        baseY = transform.position.y;
        Fit();
    }

    void LateUpdate() { Fit(); }

    void Fit()
    {
        float aspect = cam.aspect;
        if (!cam.orthographic || aspect <= 0f || Mathf.Approximately(aspect, lastAspect)) return;
        lastAspect = aspect;
        float newSize = baseSize * Mathf.Max(1f, designAspect / aspect);
        Vector3 p = transform.position;
        p.y = baseY + newSize - baseSize;
        transform.position = p;
        cam.orthographicSize = newSize;
    }
}
