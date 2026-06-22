# EchoVault — Week 4 FINAL BUILD
### Senior Game Developer Internship · YuvaIntern · June 2026

---

## QUICK START (5 steps)

1. Open **Unity Hub** → Add project from disk → select `EchoVault/`
2. Install and open with this version 2022.3.3f1 LTS
3. Unity 2022.3 LTS imports packages automatically (~3 min first time)
4. If URP prompt appears → **Accept + Reimport Materials**
5. Open `Assets/Scenes/Bootstrap.unity`
6. Press **▶ Play**

---

## CONTROLS

| Action | PC | Gamepad |
|---|---|---|
| Move | WASD | Left Stick |
| Crouch (hold) | Left Ctrl | B |
| Sprint (hold) | Left Shift | L3 |
| Echo Pulse | Q | LB |
| Interact | E | A |
| Pause | Escape | Start |

---

## WEEK 4 — BUGS FIXED

| # | Bug | Fix Applied |
|---|---|---|
| 1 | GameOver fired multiple times | `_goFired` flag guard |
| 2 | Time.timeScale never reset after game over | Reset to 1f in RestartLevel/StartGame |
| 3 | Circular dependency GameManager ↔ LevelManager | EventBus LoadLevelEvent decouples them |
| 4 | Stars lowered on level replay | Mathf.Max(new, previous) applied |
| 5 | Sprint active while crouching | Sprint blocked when `_crouchHeld` is true |
| 6 | Ledge vault CC re-enable race | CC re-enabled only after coroutine fully completes |
| 7 | Footstep timer wrong on state change | Timer reset based on current locomotion state |
| 8 | Camera null-ref on startup | Camera.main fallback in Awake |
| 9 | EchoPulse default LayerMask hit terrain | Explicit _revealMask (set in Inspector) |
| 10 | Echo HashSet cleared at end, caused double reveals | HashSet now cleared at START of each pulse |
| 11 | Echo upgrade Silent Pulse not applied to lure noise | Fixed: upgrade checked before EmitNoise |
| 12 | GuardAI static broadcast buffer race between instances | Changed to instance-level Collider[] |
| 13 | LOS chase timer used navUpdateRate not deltaTime | Now accumulates _navRate correctly |
| 14 | GuardAI kept chasing after GameOver | State update gated on Playing state check |
| 15 | CheckPoint multi-trigger from sub-colliders | `_activated` flag + CompareTag("Player") |
| 16 | HackPanel had no actual puzzle | Wire-trace HackMinigame fully implemented |
| 17 | InteractableObject no fallback without HackMinigame | TimedHack coroutine fallback added |

---

## PROJECT STRUCTURE (34 Scripts)

```
Assets/Scripts/
├── Core/          GameManager, UIManager, ServiceLocator, SaveDataManager, ScoreManager,
│                  AccessibilityManager, BootstrapInitializer
├── Player/        PlayerController, PlayerHealth, EchoPulse
├── AI/            GuardAIOptimized, GuardAI (legacy)
├── Audio/         AudioManager, AudioManagerOptimized, SFXPlayer
├── Level/         LevelManager, LevelConfig, CheckPoint, LevelExit
├── Items/         CollectibleItem, InteractableObject
├── UI/            HackMinigame
├── Optimization/  ObjectPool, NoiseJobSystem, LODController, RuntimeNavMeshBaker
├── Diagnostics/   PerformanceProfiler, BenchmarkComparison, EchoVaultMarkers
├── Patterns/      EventBus
├── Debug/         BugLogger, QAValidator
├── Setup/         SceneAutoBuilder  (Editor-only)
└── Utilities/     NoiseDebugVisualizer
```

---

## AUTO-BUILD PROTOTYPE SCENE (Editor)

1. Create empty scene, save as `Assets/Scenes/Level_01.unity`
2. Add empty GameObject → Add Component → `SceneAutoBuilder`
3. Right-click component → **Build Prototype Level**
4. Window → AI → Navigation → **Bake**
5. Assign guard waypoints, hook UI canvas refs, press Play

---

## QA VALIDATION

Add `QAValidator` component to any GameObject → Right-click → **Run All QA Checks**
Runs 13 automated scene checks and prints pass/fail to Console.

---

## GITHUB REPOSITORY

https://github.com/sreesrinivas/EscapeVault

Branch: `main` | Git LFS enabled for binary assets

---

*EchoVault · Week 4 Final · Srinivas · YuvaIntern · June 2026*
