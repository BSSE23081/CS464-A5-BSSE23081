using UnityEngine;

// A lamp that breathes: Perlin noise is smooth and repeatable, where Random.value would jitter.
// The seed comes from the position, so two fires in one level do not flicker together.
public class LightFlicker : MonoBehaviour
{
    [SerializeField] Light lamp;
    [SerializeField] float amplitude = 0.25f;
    [SerializeField] float speed = 6f;
    [SerializeField] float colourWobble = 0.06f;
    [SerializeField] Color warm = new Color(1f, 0.72f, 0.42f);

    float baseIntensity;
    Color baseColour;
    float seed;

    void Awake()
    {
        if (lamp == null) lamp = GetComponent<Light>();
        baseIntensity = lamp.intensity;
        baseColour = lamp.color;
        seed = transform.position.x * 1.37f + transform.position.z * 0.73f;
    }

    void Update()
    {
        float noise = Mathf.PerlinNoise(seed, Time.time * speed) * 2f - 1f;
        lamp.intensity = baseIntensity * (1f + noise * amplitude);
        lamp.color = Color.Lerp(baseColour, warm, Mathf.Abs(noise) * colourWobble);
    }
}
