using Unity.Profiling;
using UnityEngine;

// Lecture 11's FrameStats: the Profiler's own numbers, on screen, in a build. Each line is a ProfilerRecorder reading a counter
// the Profiler already keeps. Measure in a DEVELOPMENT BUILD on the machine it will be marked on: the editor's overhead is in
// every number it prints, and "GC Allocated In Frame" exists only in the Editor and in Development Builds.
// A misspelt counter name reads 0 forever with no error, so the names below are spelt exactly.
public class FrameStats : MonoBehaviour
{
    [SerializeField] int batchesWarn = 100;
    [SerializeField] int gcWarn = 256;
    [SerializeField] KeyCode toggleKey = KeyCode.F3;

    ProfilerRecorder batches;
    ProfilerRecorder gcAlloc;
    float smoothMs = 16.7f;
    float nextTextAt;
    string text = "";
    bool shown = true;

    void OnEnable()
    {
        batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
        gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
    }

    void OnDisable()
    {
        batches.Dispose();      // a recorder holds a native stream: started in OnEnable, disposed in OnDisable
        gcAlloc.Dispose();
    }

    void Update()
    {
        smoothMs += (Time.unscaledDeltaTime * 1000f - smoothMs) * 0.1f;   // about the last ten frames: a number that jitters is unreadable
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && kb.f3Key.wasPressedThisFrame) shown = !shown;
#else
        if (Input.GetKeyDown(toggleKey)) shown = !shown;
#endif
    }

    // Four labels a second, not every frame: building a string allocates, and an overlay that rebuilt it every call
    // would be the garbage it is there to catch. OnGUI runs at least twice a frame, so the string is built when due and reused.
    void OnGUI()
    {
        if (!shown || !Debug.isDebugBuild) return;     // the editor and Development Builds only
        if (Time.unscaledTime >= nextTextAt)
        {
            nextTextAt = Time.unscaledTime + 0.25f;
            text = $"{smoothMs:0.0} ms  ({1000f / Mathf.Max(smoothMs, 0.1f):0} fps)\n"
                 + $"batches      {batches.LastValue}{(batches.LastValue > batchesWarn ? "  <- high" : "")}\n"
                 + $"GC this frame  {gcAlloc.LastValue} B{(gcAlloc.LastValue > gcWarn ? "  <- high" : "")}";
        }
        GUI.Label(new Rect(12, 12, 320, 80), text);
    }
}
