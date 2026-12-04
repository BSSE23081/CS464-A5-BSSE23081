using UnityEngine;

// WHEN the door moves. HOW it moves (the swing, its ease and its overshoot) lives in the two clips, Door_Open and Door_Close.
// The Animator Controller has ONE parameter, the bool "Open", and this script is the only line that writes it.
public class DoorAnimator : MonoBehaviour
{
    static readonly int OpenId = Animator.StringToHash("Open");   // hashed once, not a string per call

    [SerializeField] Animator animator;
    [SerializeField] Transform player;
    [SerializeField] float range = 3f;
    [SerializeField] float closeDelay = 1.5f;
    [SerializeField] bool oneWay;

    float leftAt = -1f;
    public bool IsOpen { get; private set; }

    void Reset() { animator = GetComponent<Animator>(); }

    void Update()
    {
        if (player == null || animator == null) return;
        bool away = Vector3.SqrMagnitude(player.position - transform.position) > range * range;

        if (!IsOpen)
        {
            if (!away && PressedE()) SetOpen(true);
            return;
        }
        if (oneWay) return;
        if (!away) { leftAt = -1f; return; }            // still near: the close timer restarts
        if (leftAt < 0f) { leftAt = Time.time; return; }
        if (Time.time - leftAt >= closeDelay) SetOpen(false);
    }

    // Every way of opening the door calls this: the E key, a lever, the level intro.
    // Calling SetBool anywhere else would leave IsOpen false on an open door, and E would do nothing.
    public void SetOpen(bool value)
    {
        IsOpen = value;
        leftAt = -1f;
        animator.SetBool(OpenId, value);
    }

    static bool PressedE()
    {
        // Both input systems are handled, because a Unity 6 project may use either.
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        return kb != null && kb.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }
}
