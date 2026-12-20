# ArenaSurvivor2D

A 2D top-down space arena survivor built with **Unity 2022.3.62f1 LTS** and **C#**.

- **Play in browser (WebGL):** https://phuhaicm2005.itch.io/arenasurvior2d
- **Engine:** Unity `2022.3.62f1` LTS (2D)
- **Automated Tests:** 9/9 EditMode NUnit tests passing

![ArenaSurvivor2D Gameplay](Docs/media/gameplay.gif)

| Multi-Phase Boss Encounter | Roguelite Upgrade Selection |
| :---: | :---: |
| ![Final Boss Fight](Docs/media/boss_fight.png) | ![Upgrade Selection UI](Docs/media/upgrade_ui.png) |

---

## About the Project

I built **ArenaSurvivor2D** as a personal portfolio project to practice building a complete Unity 2D gameplay loop from scratch—not just making it work, but structuring the codebase cleanly, profiling performance bottlenecks, adding automated tests, and shipping a playable WebGL build.

### What's in the Game
- **2-Wave Run (~3.5 minutes):** Wave 1 (`75s`) → Mid-Boss → Wave 2 (`90s`) → 3-Phase Final Boss → Victory.
- **Wave Events:** Elite enemies (drop XP bursts) and 360° ambush swarms triggered at 35%, 60%, and 80% of each wave.
- **Multi-Phase Boss Fight:** Phase transitions change attack cadence, tint color, and attack patterns (Radial Burst, Offset Radial, Aimed Spread) with telegraph warnings before firing.
- **Upgrade System:** 8 `ScriptableObject`-based upgrades (Bullet Damage, Fire Rate, Extra Projectiles, Max Health, Move Speed, XP Magnet, Plasma Aura Damage, Plasma Aura Radius) with level caps, Reroll, and Skip.
- **Audio & Persistence:** `AudioMixer` volume sliders (Master / Music / SFX), screen shake, hit flash, and persistent save data for settings and run statistics.

---

## How the Codebase is Structured

```mermaid
flowchart TD
    Director["PracticeRunDirector"] --> Spawner["PracticeEnemySpawner"]
    Director --> Boss["PracticeFinalBossController"]
    Director --> FSM["PracticeGameStateController"]

    Spawner --> Pool["PracticeObjectPoolManager"]
    Boss --> Strategy["PracticeBossAttackExecutorBase"]
    Strategy --> Pool

    Pool --> Entities["Enemies / Bullets / XP Orbs / Damage Text"]
    Entities --> Registry["PracticeTargetRegistry"]
    Registry --> Shooter["PracticeShooterWithDamage"]

    Entities --> XP["PracticePlayerLevelSystem"]
    XP --> Upgrades["PracticeUpgradeChoiceUI"]
    Upgrades --> FSM

    FSM --> UI["HUD / Pause / Victory / GameOver"]
    FSM --> Audio["PracticeAudioManager"]
    FSM --> Save["PracticeSaveManager"]
```

### Main Technical Choices & Why I Used Them

- **Object Pooling (`PracticeObjectPoolManager`, `IPracticePoolable`):**
  Bullets, enemies, XP orbs, and floating damage text spawn and despawn constantly. Instead of calling `Instantiate`/`Destroy` every frame (which triggers GC spikes), everything is pooled by prefab key (`Dictionary<GameObject, Queue<PracticePooledObject>>`). Each pooled object caches its `IPracticePoolable[]` components once on creation and resets its own state on `OnTakenFromPool` / `OnReturnedToPool`.
- **O(1) Target Tracking (`PracticeTargetRegistry`):**
  Auto-targeting checks nearby enemies every shot. Rather than calling `FindObjectsOfType` or scanning arrays linearly to remove dead enemies, `PracticeTargetRegistry` pairs a `List` with a `Dictionary<PracticeEnemyHealth, int>` and removes entries with **Swap-and-Pop** in O(1). `PracticeNearestEnemyFinder` compares `sqrMagnitude` instead of `Vector2.Distance` to skip square roots.
- **Physics2D & Rendering Cleanup:**
  Player and enemy movement run in `FixedUpdate` via `Rigidbody2D.MovePosition` with `Physics2D.autoSyncTransforms = false`. XP orbs use a `Kinematic Rigidbody2D` so Unity doesn't treat moving orbs as static colliders. The Plasma Aura updates its `LineRenderer` using a cached `Vector3[]` buffer, and runtime-cloned materials are explicitly destroyed in `OnDestroy`.
- **Data-Driven Boss Patterns (`PracticeBossAttackExecutorBase` + `ScriptableObject`):**
  Boss phases and attack stats live in `ScriptableObject` assets. Attack behaviors extend the abstract `PracticeBossAttackExecutorBase` class, so adding a new attack pattern or tuning phase cooldowns doesn't require rewriting the boss controller.
- **Safe Save/Load (`PracticeSaveManager`):**
  - On Desktop, saves use an atomic flow: write `.tmp` → verify file → copy old `.json` to `.bak` → overwrite `.json` → delete `.tmp`. If the main `.json` gets corrupted, the loader falls back to `.bak`.
  - On WebGL, `File.WriteAllText` is not reliable across sessions, so WebGL builds store main + backup JSON strings in `PlayerPrefs` (IndexedDB).
  - High scores stay in RAM during active combat and only write to disk when a run finishes or exits.
- **Assembly Definitions (`.asmdef`):**
  Split into `ArenaSurvivor.Runtime`, `ArenaSurvivor.Editor` (`Editor` only), and `ArenaSurvivor.Tests.EditMode` (`Editor` only + `UNITY_INCLUDE_TESTS`) so editor tools and NUnit tests never get compiled into the WebGL build.

---

## Performance Notes & Profiler Findings

I ran a stress test across 100 to 1,000 active entities using `PracticeBenchmarkController` and checked the spikes in the **Unity Profiler**.

> **Environment:** Measured inside **Unity Editor `2022.3.62f1`** (includes EditorLoop & Scene View overhead) on Windows 11, Intel i5-13500HX, RTX 4050 Laptop, 16 GB RAM.

| Active Entities | Avg FPS | Avg Frame Time | Min FPS | GC Gen-0 | Editor RAM |
|---:|---:|---:|---:|---:|---:|
| 100 | 144.8 | 6.91 ms | 21.6 | 0 | 798.2 MB |
| 250 | 69.5 | 14.38 ms | 24.5 | 0 | 1198.8 MB |
| 500 | 20.9 | 47.94 ms | 0.2 | 0 | 1551.3 MB |
| 750 | 20.5 | 48.70 ms | 7.7 | 0 | 2226.7 MB |
| 1000 | 11.2 | 89.33 ms | 4.6 | 1 | 2812.4 MB |

**What I learned from profiling:**
- Object pooling and cached collections kept `GarbageCollector` at **`0.00 ms`** up to 750 entities.
- The real bottleneck at 500+ entities wasn't gameplay scripts or GC—it was **`UI.Rendering.UpdateBatches / WillRenderCanvases` (`7.24 ms` out of `14.30 ms` `PlayerLoop`, 311 batches)** from updating many floating damage texts and UI elements in the same canvas. Splitting dynamic world-space text into its own sub-canvas or switching to a non-UGUI mesh/sprite renderer would be the next step to push 500+ entities back above 60 FPS.

---

## EditMode Unit Tests

Run via **Window → General → Test Runner → EditMode → Run All** (9 tests, 0 warnings):

- `PracticeTargetRegistryTests` — duplicate guard, O(1) Swap-and-Pop dictionary index consistency, cleanup of destroyed targets.
- `PracticePlayerLevelSystemTests` — exact threshold level-up, multi-level-up XP carry-over & event order, ignoring `<= 0` XP.
- `PracticeSaveManagerTests` — JSON save/reload persistence, `.bak` fallback on corrupted JSON, RAM-to-disk Best Score flush.

---

## Folder Layout

```text
Assets/Practice/
├── Data/                   # ScriptableObjects (Upgrades, Enemy Types, Boss Phases/Attacks, Audio Library)
├── Prefabs/                # Audio, Enemies, Final Boss, Projectiles, XP Orbs, Floating Damage Text
├── Scenes/
│   ├── PracticeMainMenu.unity
│   └── Practice_CoreLoop.unity
└── Scripts/
    ├── ArenaSurvivor.Runtime.asmdef
    ├── IPracticeDamageable.cs
    ├── Audio/
    ├── Benchmark/
    ├── Combat/             # Player, Shooters, Bullets, Enemies, Boss AI, Aura
    ├── Controller/         # GameStateController, SceneLoader, FinalBossController, HealthBase
    ├── Core/               # HaiMonoBehaviour
    ├── Editor/             # ArenaSurvivor.Editor.asmdef, PracticeContentValidator, PracticeSaveEditorTools
    ├── Enum/
    ├── SaveSystem/
    ├── Score/
    ├── Survival/
    ├── Tests/EditMode/     # ArenaSurvivor.Tests.EditMode/ (.asmdef + 9 NUnit tests)
    ├── UI/
    ├── Upgrade/
    ├── Utilities/          # PracticeTargetRegistry, PracticeNearestEnemyFinder, Pooling/ (PracticeObjectPoolManager)
    ├── VFX/
    └── XPLevel/
```

---

## Controls & Running Locally

- **Move:** `WASD` or Arrow Keys
- **Aim & Shoot:** Automatic (prioritizes Bosses, then nearest enemy)
- **Pause:** `ESC`
- **Menus / Upgrades:** Mouse click

To run locally:
1. Open the repo in **Unity `2022.3.62f1` LTS**.
2. Load `Assets/Practice/Scenes/PracticeMainMenu.unity` and press **Play**.
3. Run tests from **Window → General → Test Runner → EditMode → Run All**.
