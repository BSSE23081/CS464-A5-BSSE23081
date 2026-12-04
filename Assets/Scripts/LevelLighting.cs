using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// One look per level: the sun, the ambient light that fills the shadows, and the fog.
[System.Serializable]
public struct LevelLook
{
    public string mood;
    public Color sun;
    public float intensity;
    public Color ambient;
    public Color fog;
    public float fogDensity;

    public LevelLook(string mood, string sun, float intensity, string ambient, string fog, float fogDensity)
    {
        this.mood = mood;
        this.sun = Hex(sun);
        this.intensity = intensity;
        this.ambient = Hex(ambient);
        this.fog = Hex(fog);
        this.fogDensity = fogDensity;
    }

    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out Color c); return c; }
}

// Lecture 11's LevelLighting: ONE script writes the look, in Awake, from the row for the scene's build index.
// A level's light is a scene setting, so five levels can be five places while every other script stays identical.
// Row 0 is the menu (flat and bright, and the menu has no sun); rows 1 to 5 are Level01 to Level05; the last row is Credits.
public class LevelLighting : MonoBehaviour
{
    [SerializeField] Light sun;
    [SerializeField] Camera sky;   // the camera's background is the colour behind the fog
    [SerializeField] LevelLook[] looks = Defaults();

    // The numbers, with the reason for each in A5_FACTS_FOR_README.md. Change a row here (or in the Inspector) and press Play.
    public static LevelLook[] Defaults()
    {
        return new[]
        {
            new LevelLook("a room with the lights on", "#FFFFFF", 0.60f, "#4A5568", "#4A5568", 0.000f),   // 0 menu
            new LevelLook("morning",        "#FFE9C8", 1.10f, "#6E86A8", "#9AA9BE", 0.000f),               // 1
            new LevelLook("late afternoon", "#FFC178", 0.95f, "#5A6B8C", "#C0B49E", 0.004f),               // 2
            new LevelLook("night, by the fire", "#6F82A8", 0.55f, "#34406A", "#0E131C", 0.010f),           // 3
            new LevelLook("ice cavern",     "#BFE6FF", 0.70f, "#46688A", "#16324A", 0.020f),               // 4
            new LevelLook("the storm",      "#C8CFDC", 0.60f, "#55606E", "#3A4048", 0.030f),               // 5
            new LevelLook("credits",        "#FFFFFF", 0.60f, "#4A5568", "#4A5568", 0.000f),               // 6
        };
    }

    public static void Apply(LevelLook look, Light sun, Camera sky)
    {
        RenderSettings.ambientMode = AmbientMode.Flat;      // with Source = Skybox (the default) the ambient colour is ignored
        RenderSettings.ambientLight = look.ambient;
        RenderSettings.fog = look.fogDensity > 0f;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = look.fog;
        RenderSettings.fogDensity = look.fogDensity;
        if (sky != null)
        {
            sky.clearFlags = CameraClearFlags.SolidColor;
            sky.backgroundColor = look.fog;
        }
        if (sun == null) return;
        sun.color = look.sun;
        sun.intensity = look.intensity;
    }

    public LevelLook Current { get; private set; }

    void Awake()
    {
        int index = Mathf.Clamp(SceneManager.GetActiveScene().buildIndex, 0, looks.Length - 1);
        Current = looks[index];
        if (sky == null) sky = Camera.main;
        Apply(Current, sun, sky);
    }
}
