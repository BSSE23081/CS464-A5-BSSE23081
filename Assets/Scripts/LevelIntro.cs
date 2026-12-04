using System.Collections;
using UnityEngine;

// The first two seconds: the sun comes up to the level's own look and, a moment later, the door opens by itself.
// Two coroutines, so the level is playable while they run (a coroutine does not hold the frame), and
// "yield return null" allocates nothing. LevelLighting wrote the target intensity in Awake; every Awake runs before any Start.
public class LevelIntro : MonoBehaviour
{
    [SerializeField] Light sun;
    [SerializeField] float fadeSeconds = 1.5f;
    [SerializeField] DoorAnimator door;
    [SerializeField] float doorAtSeconds = 0.9f;

    void Start()
    {
        if (sun != null) StartCoroutine(Rise(sun.intensity));
        if (door != null) StartCoroutine(OpenDoor());
    }

    IEnumerator Rise(float target)
    {
        float t = 0f;
        while (t < fadeSeconds)
        {
            t += Time.deltaTime;
            sun.intensity = Mathf.SmoothStep(0f, target, t / fadeSeconds);   // eased at both ends
            yield return null;
        }
        sun.intensity = target;
    }

    IEnumerator OpenDoor()
    {
        yield return new WaitForSeconds(doorAtSeconds);
        door.SetOpen(true);    // the same method the E key calls, so script and door agree on what "open" means
    }
}
