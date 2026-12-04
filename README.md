# CS464 Assignment 05 · Saleh bint e Bilal · BSSE23081
**Video (90–180 s):** (https://drive.google.com/file/d/10zoZZgnDqw4dJAsd9yaPHPPrar-PUh0_/view?usp=sharing)
<p>
<img src="Docs/level-1.png" width="320" alt="Level 1 in its own light">
<img src="Docs/level-4.png" width="320" alt="Level 4 in its own light">
<img src="Docs/build-framestats.png" width="240" alt="FrameStats on the HUD of a build">
</p>

## The lights

| Level | Mood | Sun · intensity | Ambient | Fog · density | Lamps · range | Lamp mode | Why |
|---|---|---|---|---|---|---|---|
| Menu (0) | a room with the lights on | #FFFFFF · 0.60 | #4A5568 | none | — | — | The menu is a room with the lights on: a plain white sun at 0.60 and a grey-blue ambient, no fog and no lamp, so the buttons read clearly. |
| 1 | morning | #FFE9C8 · 1.10 | #6E86A8 | #9AA9BE · 0.000 | 1 · 6 m | Baked (soft baked shadow on the ledge) | Morning: a warm, bright sun (1.10, the brightest in the game) over a cool sky ambient, with no fog so the level reads clear. One Baked lamp lights the ledge with a soft baked shadow, cheap and steady. |
| 2 | late afternoon | #FFC178 · 0.95 | #5A6B8C | #C0B49E · 0.004 | 2 · 5 m, 4 m | Mixed (goal lamp soft shadows, checkpoint lamp none) | Late afternoon: a low orange sun at 14° with long shadows and a light haze (90% fogged at 379 m). Two Mixed lamps, the goal lamp with soft shadows and the checkpoint lamp with none, draw the eye to the goal and the checkpoint. |
| 3 | night, by the fire | #6F82A8 · 0.55 | #34406A | #0E131C · 0.010 | 1 · 9 m | Realtime (soft shadows, flickers with Perlin noise) | Night by the fire: a dim blue sun (0.55) and dark fog (90% at 152 m) so the fire is the only warm thing. The Realtime lamp has soft shadows and flickers with Perlin noise, so it is the one light that moves. |
| 4 | ice cavern | #BFE6FF · 0.70 | #46688A | #16324A · 0.020 | 1 · 7 m | Baked (soft baked shadow on the goal) | Ice cavern: a pale blue sun and a deep blue fog that closes in at 76 m, so the cavern feels cold and enclosed. A Baked lamp with a soft baked shadow marks the goal at no runtime cost. |
| 5 | the storm | #C8CFDC · 0.60 | #55606E | #3A4048 · 0.030 | 1 · 12 m | Realtime (no shadow, flickers faster) | The storm: a flat grey sun and thick grey fog (90% at 51 m) that hides the far end. The Realtime lamp has no shadow, to save a shadow caster, and flickers faster, like lightning, to add tension. |

- Sun: Directional, Realtime, soft shadows, rotated per level (x/y): L1 38°/−50°, L2 14°/−112°, L3 52°/28°, L4 74°/12°, L5 46°/200°.
- Ambient source is Color (Flat), set in code and in the scene. Camera background is the fog colour. Fog mode is Exponential Squared.
- 90% fogged at √ln10 / density ≈ 1.517 / density: L2 379 m, L3 152 m, L4 76 m, L5 51 m (L1 has no fog).
- Sun brightest ÷ dimmest is 1.10 ÷ 0.55 = 2.0 : 1. I kept it lower than the brief's example (3.9 : 1) because A4's floors are the dark value tier on purpose, so the player and pickups stand out in grayscale, and a 0.28 sun on them is close to black.
- Lights with realtime shadows per level: L1 = 1 (sun), L2 = 2, L3 = 2, L4 = 1, L5 = 1 (all ≤ 3).
- Baked lamps (L1, L4) and Mixed lamps (L2) have a Light Probe Group so the ball, the door and the coins are lit by the bake. Realtime lamps need none.
- Floors, walls and spike strips are Batching Static and Contribute GI. Everything that moves (player, guards, sweepers, crushers, door panel, pickups) is not.

## The door

| | Value | Why |
|---|---|---|
| Clips · swing | Door_Open, Door_Close (keys reversed in time) · 0.6 s (36 frames at 60 fps) · 92°, keyed on the `Hinge` child | Two clips instead of one played backwards, so each direction has its own keys and its own overshoot. 0.6 s is quick enough not to hold the player up, and 92° leaves a clear gap for the ball. |
| The curve | An ease with a small overshoot. Door_Open: 0 → 0°, 0.15 s → 68.7°, 0.30 s → 94.3°, 0.38 s → 96.9° (peak, 4.9° past 92), 0.60 s → 92°. Door_Close mirrors it: 92° → 96.9° (0.22 s) → 94.3° (0.30 s) → 68.7° (0.45 s) → 0° (0.60 s) | A straight lerp feels mechanical. A fast ease with a 4.9° overshoot past 92° that settles back gives the door weight, like a real hinge, and Door_Close mirrors it so the shut feels the same. |
| Close delay · range | 1.5 s · 3 m | 1.5 s gives the player time to get through before it shuts. 3 m means the door only reacts when the ball is really near, so it does not open or close for no reason. |
| Blend · exit time | 0.08 s on Closed→Opening and Open→Closing · Has Exit Time only on Opening→Open and Closing→Closed (at 1.0, blend 0) | A short 0.08 s blend keeps the Closed to Opening switch from snapping without hiding the press of E. Exit time is only on Opening to Open and Closing to Closed, so the door never waits to react and still finishes its swing. |
| Animation Events | Door_Open 0.02 s `door-open` (latch click) · Door_Close 0.58 s `door-shut` (thud). Both call `DoorClunk.Clunk(string)` | Both events sit at the moment of the action: the latch click at 0.02 s as the door starts to move, and the thud at 0.58 s as it meets the frame. Sound stays tied to the motion even if the clip is retimed. |

- Controller `Door.controller`: one bool `Open`; states Closed, Opening, Open, Closing. `Animator.StringToHash("Open")` is cached once in a static readonly int, and `SetOpen(bool)` is the only writer.
- Write Defaults is off on all four states, so the empty Closed / Open states hold the hinge's pose instead of snapping it back.
- Door sound is 3D (Spatial Blend 1), logarithmic, Min 1.5 m, Max 25 m, on the SFX mixer group.

## The pickup

| Spin · bob | Phase across a row | Pooled | Why |
|---|---|---|---|
| Coins 90° a second (one turn every 4.0 s) · 0.12 m at 1.5 bobs a second. Power-ups 120° a second · 0.15 m at 1.2 bobs a second | bobPhase = coin index × 1.1 rad (0, 1.1, 2.2 …) per level | The pickup sparkle is pooled: 12 pickup bursts and 4 power-up bursts prewarmed at Start. Coins and power-ups are switched off when collected, not destroyed | Spin and bob are cheap maths in `Update`, so no clip or Animator is needed for a looping motion. A phase of 1.1 rad per coin puts a row out of step so it ripples instead of moving as a block. The sparkle is the only thing that comes and goes, so it is pooled: 12 bursts are prewarmed at Start and just moved, which avoids an `Instantiate` per coin. |

`PickupSpin` is five lines in `Update`, with no clip and no Animator.

## The first two seconds

`LevelIntro`: the sun rises 0 → level intensity over 1.5 s with `Mathf.SmoothStep` (coroutine started in Start), and the door opens at 0.9 s through `SetOpen(true)`. The player can move the whole time.

## The frame, in a development build

Target: 30 fps = 33.3 ms. The average of about 21 ms meets it, and 47 of 823 frames (before) and 50 of 776 frames (after) went over it. Measured in a Development Build, not the editor, with Profile Analyzer (Compare: Left = before, 823 frames; Right = after, 776 frames).

| Reading | Before | After | Cause |
|---|---|---|---|
| Average frame | 21.59 ms (median 20.06 ms) | 21.24 ms (median 20.07 ms) | The typical frame did not change. The frame is mostly `WaitForLastPresentation`, i.e. waiting for the display, and my scripts take well under 1 ms of it. |
| Worst frame | 62.91 ms (frame 742) | 42.38 ms (frame 2) | Before: the frame came right after an 87,254 B allocation spike (frame 740). After: the first frames of the capture, with no allocation spike near it. |
| Batches | [n, Batching Static OFF] | [n, Batching Static ON] | [read `batches` from FrameStats in a build with Batching Static OFF, then ON] |
| GC Allocated | 172.3 KB total, 214 B mean per frame | 110.3 KB total, 145 B mean per frame | Median frame allocates 0 B in both. The per-frame allocation from the old `OnGUI` overlay is gone. Most of what is left is TextMeshPro text rebuilds (`TMP Parse Text`: 117.8 KB before, 58.5 KB after). `Coin.OnTriggerEnter` accounts for 27.6 KB and 27.2 KB over the 8 pickups in both captures, so the pool is not what this row shows. |

How I took the readings: Profile Analyzer Compare on two captures of the same level in a Development Build. The Batches row still needs its two readings from `batches` in FrameStats (CS464 > A5 > Batching Static OFF / ON). The `Use Pool` tick on the `EffectPool` object was not changed between these two captures, so the GC row does not show the pool. The HUD timer builds one short string when the displayed second changes, so a frame that changes the second still shows a few bytes.

## Answers

1. **Which mode my sun and one lamp use, and what that costs me:** The sun is Directional, Realtime, with soft shadows on every level. The level 3 fire lamp is Realtime too, with soft shadows and a Perlin flicker. Realtime means the shadow maps are re-rendered every frame and the lights are shaded live, so it costs CPU, GPU and fill rate. That is why I keep realtime shadow casters to two or fewer per level and bake the other lamps.
2. **What my Animator Controller's parameter does, and why the swing is not in the script:** The bool `Open` drives the transitions: true sends the door through Opening to Open, false sends it through Closing to Closed. The script only calls `SetOpen(bool)`. The swing lives in the clips, so the curve, overshoot, timing and sound events can be retuned in the Animation window without recompiling, and the Animator handles blending and finishing the swing.
3. **What allocated in my Update, and what the fix was:** The biggest allocator was the FrameStats overlay. It was drawn with `OnGUI`, which allocates a few hundred bytes per call, about 450 B each, twice a frame, so roughly 818 B every frame in the capture. The fix was a TextMeshPro label that is only rewritten four times a second. The other allocator was an `Instantiate` per coin sparkle, which the pool replaced.
4. **My worst frame before the fix: what it was, what caused it, what it became:** Before, frame 742 took 62.9 ms, about four 60 fps frames. It came two frames after an 87,254 B allocation spike and allocated 23,556 B itself; most of the capture's garbage is TextMeshPro text rebuilds. After, the worst frame is 42.4 ms, frame 2, a start-up frame. An 86,812 B spike still happens at frame 686, but that frame took only 16.0 ms, so nothing after start-up went above 38.1 ms.
5. **What I cut, and why (Part D):** I left out a post-processing Volume per level (bloom, vignette, colour grading). The look already comes from the sun colour, ambient and fog, and a full-screen effect adds GPU cost to every pixel on every frame, which would eat the frame budget I was trying to protect. The levels are readable without it, so I spent the time on the door and the measurements.

## Credits

- Everything in `Assets/Audio` (the A4 sounds, plus `sfx_door_open.wav` and `sfx_door_shut.wav`) · synthesised by `Assets/Tools/gen_audio.py` · this repo · CC0
- Scripts follow Lecture 11's scripts (LevelLighting, LevelIntro, LightFlicker, DoorAnimator, DoorClunk, PickupSpin, FrameStats); `EffectPool` is an adaptation of the lecture's pool for the pickup sparkle.