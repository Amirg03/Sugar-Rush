using UnityEngine;

// Handles sugar cube contacts. Soda cans use the same floor bounce from Enemy.
[DefaultExecutionOrder(100)]
public class Enemy_Bounce : MonoBehaviour
{
    Rigidbody2D rb;
    Vector2 stepVelocity;
    BoxCollider2D box;
    EnemyFloorBounce floorBounce;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        box = GetComponent<BoxCollider2D>();
        floorBounce = new EnemyFloorBounce(rb);
    }

    void FixedUpdate()
    {
        stepVelocity = rb.velocity;
    }

    void OnTriggerEnter2D(Collider2D coll)
    {
        if (coll.CompareTag("LeftWall") || coll.CompareTag("RightWall") || coll.CompareTag("Ground"))
            box.enabled = true;
    }

    void OnCollisionEnter2D(Collision2D coll)
    {
        if (coll.gameObject.CompareTag("LeftWall") || coll.gameObject.CompareTag("RightWall"))
        {
            box.enabled = false;
            Vector2 normal = coll.GetContact(0).normal;
            if (Vector2.Dot(stepVelocity, normal) < 0f)
                stepVelocity = Vector2.Reflect(stepVelocity, normal);
            rb.velocity = stepVelocity;
        }

        if (coll.gameObject.CompareTag("Ground"))
        {
            box.enabled = false;
            if (TryFloorBounce(stepVelocity, coll.collider.bounds.max.y, 0f, out Vector2 velocity))
            {
                stepVelocity = velocity;
                rb.velocity = velocity;
            }
        }
    }

    internal bool TryFloorBounce(Vector2 incoming, float floorY, float lift, out Vector2 velocity)
    {
        return floorBounce.TryGetVelocity(incoming, box, floorY, lift, out velocity);
    }
}

internal sealed class EnemyFloorBounce
{
    const float MinHeightShare = 2f / 3f;
    const float MaxHeightShare = 5f / 6f;
    const float MinKickShare = 0.035f;
    const float MaxKickShare = 0.075f;
    const float WallPadding = 0.15f;

    readonly Rigidbody2D body;
    Camera playCamera;
    Collider2D leftWall;
    Collider2D rightWall;
    float lastBounceStep = float.NegativeInfinity;

    internal EnemyFloorBounce(Rigidbody2D body)
    {
        this.body = body;
    }

    internal bool TryGetVelocity(Vector2 incoming, BoxCollider2D box, float floorY, float lift, out Vector2 velocity)
    {
        velocity = incoming;
        // The contact callback and the bounds guard can see the same floor hit.
        if (lastBounceStep == Time.fixedTime) return false;

        if (playCamera == null) playCamera = Camera.main;
        if (playCamera == null || !playCamera.orthographic || box == null) return false;

        float cameraHalfHeight = playCamera.orthographicSize;
        float cameraY = playCamera.transform.position.y;
        float bottom = Mathf.Max(floorY, cameraY - cameraHalfHeight);
        float top = cameraY + cameraHalfHeight;
        if (top <= bottom) return false;

        Vector2 center = body.worldCenterOfMass;
        Vector2 scaledSize = Vector2.Scale(box.size, box.transform.lossyScale);
        float radius = 0.5f * scaledSize.magnitude;
        float apex = Mathf.Lerp(bottom, top, Random.Range(MinHeightShare, MaxHeightShare));
        // Reserve the rotating box's corner clearance when converting the target height to velocity.
        float rise = Mathf.Max(0f, apex - (center.y + lift + radius));
        float gravity = Mathf.Abs(Physics2D.gravity.y * body.gravityScale);
        if (rise <= 0f || gravity <= 0f) return false;

        velocity.y = Mathf.Sqrt(2f * gravity * rise);

        if (leftWall == null) leftWall = FindWall("LeftWall");
        if (rightWall == null) rightWall = FindWall("RightWall");
        float leftClearance = leftWall != null ? center.x - radius - leftWall.bounds.max.x : float.PositiveInfinity;
        float rightClearance = rightWall != null ? rightWall.bounds.min.x - (center.x + radius) : float.PositiveInfinity;
        float kick = Random.Range(MinKickShare, MaxKickShare) * velocity.y;

        // Near a wall, make sure the nudge helps the enemy leave the corner.
        if (leftClearance <= WallPadding || rightClearance <= WallPadding)
        {
            velocity.x = leftClearance <= rightClearance
                ? Mathf.Max(incoming.x, kick)
                : Mathf.Min(incoming.x, -kick);
        }
        else
        {
            velocity.x += Random.value < 0.5f ? -kick : kick;
        }

        lastBounceStep = Time.fixedTime;
        return true;
    }

    static Collider2D FindWall(string tag)
    {
        GameObject wall = GameObject.FindWithTag(tag);
        return wall != null ? wall.GetComponent<Collider2D>() : null;
    }
}
