# UnityGameJam — Project Guide for Claude

## Project Overview

Turn-based dice game. Architecture is modular and service-based using VContainer for DI, UniTask for async, and Addressables for asset loading. Pattern is MVCS (Model-View-Controller-Service) with a central async state machine driving game flow.

---

## Folder Map

```
Assets/
├── AddressableAssetsData/   — Addressables build config and asset group metadata
├── Art/                     — Sprites, textures, animations, visual assets
├── Audio/                   — Raw audio files (clips, banks)
├── Core/                    — Framework-level systems; no game logic here
├── Data/                    — ScriptableObject config assets (.asset files)
├── Features/                — Self-contained game features and UI screens
├── Scenes/                  — Unity scene files
├── Settings/                — Unity project settings (render pipeline, physics, etc.)
└── TextMesh Pro/            — TMP fonts and shader resources (auto-generated)
```

---

## Core/

Shared infrastructure. All systems are singletons registered in `GameScope.cs` (VContainer DI root, a `LifetimeScope`).

| Subfolder | Key Files | Status |
|---|---|---|
| `EntryPoint/` | `Bootstrap.cs` — injected MB; calls `stateMachine.Enter<InitState>()` on start. `GameScope.cs` — registers all services and states. | Done |
| `AudioManager/` | `AudioManager.cs` (MB, `[Inject]`), `AudioPlayer.cs` (MB, round-robin N sources), `AudioClipsHolder.cs` (SO), `AudioClipData.cs`, `AudioType.cs` (enum: Sfx/Music/Voice). Loads clips via Addressables on init; supports `PlaySound(name)` / `PlayMusic(name)` / `ChangeVolume(float, AudioType)`. | Done |
| `PopupManager/` | `PopupManager.cs` — loads prefabs via Addressables, caches handles, instantiates under `UIContainer.PopupCanvas`. `IPopupManager` interface (`ShowPopup<T>`, `HidePopup`, `OnShow`/`OnHide` events). `BasePopupView` / `BasePopupController<T>` base classes. `UIContainer.cs` (MB, `DontDestroyOnLoad`, holds Overlay/Popup/Modular canvases + EventSystem). `PopupsHolder.cs` (SO, maps `PopupType` → `AssetReference`). `UICanvases.prefab`. | Done |
| `SceneManagement/` | `ISceneManagementService` + sealed `SceneManagementService`. Wraps `SceneManager` and Addressables scene APIs. All async with `IProgress<float>` and `CancellationToken`. | Done |
| `StateMachine/` | `IStateMachine` (`Enter<TState>()`, `EnterWithPayload<TState,TPayload>()`). `GameStateMachine` resolves states via `IObjectResolver` (VContainer). `BaseState` and `BasePayloadState<T>` with `BeforeEnter`/`BeforeExit` async hooks. Interfaces: `IState`, `IPayloadState<T>`, `IExitableState`, `IPayload`. | Done |
| `AddressableService/` | `IAddressableService` + sealed `AddressableService`. Loads assets async (`AssetReference` or address string), caches handles to avoid duplicate loads. Supports `Release(key)`, `ReleaseScope(scope)`, `ReleaseAll()`. Scope tracks which assets belong to a feature/state so they can be freed together. | Done |

### GameScope.cs Registrations

```
SceneManagementService   → Singleton (ISceneManagementService)
AudioManager             → Singleton instance (MonoBehaviour)
GameStateMachine         → Singleton (IStateMachine)
PopupManager             → Singleton (IPopupManager)
MainMenuController       → Singleton
UIContainer              → instance
PopupsHolder             → instance
States: InitState, MainMenuState, MatchMakingState, PlayerRollState, EnemyRollState
```

---

## Data/

Runtime configuration as ScriptableObjects. No code here — only `.asset` and `.mixer` files.

| Subfolder | Purpose |
|---|---|
| `Audio/` | `AudioClipsHolder.asset` (clip configs + player configs) and `GameMixer.mixer` (Sfx/Music/Voice groups) |
| `Popups/` | `PopupsHolder.asset` — maps `PopupType` enum values to Addressable prefab references |

---

## Features/

One subfolder per feature. Each owns its scripts, prefabs, and feature-scoped ScriptableObjects.

### Game State Flow

```
InitState → (loads MainMenu scene) → MainMenuState → (New Game / Continue) →
MatchMakingState → (loads GameScene) → PlayerRollState ↔ EnemyRollState
```

`TurnPayload` (`IPayload`) carries `DiceFaceType[]` results between turn states.

### Features Table

| Subfolder | Key Files | Status |
|---|---|---|
| `GameStateMachine/` | `InitState` — loads progress (stub) + MainMenu scene, enters `MainMenuState`. `MainMenuState` — shows/hides main menu via `MainMenuController`, handles New Game / Continue / Exit. `MatchMakingState` — loads GameScene, enters `PlayerRollState`. `PlayerRollState` / `EnemyRollState` — stubs only. `TurnPayload` (IPayload). | Partial — turn states empty |
| `GameLogic/` | `MatchModel.cs` — plain C# model; tracks player/enemy HP and luck; fires events (`OnPlayerHealthChanged`, `OnEnemyHealthChanged`, `OnMatchEnd(bool playerWins)`, etc.). `MatchSettings.cs` (SO) — `MaxHealth`, `MaxLuck`, `DefaultHealth`, `DefaultLuck`, `DiceConfig`. `MatchController.cs` — currently empty skeleton. | Partial |
| `Dices/` | `Dice.cs` (MB) — physics dice; `ThrowDice(origin, force)` async; detects top face post-settle; fires `OnDiceRollFinished`. `DiceFace.cs` (MB) — one face; holds `DiceFaceType`, `FaceWeight`, sprite. `DiceFaceType.cs` (enum) — Unset/One–Six/Skull/Luck/Heart. `DiceConfig.cs` (SO) — 6 `DiceFaceConfig` entries with weights; Odin `[Button]` to auto-generate. `DiceFaceArtHolder.cs` (SO) — maps `DiceFaceType → Sprite`. Prefabs: `Dice.prefab`, `DiceFace.prefab`. | Done |
| `RollZone/` | `RollZoneManager.cs` (MB) — enables/disables zone colliders; counts items via `OnTriggerEnter`. `CylinderWallCollider.cs` (MB, `[ExecuteInEditMode]`) — procedural hollow-cylinder mesh collider; configurable radius/height/thickness/segments; Odin `[Button]` regenerates mesh. `Editor/CylinderWallColliderEditor.cs` — custom editor with regenerate button + mesh stats. | Done |
| `Popups/MainMenuPopup/` | `MainMenuView.cs` (MB, extends `BasePopupView`) — New Game / Continue / Settings / Credits / Exit buttons; `Configure(hasSavedGame, audioManager)`. `MainMenuController.cs` (extends `BasePopupController<MainMenuView>`) — shows popup via `IPopupManager`, routes events to state machine. Prefabs: `MainMenu.prefab`, `MainMenuButton.prefab`. | Done |

---

## Known Issues / TODOs

| Location | Issue |
|---|---|
| `MatchModel.cs:OnEnmeyLuckChanged` | Typo — should be `OnEnemyLuckChanged` |
| `MatchModel.cs:ChangeLuck()` | Incomplete — body is stubbed |
| `MatchController.cs` | Empty — match orchestration not implemented |
| `PlayerRollState.cs` / `EnemyRollState.cs` | Stubs — turn logic not implemented |
| `InitState.LoadPlayerProgress()` | Stub — save/load system not started |
| `CylinderWallCollider.cs` | Has both Odin `[Button]` and a separate `CylinderWallColliderEditor.cs` — redundant; pick one |
| `TurnPayload._throwResult` | Private field with no public accessor — consumers can't read results |

---

## Plugins

### UniTask
- **Package**: `com.cysharp.unitask` (GitHub — Cysharp/UniTask)
- **Namespace**: `Cysharp.Threading.Tasks`
- **Usage patterns**:
  - Return `async UniTask` / `async UniTask<T>` instead of `Task`
  - `await UniTask.Yield()` for single-frame yielding
  - `await UniTask.WhenAll(...)` for parallel async
  - `.Forget()` for fire-and-forget (suppress warning)
  - `.ToUniTask()` to convert `AsyncOperation` and Addressables handles
  - Full `CancellationToken` support throughout

### VContainer
- **Package**: `jp.hadashikick.vcontainer` v1.19.0 (GitHub — hadashiA/VContainer)
- **Namespaces**: `VContainer`, `VContainer.Unity`
- **Usage patterns**:
  - Extend `LifetimeScope` for DI scope configuration (`GameScope.cs`)
  - `builder.Register<ConcreteType>(Lifetime.Singleton).AsImplementedInterfaces()` — registers a type under its interfaces
  - `builder.RegisterInstance(monoBehaviour)` — registers an already-created MonoBehaviour instance
  - `[Inject]` attribute on constructors or methods for injection
  - All core services are singletons registered in `GameScope`
  - `IObjectResolver.Resolve<T>()` used by `GameStateMachine` to resolve states on demand

### Odin Inspector
- **Package**: Asset Store local install (`Sirenix.OdinInspector`)
- **Namespace**: `Sirenix.OdinInspector`
- **Status**: Installed and in use (`DiceConfig`, `CylinderWallCollider`, `MainMenuView`)
- **Key attributes in use**:
  - `[Button]` — clickable button in Inspector (e.g. regenerate mesh, generate face configs)
  - `[ValueDropdown]` — dropdown from a method result (e.g. audio clip name picker)
  - `[Title("Header")]` — section header label
  - `[LabelText]` — override field label
- **Other available attributes**:
  - `[ShowInInspector]` — show non-serialized fields/properties
  - `[FoldoutGroup("Name")]` / `[BoxGroup("Name")]` — organise Inspector layout
  - `[Required]` — shows warning if null
  - `[ListDrawerSettings]` — customises List/Array drawing

### DoTween
- **Package**: Asset Store local install (`DG.Tweening`)
- **Namespace**: `DG.Tweening`
- **Status**: Planned / to be installed — not yet in use
- **Key APIs**:
  - `transform.DOMove(target, duration)` / `.DOScale(...)` / `.DORotate(...)`
  - `DOTween.Sequence()` — chain multiple tweens
  - `.SetEase(Ease.OutBack)` — apply easing
  - `.SetLoops(n, LoopType.Yoyo)` — looping
  - `.OnComplete(() => { })` — completion callback
  - `.ToUniTask()` — await a tween via UniTask (requires UniTask.DOTween module)
  - Initialise once at startup: `DOTween.Init(recycleAllByDefault: true, useSafeMode: true)`
