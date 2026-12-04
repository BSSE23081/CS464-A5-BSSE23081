using UnityEngine;

// A pickup that reads, with arithmetic and no clip: a spin in degrees a SECOND (so 30 fps and 120 fps turn at the same speed),
// a bob that is a sine (it reverses on its own), and a phase so a row of pickups is not in step.
// Put it on the root of the pickup and point "visual" at the child that should turn and bob; the root's collider stays put.
public class PickupSpin : MonoBehaviour
{
    [SerializeField] float degreesPerSecond = 90f;
    [SerializeField] float bobHeight = 0.12f;
    [SerializeField] float bobSpeed = 1.5f;      // bobs per second
    [SerializeField] float bobPhase;             // radians; the builder gives each pickup in a level its own
    [SerializeField] Transform visual;

    Vector3 restingPosition;

    public float BobPhase { get => bobPhase; set => bobPhase = value; }

    void Awake()
    {
        if (visual == null) visual = transform;
        restingPosition = visual.localPosition;
    }

    void Update()
    {
        visual.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.Self);
        float bob = Mathf.Sin(Time.time * bobSpeed * 2f * Mathf.PI + bobPhase) * bobHeight;
        visual.localPosition = restingPosition + Vector3.up * bob;
    }
}
