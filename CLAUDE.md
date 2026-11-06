# UnityGameJam — Project Guide for Claude

## Project Overview

Unity game jam project. Architecture is modular and service-based using VContainer for DI, UniTask for async, and Addressables for asset loading.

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

Shared infrastructure. All systems here are registered as singletons in `CoreScope.cs` (VContainer DI root).

| Subfolder | Purpose |
|---|---|
| `EntryPoint/` | App bootstrap (`Bootstrap.cs` loads MainMenu on start) and DI composition root (`CoreScope.cs`) |
| `AudioManager/` | Full audio system: Addressable clip loading, AudioSource pooling per type (Sfx/Music/Voice), mixer routing |
| `PopupManager/` | Popup lifecycle management (skeleton); `UIContainer` holds Canvas layer refs; `PopupsHolder` SO config |
| `SceneManagement/` | `ISceneManagementService` + sealed impl; wraps `SceneManager` and Addressables scene APIs; UniTask async with progress + cancellation |
| `StateMachine/` | Generic async state machine; `GameStateMachine` (Dictionary-backed); `BaseState` and `BasePayloadState<T>` templates; full UniTask async enter/exit |
| `AddressableService/` | Reserved for Addressables wrapper service (currently empty) |

---

## Data/

Runtime configuration as ScriptableObjects. No code here — only `.asset` and `.mixer` files.

| Subfolder | Purpose |
|---|---|
| `Audio/` | `AudioClipsHolder.asset` (clip configs + player configs) and `GameMixer.mixer` (Sfx/Music/Voice groups) |
| `Popups/` | `PopupsHolder.asset` — maps `PopupType` enum values to Addressable prefab references |

---

## Features/

One subfolder per feature. Each feature owns its scripts, prefabs, and any feature-scoped ScriptableObjects.

| Subfolder | Purpose |
|---|---|
| `Popups/` | UI popup screens; `MainMenuPopup/` for main menu logic; `Prefabs/` holds Canvas prefabs (currently `MainMenu.prefab` placeholder) |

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
  - Extend `LifetimeScope` for DI scope configuration (`CoreScope.cs`)
  - `builder.Register<ConcreteType>(Lifetime.Singleton).AsImplementedInterfaces()` — registers a type under its interfaces
  - `builder.RegisterInstance(monoBehaviour)` — registers an already-created MonoBehaviour instance
  - `[Inject]` attribute on constructors or methods for injection
  - All core services are singletons registered in `CoreScope`

### Odin Inspector
- **Package**: Asset Store local install (`Sirenix.OdinInspector`)
- **Namespace**: `Sirenix.OdinInspector`
- **Status**: Planned / to be installed — not yet in manifest
- **Key attributes to use**:
  - `[ShowInInspector]` — show non-serialized fields/properties in Inspector
  - `[Button]` — adds a clickable button in the Inspector
  - `[FoldoutGroup("Name")]` / `[BoxGroup("Name")]` — organise Inspector layout
  - `[Required]` — marks a field as required (shows warning if null)
  - `[ListDrawerSettings]` — customises List/Array Inspector drawing
  - `[Title("Header")]` — adds a header label above a field

### DoTween
- **Package**: Asset Store local install (`DG.Tweening`)
- **Namespace**: `DG.Tweening`
- **Status**: Planned / to be installed — not yet in manifest
- **Key APIs**:
  - `transform.DOMove(target, duration)` / `.DOScale(...)` / `.DORotate(...)`
  - `DOTween.Sequence()` — chain multiple tweens
  - `.SetEase(Ease.OutBack)` — apply easing
  - `.SetLoops(n, LoopType.Yoyo)` — looping
  - `.OnComplete(() => { })` — completion callback
  - `.ToUniTask()` — await a tween via UniTask (requires UniTask.DOTween module)
  - Initialise once at startup: `DOTween.Init(recycleAllByDefault: true, useSafeMode: true)`
