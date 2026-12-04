using TMPro;
using Unity.Profiling;
using UnityEngine;

// Lecture 11's FrameStats: the Profiler's own numbers, on screen, in a build. Each line is a ProfilerRecorder reading a counter
// the Profiler already keeps. Measure in a DEVELOPMENT BUILD on the machine it will be marked on: the editor's overhead is in
// every number it prints, and "GC Allocated In Frame" exists only in the Editor and in Development Builds.
// A misspelt counter name reads 0 forever with no error, so the names below are spelt exactly.
//
// The text is a TextMeshPro label on its own overlay canvas, refreshed four times a second. (The first version drew it with
// OnGUI: IMGUI allocates a few hundred bytes on every call, twice a frame, so the overlay was the biggest allocator in the
// Profiler's own capture. A label that is only touched when it changes allocates nothing in between.)
public class FrameStats : MonoBehaviour
{
    [SerializeField] int batchesWarn = 100;
    [SerializeField] int gcWarn = 256;
    [SerializeField] KeyCode toggleKey = KeyCode.F3;

    ProfilerRecorder batches;
    ProfilerRecorder gcAlloc;
    TMP_Text label;
    float smoothMs = 16.7f;
    float nextTextAt;

    void Awake()
    {
        if (!Debug.isDebugBuild) { enabled = false; return; }    // the editor and Development Builds only

        GameObject canvasGo = new GameObject("FrameStatsCanvas");
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        GameObject textGo = new GameObject("Text");
        textGo.transform.SetParent(canvasGo.transform, false);
        label = textGo.AddComponent<TextMeshProUGUI>();
        label.fontSize = 18f;
        label.alignment = TextAlignmentOptions.Top;
        label.raycastTarget = false;
        RectTransform rt = label.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);     // top centre: the HUD owns both top corners
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -8f);
        rt.sizeDelta = new Vector2(520f, 90f);
    }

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
        if (label == null) return;

#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && kb.f3Key.wasPressedThisFrame) label.enabled = !label.enabled;
#else
        if (Input.GetKeyDown(toggleKey)) label.enabled = !label.enabled;
#endif

        if (Time.unscaledTime < nextTextAt) return;       // four labels a second: building a string allocates
        nextTextAt = Time.unscaledTime + 0.25f;
        long b = batches.LastValue;
        long g = gcAlloc.LastValue;
        label.text = $"{smoothMs:0.0} ms  ({1000f / Mathf.Max(smoothMs, 0.1f):0} fps)\n"
                   + $"batches  {b}{(b > batchesWarn ? "  <- high" : "")}\n"
                   + $"GC this frame  {g} B{(g > gcWarn ? "  <- high" : "")}";   // a few allocations, four times a second
    }
}
