using System.Collections.Generic;
using UnityEngine;

// Make once, move after. The pickup sparkle used to be Instantiate'd (and Destroy'd) on every coin: a new GameObject and a new
// ParticleSystem each time, which is garbage, and the collection that cleans it up lands in whatever frame is unlucky.
// This pool makes a dozen at Start and only moves them after. Nothing is destroyed, so nothing is collected.
//
// "usePool" is the before/after switch for the README: untick it, read FrameStats in a development build while you collect coins,
// then tick it and read again.
public class EffectPool : MonoBehaviour
{
    public static EffectPool Instance { get; private set; }

    [SerializeField] ParticleSystem pickupPrefab;
    [SerializeField] ParticleSystem powerUpPrefab;
    [SerializeField] int prewarm = 12;
    [SerializeField] bool usePool = true;

    readonly Stack<ParticleSystem> freePickup = new Stack<ParticleSystem>();
    readonly Stack<ParticleSystem> freePower = new Stack<ParticleSystem>();
    readonly List<Active> active = new List<Active>(16);

    struct Active
    {
        public ParticleSystem system;
        public Stack<ParticleSystem> home;
    }

    void Awake()
    {
        Instance = this;
        if (!usePool) return;
        for (int i = 0; i < prewarm; i++) freePickup.Push(Make(pickupPrefab));
        for (int i = 0; i < prewarm / 3; i++) freePower.Push(Make(powerUpPrefab));
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    ParticleSystem Make(ParticleSystem prefab)
    {
        ParticleSystem ps = Instantiate(prefab, transform);
        var main = ps.main;                              // copy the module, then set it: modules are handles
        main.stopAction = ParticleSystemStopAction.Disable;
        main.playOnAwake = false;
        ps.gameObject.SetActive(false);
        return ps;
    }

    public static void PlayPickup(Vector3 position) { if (Instance != null) Instance.Play(Instance.pickupPrefab, Instance.freePickup, position); }
    public static void PlayPowerUp(Vector3 position) { if (Instance != null) Instance.Play(Instance.powerUpPrefab, Instance.freePower, position); }

    void Play(ParticleSystem prefab, Stack<ParticleSystem> free, Vector3 position)
    {
        if (prefab == null) return;
        if (!usePool)
        {
            Instantiate(prefab, position, Quaternion.identity);      // the "before": prefab has Stop Action = Destroy
            return;
        }
        ParticleSystem ps = free.Count > 0 ? free.Pop() : Make(prefab);   // grows only if more than the prewarm play at once
        ps.transform.position = position;
        ps.gameObject.SetActive(true);
        ps.Play();
        active.Add(new Active { system = ps, home = free });
    }

    // A pooled effect goes back on its stack when its last particle has died. A reverse loop, so removing is safe; no allocation.
    void Update()
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            Active a = active[i];
            if (a.system != null && a.system.IsAlive(true)) continue;
            if (a.system != null) { a.system.gameObject.SetActive(false); a.home.Push(a.system); }
            active.RemoveAt(i);
        }
    }
}
