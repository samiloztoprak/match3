# Performance pass (November 2026)

The first Android performance pass before the Google Play release. All figures come from a Development Build on a **Xiaomi Redmi Note 10 Pro (M2101K6G, 1080×2400, Vulkan)** profiled with the Unity Profiler and `adb logcat`. Profiler figures include profiler overhead.

## Summary

| Metric | Before | After |
| --- | --- | --- |
| Frame time, median over a gameplay session | 33.3 ms (locked to 30 FPS) | **16.7 ms (60 FPS)** |
| Frames over the 16.7 ms target | GPU: 84% | **CPU 0%, GPU 0%** |
| Rendering, mean per frame | 15.4 ms | **11.0 ms** |
| GC.Collect, median / max | 4.7 / 7.6 ms | **1.5 / 3.1 ms** |
| GC allocations over the session | 87,268 | **31,216** |
| Move-availability check after a turn | 5.4 ms, 7,904 allocations, 0.5 MB | No longer among the top contributors |
| Remote collection bundle | 16.4 MB | **2.3 MB** |

## 1. Turn frame: the move-availability check

After every turn, `BoardController.PlayTurnAndCheckShuffle` calls `MoveLogic.HasAvailableMove`. It tried every swap on the board. For each one, `IsValidSwap` applied the swap and ran `MatchLogic.FindMatches` over the **whole board**, which allocates a `HashSet`, a `Queue` and a `List` per region. On a 9×10 board that is more than 150 full scans per turn.

![Turn frame before the fix](images/profiler_turn_frame_before.png)

**Fix (`Core/LogicLibrary.cs`).** The board is stable before a swap, so a new match must contain one of the two swapped cells. Every shape template (T, L, cross, square, lines of 3–5) contains a line of three or a 2×2 square. `IsValidSwap` now checks only the two swapped cells for a line of three or a 2×2 square of the same colour. The check creates no collections.

**Verification.** The level bot compared the old and new checks on every call across levels 1–100 (20 runs per level, about 2.6 million checks). Results were identical except for 12 calls where the board already held an unresolved match before the swap. The old check accepted any swap in that state; the new one accepts only real moves. `ShowHint` and the bot use the same function and get the same speed-up.

## 2. Frame rate: 30 FPS lock and GPU load

![Session before: frame time locked at 33.3 ms](images/profiler_session_before.png)

- No script set `Application.targetFrameRate`, so Android ran at its default of **30 FPS**. `Boot.cs` now sets it to **60**.
- The game was GPU-bound at full resolution. The URP asset (`Assets/Settings/UniversalRP.asset`) now uses **Render Scale 0.85**. HDR and MSAA were already off.

![Session after: 60 FPS, no frames over target](images/profiler_session_after.png)

## 3. Overdraw check

The URP Rendering Debugger overdraw view (**Window → Analysis → Rendering Debugger → Rendering → Overdraw Mode: Transparent**) shows the background at one layer, the board at 2–3 layers and pieces at about 4. No change was needed.

![Overdraw view of the game scene](images/overdraw_game.png)

> The overdraw view applies only to world-space sprites. UI canvas elements (top goal panel, bottom booster bar, mascot) are drawn in their real colours and do not show overdraw.

## 4. Startup and remote content

**Measurement.** Temporary `[BootTiming]` logs in `Boot.cs` and `LoadingScreen.cs` print the time since app start for each boot step (`adb logcat -s Unity`). The menu became active at **2.67 s** after the engine started, not counting the Unity splash screen. Real scene loading took about 0.3 s. The rest was the blocking collection catalog load (0.63 s), fades and the minimum loading-bar time.

**Loading screen.** `FadeDuration` 0.25 → 0.15 s, `MinShowTime` 0.6 → 0.3 s, `BarFillSpeed` 2.5 → 5. Expected saving is about 0.4 s. The new value has not been measured on device yet.

**Card textures.** Collection cards were compressed as ETC2 and the remote bundle was 16.4 MB. With ASTC as the Android texture format (Player Settings and Build Profile) and a 1024 max size for the card sprites, the bundle is **2.3 MB**.

**Catalog lessons.**

- A bundle changes its hash and file name when its content changes. Upload the new bundle and catalog to `firebase-hosting/public/addressables/Android`, then deploy.
- Do not delete old bundles from hosting while older app versions are installed. They still request their own bundle.
- **Only update catalogs manually** is now off, so the app downloads the newest remote catalog on start. After release, build content updates with **Build → Update a Previous Build** so local bundle hashes stay the same as in the shipped app.

## 5. Remaining work (after release)

- **Turn allocations.** `TurnResolver.Resolve`, called from `BoardController.Update` on swipe, still allocates 100–260 KB per turn. Pooling the resolver's lists, reusing the collections in `FindMatches` and removing per-command lambdas in `TurnPlayer.PlayCommands` should cut this several times over.
- **Unresolved match after shuffle.** Rarely, the board keeps a match that was never resolved. It is probably left after a shuffle.
- **Background collection catalog.** Load the catalog without blocking the menu (about 0.6 s).
- **Boot timing logs.** Remove the temporary `[BootTiming]` logs.
- **Splash screen.** Turn off the Unity splash screen if the licence allows it.
