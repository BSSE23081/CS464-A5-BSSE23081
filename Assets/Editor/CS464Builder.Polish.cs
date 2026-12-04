using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Assignment 05: light, motion and the frame.
//   * the Door prefab: an Animator Controller (one bool "Open", four states), Door_Open and Door_Close clips with an ease and a
//     small overshoot, and one Animation Event in each clip;
//   * a look per level (LevelLighting), a lamp or two with a Range and a bake mode, light probes for the movers;
//   * a pooled sparkle (EffectPool), FrameStats, and the LevelIntro (sun rises, door opens);
//   * Batching Static on everything that never moves.
public static partial class CS464Builder
{
    const string AnimDir = "Assets/Animations";

    // The clip's numbers (Assignment 05, page 3).
    const float DoorSwing = 92f;
    const float DoorClipSeconds = 0.6f;      // 36 frames at 60 fps
    const float DoorBlend = 0.08f;
    const float DoorRange = 3f;
    const float DoorCloseDelay = 1.5f;

    static GameObject pDoor, pStats;
    static int coinCount, lampCount, realtimeShadowCount;
    static Transform tLights;

    static void PolishBegin()
    {
        coinCount = 0;
        lampCount = 0;
        realtimeShadowCount = 0;
        tLights = Group("Lights");
    }

    // ------------------------------------------------------------------ the door: clips, controller, prefab
    static void BuildDoor()
    {
        EnsureFolder("Assets", "Animations");

        AnimationClip open = MakeDoorClip("Door_Open",
            new[] { 0f, 0.15f, 0.30f, 0.38f, DoorClipSeconds },
            new[] { 0f, 68.7f, 94.3f, 96.9f, DoorSwing },
            0.02f, "door-open");
        // Door_Close is Door_Open with its keys reversed in time: it starts at the open angle, goes a touch further, and shuts.
        AnimationClip close = MakeDoorClip("Door_Close",
            new[] { 0f, DoorClipSeconds - 0.38f, DoorClipSeconds - 0.30f, DoorClipSeconds - 0.15f, DoorClipSeconds },
            new[] { DoorSwing, 96.9f, 94.3f, 68.7f, 0f },
            0.58f, "door-shut");

        AnimatorController ctrl = MakeDoorController(open, close);

        Material panelMat = M("DoorPanel", ColourUtil.Hsv(Palette.BaseHue, 0.30f, 0.55f));
        Material postMat = M("DoorPost", Palette.Button);

        GameObject go = new GameObject("Door");
        // Two posts and a hinge. The posts never move (static); the panel hangs on the Hinge, and the clips key the Hinge, not the root.
        Prim(PrimitiveType.Cube, "PostLeft", go.transform, new Vector3(-1.65f, 1.3f, 0f), new Vector3(0.3f, 2.6f, 0.4f), postMat, true);
        Prim(PrimitiveType.Cube, "PostRight", go.transform, new Vector3(1.65f, 1.3f, 0f), new Vector3(0.3f, 2.6f, 0.4f), postMat, true);
        Prim(PrimitiveType.Cube, "Lintel", go.transform, new Vector3(0f, 2.55f, 0f), new Vector3(3.6f, 0.2f, 0.4f), postMat, false);
        GameObject hinge = new GameObject("Hinge");
        hinge.transform.SetParent(go.transform, false);
        hinge.transform.localPosition = new Vector3(1.5f, 0f, 0f);
        // Positive yaw swings the free edge to +z, away from a player standing at -z.
        Prim(PrimitiveType.Cube, "Panel", hinge.transform, new Vector3(-1.5f, 1.1f, 0f), new Vector3(3f, 2.2f, 0.18f), panelMat, true);

        Animator an = go.AddComponent<Animator>();
        an.runtimeAnimatorController = ctrl;
        DoorAnimator da = go.AddComponent<DoorAnimator>();
        SetProp(da, "animator", an);
        SetProp(da, "range", DoorRange);
        SetProp(da, "closeDelay", DoorCloseDelay);

        AudioSource src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 1f;                                   // a door is somewhere: 3D
        src.rolloffMode = AudioRolloffMode.Logarithmic;
        src.minDistance = 1.5f;                                  // a door is a couple of metres wide
        src.maxDistance = 25f;
        src.dopplerLevel = 0f;
        src.outputAudioMixerGroup = gSfx;
        DoorClunk dc = go.AddComponent<DoorClunk>();
        SetProp(dc, "source", src);
        SetProp(dc, "latch", Clip("sfx_door_open"));
        SetProp(dc, "thud", Clip("sfx_door_shut"));

        pDoor = SavePrefab(go, "Door");

        // FrameStats lives on its own prefab, one in every level.
        GameObject st = new GameObject("Stats");
        st.AddComponent<FrameStats>();
        pStats = SavePrefab(st, "Stats");
    }

    static AnimationClip MakeDoorClip(string name, float[] times, float[] angles, float eventAt, string eventText)
    {
        string path = AnimDir + "/" + name + ".anim";
        AssetDatabase.DeleteAsset(path);
        AnimationClip clip = new AnimationClip { name = name, frameRate = 60f };

        Keyframe[] keys = new Keyframe[times.Length];
        for (int i = 0; i < keys.Length; i++) keys[i] = new Keyframe(times[i], angles[i]);
        AnimationCurve curve = new AnimationCurve(keys);
        for (int i = 0; i < curve.length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
            AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
        }
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Hinge", typeof(Transform), "localEulerAnglesRaw.y"), curve);

        // One Animation Event, at an exact moment, calling DoorClunk.Clunk(string) on the door's root.
        AnimationEvent ev = new AnimationEvent { time = eventAt, functionName = "Clunk", stringParameter = eventText };
        AnimationUtility.SetAnimationEvents(clip, new[] { ev });

        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    // Closed -> Opening -> Open -> Closing -> Closed. One bool decides the two branches; Has Exit Time only at a clip's end.
    static AnimatorController MakeDoorController(AnimationClip open, AnimationClip close)
    {
        string path = AnimDir + "/Door.controller";
        AssetDatabase.DeleteAsset(path);
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        ctrl.AddParameter("Open", AnimatorControllerParameterType.Bool);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        AnimatorState closed = sm.AddState("Closed");
        AnimatorState opening = sm.AddState("Opening");
        AnimatorState isOpen = sm.AddState("Open");
        AnimatorState closing = sm.AddState("Closing");
        opening.motion = open;
        closing.motion = close;
        sm.defaultState = closed;
        // Closed and Open hold the pose: with Write Defaults on, an empty state would snap the hinge back to its default.
        closed.writeDefaultValues = false;
        opening.writeDefaultValues = false;
        isOpen.writeDefaultValues = false;
        closing.writeDefaultValues = false;

        AnimatorStateTransition t = closed.AddTransition(opening);
        t.hasExitTime = false; t.hasFixedDuration = true; t.duration = DoorBlend;
        t.AddCondition(AnimatorConditionMode.If, 0f, "Open");

        t = opening.AddTransition(isOpen);
        t.hasExitTime = true; t.exitTime = 1f; t.hasFixedDuration = true; t.duration = 0f;

        t = isOpen.AddTransition(closing);
        t.hasExitTime = false; t.hasFixedDuration = true; t.duration = DoorBlend;
        t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Open");

        t = closing.AddTransition(closed);
        t.hasExitTime = true; t.exitTime = 1f; t.hasFixedDuration = true; t.duration = 0f;

        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    // ------------------------------------------------------------------ lamps, lighting, static flags
    // A lamp: Point light with a Range where the level wants you to look. mode: Realtime, Mixed or Baked.
    static Light Lamp(string name, Vector3 pos, string hex, float intensity, float range, LightmapBakeType mode, LightShadows shadows, bool flicker = false)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(tLights, false);
        go.transform.position = pos;
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        Color c;
        ColorUtility.TryParseHtmlString(hex, out c);
        l.color = c;
        l.intensity = intensity;
        l.range = range;
        l.lightmapBakeType = mode;
        l.shadows = shadows;
        if (flicker)
        {
            LightFlicker lf = go.AddComponent<LightFlicker>();
            SetProp(lf, "lamp", l);
        }
        if (mode != LightmapBakeType.Baked && shadows != LightShadows.None) realtimeShadowCount++;
        lampCount++;
        if (mode != LightmapBakeType.Realtime) ProbesAround(go, range);
        return l;
    }

    // Light probes: where a baked lamp must reach something that moves (the ball, the door, the coins), because only objects
    // marked Contribute GI are in a lightmap. A small grid under and around the lamp; the movers blend the probes around them.
    static void ProbesAround(GameObject lamp, float range)
    {
        GameObject go = new GameObject("Probes_" + lamp.name);
        go.transform.SetParent(tLights, false);
        go.transform.position = new Vector3(lamp.transform.position.x, 0f, lamp.transform.position.z);
        LightProbeGroup g = go.AddComponent<LightProbeGroup>();
        float r = range * 0.6f;
        float baseY = lamp.transform.position.y - 3.2f;   // the floor's top, give or take
        System.Collections.Generic.List<Vector3> pts = new System.Collections.Generic.List<Vector3>();
        for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++)
                for (int y = 0; y < 2; y++)
                    pts.Add(new Vector3(x * r, baseY + 0.8f + y * 1.6f, z * r));
        g.probePositions = pts.ToArray();
    }

    static void MarkStatic(GameObject go)
    {
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
    }

    static void MarkStaticTree(Transform root)
    {
        MarkStatic(root.gameObject);
        foreach (Transform c in root) MarkStaticTree(c);
    }

    // Everything under "Geometry" (floors and walls) and every strip of spikes never moves: Batching Static, one material per family.
    static void MarkLevelStatic()
    {
        MarkStaticTree(tGeo);
        foreach (Transform h in tHaz)
            if (h.name == "Spikes") MarkStaticTree(h);
    }

    // The scene's sun: rotation is the time of day, mode Realtime (a script changes it, and a Mixed sun would keep its baked bounce).
    static Light SunLight()
    {
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) return l;
        return null;
    }

    static void Campfire(float x, float z, float top = 0f)
    {
        Material fire = M("Campfire", ColourUtil.Hsv(24f, 0.80f, 0.95f), 1.4f);
        Material log = M("CampfireLog", ColourUtil.Hsv(Palette.BaseHue, 0.20f, 0.20f));
        GameObject c = new GameObject("Campfire");
        c.transform.SetParent(tMisc, false);
        c.transform.position = new Vector3(x, top, z);
        Prim(PrimitiveType.Cube, "Log", c.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.9f, 0.24f, 0.3f), log, false);
        Prim(PrimitiveType.Cube, "Log2", c.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.3f, 0.24f, 0.9f), log, false);
        Prim(PrimitiveType.Sphere, "Flame", c.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.45f, 0.7f, 0.45f), fire, false);
        Lamp("Campfire lamp", new Vector3(x, top + 1.3f, z), "#FF9A4A", 3.2f, 9f, LightmapBakeType.Realtime, LightShadows.Soft, true);
    }

    // Called from Finish() for every level: the look, the door, the intro, the pool and FrameStats.
    static void PolishScene(string sceneName)
    {
        int index = int.Parse(sceneName.Substring(sceneName.Length - 2));
        LevelLook look = LevelLighting.Defaults()[index];
        Light sun = SunLight();
        Camera cam = Object.FindFirstObjectByType<Camera>();

        // The sun: Realtime, soft shadows, rotated to the level's time of day.
        Vector3[] sunRotation = { Vector3.zero, new Vector3(38f, -50f, 0f), new Vector3(14f, -112f, 0f), new Vector3(52f, 28f, 0f), new Vector3(74f, 12f, 0f), new Vector3(46f, 200f, 0f) };
        if (sun != null)
        {
            sun.name = "Sun";
            sun.transform.rotation = Quaternion.Euler(sunRotation[index]);
            sun.lightmapBakeType = LightmapBakeType.Realtime;
            sun.shadows = LightShadows.Soft;
            realtimeShadowCount++;
        }
        LevelLighting.Apply(look, sun, cam);          // the same call the script makes in Awake: the Scene view matches Play

        // The look and the intro, on one object.
        GameObject lookGo = new GameObject("LevelLook", typeof(LevelLighting), typeof(LevelIntro));
        SetProp(lookGo.GetComponent<LevelLighting>(), "sun", sun);
        SetProp(lookGo.GetComponent<LevelLighting>(), "sky", cam);

        // The door, a few metres in front of the player's start, with the player's Transform to measure range from.
        Vector2[] doorOffset = { Vector2.zero, new Vector2(0f, 3.5f), new Vector2(0f, 2.5f), new Vector2(0f, 3.5f), new Vector2(0f, 3f), new Vector2(0f, 4f) };
        Vector3 dp = startT.position + new Vector3(doorOffset[index].x, -0.6f, doorOffset[index].y);
        GameObject door = Inst(pDoor, null, dp);
        SetProp(door.GetComponent<DoorAnimator>(), "player", playerGo.transform);
        Rec(door.GetComponent<DoorAnimator>());
        Rec(door.GetComponent<DoorClunk>());

        LevelIntro intro = lookGo.GetComponent<LevelIntro>();
        SetProp(intro, "sun", sun);
        SetProp(intro, "door", door.GetComponent<DoorAnimator>());

        // The pooled sparkle, made at Start.
        GameObject pool = new GameObject("EffectPool", typeof(EffectPool));
        SetProp(pool.GetComponent<EffectPool>(), "pickupPrefab", Prefab<ParticleSystem>("PickupBurst"));
        SetProp(pool.GetComponent<EffectPool>(), "powerUpPrefab", Prefab<ParticleSystem>("PowerUpBurst"));

        Inst(pStats, null, Vector3.zero);
        MarkLevelStatic();

        Debug.Log("CS464 A5 " + sceneName + ": " + look.mood + " | sun " + ColorUtility.ToHtmlStringRGB(look.sun) + " x" + look.intensity.ToString("0.00") +
                  " | ambient " + ColorUtility.ToHtmlStringRGB(look.ambient) + " | fog " + ColorUtility.ToHtmlStringRGB(look.fog) + " " + look.fogDensity.ToString("0.000") +
                  " | lamps " + lampCount + " | lights with realtime shadows " + realtimeShadowCount +
                  (look.fogDensity > 0f ? " | 90% fogged at " + (Mathf.Sqrt(Mathf.Log(10f)) / look.fogDensity).ToString("0") + " m" : ""));
    }

    // ------------------------------------------------------------------ menu commands
    // Baked and Mixed lamps need a bake: lightmaps for the Static geometry and probes for the movers. Realtime-only levels skip it.
    [MenuItem("CS464/A5/Bake Lighting for Levels 1, 2 and 4 (baked and mixed lamps)")]
    public static void BakeLevels()
    {
        if (!EditorUtility.DisplayDialog("CS464", "Bakes Level01, Level02 and Level04 (the ones with Baked or Mixed lamps). It uses quick settings (about a minute per level). Commit first.", "Bake", "Cancel")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string[] names = { "Level01", "Level02", "Level04" };
        for (int i = 0; i < names.Length; i++)
        {
            string p = SceneDir + "/" + names[i] + ".unity";
            EditorSceneManager.OpenScene(p);
            EditorUtility.DisplayProgressBar("CS464 bake", names[i], (float)i / names.Length);
            string lsPath = SceneDir + "/" + names[i] + "_Lighting.lighting";
            AssetDatabase.DeleteAsset(lsPath);
            LightingSettings ls = new LightingSettings();
            AssetDatabase.CreateAsset(ls, lsPath);      // the Lighting Settings asset sits beside the scene, so a clone bakes the same
            ls.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
            // Quick settings: these levels are a few flat slabs and one lamp, so a coarse lightmap looks the same and bakes in about a minute.
            ls.lightmapResolution = 8f;            // texels per unit (the default 40 is for detailed scenes)
            ls.lightmapMaxSize = 1024;
            ls.directSampleCount = 32;
            ls.indirectSampleCount = 64;
            ls.environmentSampleCount = 64;
            ls.maxBounces = 1;
            ls.bakedGI = true;
            ls.realtimeGI = false;
            ls.autoGenerate = false;
            Lightmapping.lightingSettings = ls;
            bool ok = Lightmapping.Bake();
            Debug.Log("CS464 A5: bake " + names[i] + (ok ? " done" : " FAILED"));
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }
        EditorUtility.ClearProgressBar();
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("CS464", "Baked. Commit the scenes, their lighting folders (Assets/Scenes/<Level>/) and ProjectSettings together.", "OK");
    }

    // The before/after switch for the Draw calls reading: turn Batching Static off, read Batches in the Rendering module (or FrameStats),
    // then turn it on and read again. Applies to the open scene.
    [MenuItem("CS464/A5/Batching Static OFF (open scene, for the 'before' reading)")]
    public static void BatchingOff() { SetBatching(false); }

    [MenuItem("CS464/A5/Batching Static ON (open scene)")]
    public static void BatchingOn() { SetBatching(true); }

    static void SetBatching(bool on)
    {
        int n = 0;
        foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            Transform t = r.transform;
            bool prop = false;
            for (Transform p = t; p != null; p = p.parent)
                if (p.name == "Geometry" || p.name == "Spikes") { prop = true; break; }
            if (!prop) continue;
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, on ? (StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI) : 0);
            n++;
        }
        Debug.Log("CS464 A5: Batching Static " + (on ? "ON" : "OFF") + " for " + n + " renderers in " + SceneManager.GetActiveScene().name + ". Save the scene.");
    }
}
