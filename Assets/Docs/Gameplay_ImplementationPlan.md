# Match Flow — Implementation Plan

## Architecture Decisions

**`MatchController` is plain C#**, registered in `GameScope` as a Singleton. `GameSceneReferences` is a MonoBehaviour in GameScene holding serialized dice/transform refs. It is injected into `MatchMakingState` (registered via `RegisterComponentInHierarchy<GameSceneReferences>()` from the scene's child `LifetimeScope`, or passed explicitly after scene load). **No `FindObjectOfType` calls** — all references are resolved through injection or direct serialized links.

**`MatchModel` is created fresh per match** inside `MatchMakingState` (or restored from save data for Continue). It is not registered as a singleton in `GameScope`. All external access to `MatchModel` goes through `MatchController` — states and UI never touch the model directly.

**UI** lives on a `GameUI` canvas in GameScene via a `GameUIView` MonoBehaviour + `GameUIController` plain C# class registered in `GameScope` as a Singleton.

**All state machine state is stored in `MatchModel`** — no data threading through payloads between states. `TurnPayload` can remain for future use but won't be the primary channel.

**Lucky number display** is a 3D world-space object: `TextMeshPro` (3D text, not canvas) + child `PointLight` + child `ParticleSystem`. Reveal animation via UniTask-based lerp (DOTween not installed yet). Floats above the throw center point.

**Luck as a resource** — the winner of a round *loses* luck while the loser *gains* luck. This is an intentional rubber-banding mechanic: luck fuels skills and Bless/Curse modifiers, so winning makes future skill usage harder, forcing strategic decisions about when to spend luck.

---

## Constants

Define in `MatchConstants.cs` (`Features/GameLogic/Scripts/`):

```csharp
public static class MatchConstants
{
    // Lucky number range — 2 dice per side, faces 1–6, so possible sums are 2–12.
    // Unity Random.Range(int,int) is max-exclusive, so (Min, Max+1) gives [2,12].
    public const int LuckyNumberMin = 2;
    public const int LuckyNumberMax = 12;

    // Dice count per side
    public const int DicePerSide = 2;

    // Special face numeric values (used in roll sum calculation)
    public const int SkullFaceValue = 1;
    public const int HeartFaceValue = 6;
    public const int LuckFaceValue  = 4;

    // Outcome deltas
    public const int WinLuckCost       = -1;  // winner loses luck
    public const int LoseLuckGain      =  1;  // loser gains luck
    public const int LoseHpCost        = -1;  // loser loses HP
    public const int LuckyTieLuckGain  =  2;  // both gain luck on lucky tie
    public const int NormalTieHpCost   = -1;  // both lose HP on normal tie
    public const int NormalTieLuckGain =  1;  // both gain luck on normal tie

    // Special face immediate effects
    public const int SkullDamage       =  1;  // Skull deals 1 damage to the roller
    public const int HeartHeal         =  1;  // Heart heals 1 HP for the roller
    // Luck face: makes skills free this turn (no numeric constant needed — boolean flag)

    // Placeholder delays (ms)
    public const int EnemyConsiderDelayMs = 1200;
    public const int EnemySkillDelayMs    = 1000;
}
```

---

## State Machine Round Loop

```
MatchMakingState → EnemyRollState → PlayerRollState →
EnemySkillsState → PlayerSkillsState → RoundFinishState →
  ├─ [match over] → EndOfMatchState
  └─ [continue]  → EnemyRollState (new round)
```

New states needed (in addition to filling existing stubs):
- `EnemySkillsState` (new)
- `PlayerSkillsState` (new)
- `RoundFinishState` (new)
- `EndOfMatchState` (new)

---

## Files to Create

| File | Location | Purpose |
|---|---|---|
| `MatchConstants.cs` | `Features/GameLogic/Scripts/` | Static constants: lucky number range, face values, outcome deltas, delays |
| `GameSceneReferences.cs` | `Features/GameLogic/Scripts/` | MonoBehaviour; serialized dice + transform refs |
| `GameUIView.cs` | `Features/GameUI/Scripts/` | MonoBehaviour on GameUI canvas; button + text refs |
| `GameUIController.cs` | `Features/GameUI/Scripts/` | Plain C#; drives UI, exposes UniTask-awaitable actions |
| `PlayerDiceAction.cs` | `Features/GameUI/Scripts/` | `enum { Roll, Bless, Curse }` — player's pre-roll choice |
| `PlayerSkillChoice.cs` | `Features/GameUI/Scripts/` | Data class: selected skill index + type, or Compare (ends phase) |
| `LuckyNumberDisplay.cs` | `Features/LuckyNumber/Scripts/` | MonoBehaviour; 3D number reveal with light + particles |
| `EnemySkillsState.cs` | `Features/GameStateMachine/Scripts/` | Placeholder enemy commentary + skill decision |
| `PlayerSkillsState.cs` | `Features/GameStateMachine/Scripts/` | Up to 4 configurable skill buttons + Compare |
| `RoundFinishState.cs` | `Features/GameStateMachine/Scripts/` | Compare dice sums to lucky number, apply outcome |
| `EndOfMatchState.cs` | `Features/GameStateMachine/Scripts/` | Match-end hook, can start new match |
| `RoundOutcome.cs` | `Features/GameLogic/Scripts/` | Data class with full round result breakdown |
| `OutcomeType.cs` | `Features/GameLogic/Scripts/` | `enum { PlayerWin, EnemyWin, LuckyTie, NormalTie }` |
| `DiceModifier.cs` | `Features/GameLogic/Scripts/` | `enum { None, Bless, Curse }` |

---

## Files to Modify

### `MatchModel.cs`
- Fix typo: `OnEnmeyLuckChanged` → `OnEnemyLuckChanged`
- Add public read-only properties: `PlayerHealth`, `EnemyHealth`, `PlayerLuck`, `EnemyLuck`, `LuckyNumber`, `IsMatchOver`, `PlayerWon`
- Add: `SetLuckyNumber(int)`, `SetPlayerRollResult(DiceFaceType[])`, `SetEnemyRollResult(DiceFaceType[])`
- Add: `GetPlayerRollSum()`, `GetEnemyRollSum()` — maps `DiceFaceType.One–Six` to 1–6; `Skull` → `SkullFaceValue` (1), `Heart` → `HeartFaceValue` (6), `Luck` → `LuckFaceValue` (4)
- Add: `ApplySpecialFaceEffects(bool isPlayer, DiceFaceType[] results)` — for each face: Skull → deal `SkullDamage` to roller; Heart → heal `HeartHeal` to roller; Luck → set `SkillsFreeThisTurn` flag. Called immediately after roll results are set, before skills phase.
- Add: `bool SkillsFreeThisTurn` (reset each round)
- Add: `StartMatch(MatchSettings settings)` — fully resets all fields (HP, luck, roll results, lucky number, `IsMatchOver`, `SkillsFreeThisTurn`)
- Complete `ChangeLuck(bool player, int amount)` with `Math.Clamp` to `MaxLuck`

### `MatchController.cs`
- Inject: `IStateMachine`, `MatchSettings`
- Owns `MatchModel` — created in `StartNewMatch()`, or restored in `RestoreMatch(saveData)`
- Add `Bind(GameSceneReferences refs)` called at scene load
- Add `Unbind()` — clears all scene references, called when leaving GameScene (from `EndOfMatchState` or when returning to main menu)
- Methods:
  - `void StartNewMatch()` — creates new `MatchModel`, calls `StartMatch(matchSettings)`
  - `UniTask MoveEnemyDiceToHand()` — set Rigidbody kinematic, lerp dice to `EnemyHandTransform` (slight offset each)
  - `UniTask MovePlayerDiceToHand()` — same for player hand
  - `UniTask<DiceFaceType[]> ThrowEnemyDice()` — set Rigidbody non-kinematic, `ThrowDiceToward` both, `UniTask.WhenAll`, collect results
  - `UniTask<DiceFaceType[]> ThrowPlayerDice(DiceModifier modifier)` — same with modifier hook
  - `UniTask RevealLuckyNumber(int number)` — calls `LuckyNumberDisplay.Show(number)`
  - `void ApplyRoundOutcome(RoundOutcome outcome)` — calls MatchModel HP/luck methods
  - `void ApplySpecialFaces()` — calls `MatchModel.ApplySpecialFaceEffects` for both player and enemy roll results
  - `UniTask ShowEnemyComment()` — placeholder delay
  - Read-through accessors for UI: `PlayerHealth`, `EnemyHealth`, `PlayerLuck`, `EnemyLuck`, `LuckyNumber`, etc.

### `Dice.cs`
- Add `UniTask ThrowDiceToward(Vector3 targetPosition, float force)` — computes `direction = (target - position).normalized`, adds force, awaits settle
- Extract shared settle-and-detect logic to avoid duplication with existing `ThrowDice`

### `MatchMakingState.cs`
- Add injected deps: `MatchController`, `GameUIController`, `MatchSettings`, `GameSceneReferences` (from scene)
- After scene load: `matchController.Bind(refs)`, `gameUIController.Bind(refs.GameUIView)`
- For New Game: call `matchController.StartNewMatch()`
- For Continue: restore model from save data (stub for now)
- Enter `EnemyRollState`

### `GameScope.cs`
- Register: `MatchController` (Singleton), `GameUIController` (Singleton)
- **Do NOT register `MatchModel`** — it is owned and created by `MatchController`
- Register new states: `EnemySkillsState`, `PlayerSkillsState`, `RoundFinishState`, `EndOfMatchState`
- Add `[SerializeField] MatchSettings _matchSettings` → `RegisterInstance`

---

## Detailed State Logic

### `EnemyRollState`
```
1. await matchController.MoveEnemyDiceToHand()
2. luckyNumber = Random.Range(MatchConstants.LuckyNumberMin, MatchConstants.LuckyNumberMax + 1)
3. matchController.SetLuckyNumber(luckyNumber)
4. await matchController.RevealLuckyNumber(luckyNumber)   // 3D display
5. await UniTask.Delay(MatchConstants.EnemyConsiderDelayMs)  // enemy "considers buff" placeholder
6. results = await matchController.ThrowEnemyDice()
7. matchController.SetEnemyRollResult(results)
8. await stateMachine.Enter<PlayerRollState>()
```

### `PlayerRollState`
```
1. await matchController.MovePlayerDiceToHand()
2. action = await gameUIController.WaitForPlayerRollAction()
   - Shows: [Bless] [Curse] [Roll]
   - If Bless/Curse clicked → hide both, store DiceModifier, only [Roll] visible
3. results = await matchController.ThrowPlayerDice(modifier)
4. matchController.SetPlayerRollResult(results)
5. matchController.ApplySpecialFaces()   // Skull/Heart/Luck immediate effects for both sides
6. gameUIController.HideRollPanel()
7. await stateMachine.Enter<EnemySkillsState>()
```

### `EnemySkillsState`
Enemy acts first so the player can see the enemy's choice and react in their own skills phase.

```
1. await matchController.ShowEnemyComment()   // placeholder text/delay
2. await UniTask.Delay(MatchConstants.EnemySkillDelayMs)  // enemy skill decision placeholder
   // hook: OnEnemySkillDecided event
3. await stateMachine.Enter<PlayerSkillsState>()
```

### `PlayerSkillsState`
```
1. choice = await gameUIController.WaitForPlayerSkillChoice()
   - Shows up to 4 configurable skill buttons (source TBD — MatchSettings or separate SO)
   - [Compare] button always visible → ends this phase
2. // apply skill effect (placeholder)
   // hook: OnPlayerSkillUsed(choice)
3. gameUIController.HideSkillPanel()
4. await stateMachine.Enter<RoundFinishState>()
```

### `RoundFinishState`
```
1. playerSum  = matchController.GetPlayerRollSum()
2. enemySum   = matchController.GetEnemyRollSum()
3. luckyNum   = matchController.LuckyNumber
4. playerDist = Abs(playerSum - luckyNum)
5. enemyDist  = Abs(enemySum  - luckyNum)

Outcome rules (luck rubber-bands — winner loses luck, loser gains it):
  playerDist < enemyDist            → PlayerWin:  player -1 luck; enemy +1 luck, -1 HP
  enemyDist  < playerDist           → EnemyWin:   enemy -1 luck;  player -1 HP, +1 luck
  tie AND both sums == luckyNum     → LuckyTie:   player +2 luck; enemy +2 luck  (no damage)
  tie otherwise                     → NormalTie:  player -1 HP, +1 luck; enemy -1 HP, +1 luck

6. matchController.ApplyRoundOutcome(outcome)
7. OnRoundFinished?.Invoke(outcome)   // open hook
8. matchController.ResetRoundState()  // clear SkillsFreeThisTurn, roll results
9. if matchController.IsMatchOver → stateMachine.Enter<EndOfMatchState>()
   else                           → stateMachine.Enter<EnemyRollState>()
```

### `EndOfMatchState`
```
1. bool playerWon = matchController.PlayerWon
2. OnMatchEnded?.Invoke(playerWon)   // open hook
3. // show result, wait for input
4. // On "Play Again" → matchController.StartNewMatch() → stateMachine.Enter<MatchMakingState>()
5. // On "Main Menu"  → matchController.Unbind() → stateMachine.Enter<MainMenuState>()
```

---

## `RoundOutcome` — Data Class

```csharp
public class RoundOutcome
{
    public OutcomeType Type;        // PlayerWin, EnemyWin, LuckyTie, NormalTie
    public int PlayerSum;
    public int EnemySum;
    public int LuckyNumber;
    public int PlayerHpDelta;       // negative = damage
    public int EnemyHpDelta;
    public int PlayerLuckDelta;
    public int EnemyLuckDelta;
}
```

---

## Special Face Effects

Applied immediately after both sides have rolled (in `PlayerRollState` step 5), before the skills phase begins.

| Face | Numeric Value in Sum | Immediate Effect |
|---|---|---|
| `Skull` | 1 | Deals 1 damage to the roller's HP |
| `Heart` | 6 | Heals 1 HP for the roller |
| `Luck` | 4 | Sets `SkillsFreeThisTurn = true` (skills cost no luck this turn) |

Each die face is processed independently. If a player rolls `[Skull, Heart]`, they take 1 damage and heal 1 (net zero HP change), and their sum is `1 + 6 = 7`.

---

## `LuckyNumberDisplay` — 3D Visualization

> **⚠ Needs editor work** — requires manual prefab setup in Unity: TextMeshPro 3D component, child PointLight, child ParticleSystem. Cannot be fully scripted.

**GameObject setup:**
- `TextMeshPro` (3D text component, NOT UGUI) — large font, gold/white gradient material
- Child: `PointLight` — warm golden color, range ~3m
- Child: `ParticleSystem` — slow-drifting sparkles orbiting the text

**`Show(int number)` animation via UniTask:**
```
1. Set text to number string; activate GameObject
2. Scale 0 → 1.2 over 0.3s (overshoot) → settle to 1.0 over 0.1s  (manual lerp)
3. Light intensity 0 → target over same duration
4. Fire particle burst on reveal
5. Start continuous pulsing loop (sine wave on light intensity, 1.5s period)
```

**`Hide()`:** reverse scale + fade light, then deactivate.

---

## `GameUIView` Canvas Structure

```
GameUI (Canvas, Screen Space — Overlay)
├── RollPanel
│   ├── BlessButton
│   ├── CurseButton
│   └── RollButton
├── SkillPanel
│   ├── SkillButton[0..3]
│   └── CompareButton
└── StatsPanel
    ├── PlayerHealthText
    ├── PlayerLuckText
    ├── EnemyHealthText
    └── EnemyLuckText
```

`GameUIController.WaitForPlayerRollAction()` returns a `UniTaskCompletionSource<PlayerDiceAction>` resolved when any button is clicked.

`GameUIController.WaitForPlayerSkillChoice()` returns a `UniTaskCompletionSource<PlayerSkillChoice>` resolved on skill or Compare click.

---

## `GameSceneReferences` Fields

```csharp
[SerializeField] public Dice[] PlayerDice;          // 2 elements
[SerializeField] public Dice[] EnemyDice;           // 2 elements
[SerializeField] public Transform PlayerHandTransform;
[SerializeField] public Transform EnemyHandTransform;
[SerializeField] public Transform ThrowTarget;      // center of roll zone
[SerializeField] public LuckyNumberDisplay LuckyNumberDisplay;
[SerializeField] public GameUIView GameUIView;
[SerializeField] public RollZoneManager RollZoneManager;
```

---

## Round Outcome Rules (Summary)

Luck rubber-bands: the winner becomes weaker (loses luck), the loser gets stronger (gains luck). This forces strategic decisions about when to spend luck on skills and Bless/Curse.

| Condition | Player | Enemy |
|---|---|---|
| Player closer to lucky | -1 Luck | +1 Luck, -1 HP |
| Enemy closer to lucky | -1 HP, +1 Luck | -1 Luck |
| Tie, both hit lucky number | +2 Luck | +2 Luck |
| Tie, neither hits lucky number | -1 HP, +1 Luck | -1 HP, +1 Luck |

---

## Open Questions / Future Hooks

| Point | Current Plan | To Revisit |
|---|---|---|
| Player skill buttons source | 4 slots, source TBD | Likely a `PlayerSkillsConfig` SO or extend `MatchSettings` |
| Bless/Curse effect on dice | Stored as modifier, no effect yet | Implement with skill system |
| Enemy buff (EnemyRollState step 5) | Placeholder delay | Implement with enemy AI system |
| Enemy comment display | Placeholder delay | Add dialogue/speech bubble system later |
| `InitState.LoadPlayerProgress()` | Already a stub | Separate save system task |
| Save/restore mid-match | Not implemented | Restore should return to current round beginning with full model data |

---

## Implementation Order

1. `MatchConstants` + `RoundOutcome` + `OutcomeType` + `DiceModifier` + `PlayerDiceAction` + `PlayerSkillChoice` — pure data, no deps
2. `MatchModel` — fix + extend (depends on constants)
3. `Dice.cs` — add `ThrowDiceToward`
4. `GameSceneReferences` + `GameUIView` — dumb data containers
5. `GameUIController` — drives the view
6. `LuckyNumberDisplay` — independent visual component **⚠ needs editor work: prefab with TextMeshPro 3D + PointLight + ParticleSystem must be set up manually in Unity**
7. `MatchController` — wires everything together, owns `MatchModel`
8. `GameScope` — register all new types + `MatchSettings`
9. `MatchMakingState` — updated entry point
10. States in order: `EnemyRollState` → `PlayerRollState` → `EnemySkillsState` → `PlayerSkillsState` → `RoundFinishState` → `EndOfMatchState`
