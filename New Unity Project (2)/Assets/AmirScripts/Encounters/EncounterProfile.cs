using UnityEngine;

public enum EncounterRole { Light = 0, Medium = 1, Heavy = 2 }

// Optional. Put this on an enemy prefab to tell the encounter director how to treat it.
// The three current enemies do not need it: EnemyKinds falls back to their tags
// (Enemy1 = Light, Enemy2 = Medium, Enemy3 = Heavy) and reads the physics from the prefab.
// A future enemy needs this component (plus its own tag handling in Enemy.cs) to be used.
[DisallowMultipleComponent]
public class EncounterProfile : MonoBehaviour
{
    [Tooltip("Which formation slots this enemy can fill.")]
    public EncounterRole role = EncounterRole.Medium;

    [Tooltip("Threat of this body alone. Children it leaves on death are added automatically.")]
    [Min(0f)] public float selfThreat = 1.5f;

    [Tooltip("Floor-bounce apex as a share of the floor-to-camera-top height. Negative = derive from the prefab.")]
    public float apexShare = -1f;

    [Tooltip("Horizontal speed kept after hitting a side wall (0..1). Negative = derive from the prefab.")]
    public float wallRestitution = -1f;

    [Tooltip("Random sideways kick after a floor bounce, as a share of the upward bounce speed. Negative = global default.")]
    public float kickShare = -1f;
}
