# DeckbuilderVibe

Portrait roguelike deckbuilder prototype for Android. Unity 6000.6.5f1, URP 2D. Card data lives in ScriptableObjects. Touch input goes through EventSystem (`IPointer*` / `IDrag*`), not `OnMouse*`.

## Play

1. Open the project in **Unity 6000.6.5f1**.
2. Open `Assets/Scenes/SampleScene.unity`.
3. Set the Game view to a tall aspect. The canvas scaler reference is **1080 × 2400**.
4. Press Play.

Drag a card above 45% of the screen height to play it. The play spends its energy cost, deals `damageValue` to the enemy, and grants `blockValue` to the player. A drop below that line, or a card you cannot afford, returns to the fan. **End Turn** discards the hand, lets the enemy act, then draws the next hand.

Victory and defeat panels come from `GameManager`. Continue advances `EncounterManager`; if there is no next encounter, the scene reloads. Defeat reloads the scene.

Active Input Handling is **Input System Package**. The EventSystem uses `InputSystemUIInputModule`.

## Layout

| Path | Role |
| --- | --- |
| `Assets/Scripts/Cards/` | `CardData`, `CardUI`, hand, deck, energy, player, enemy, turns |
| `Assets/Scripts/Game/` | `GameManager`, `EncounterManager` |
| `Assets/Scripts/UI/` | Floating text, safe area, locale, build label |
| `Assets/Data/` | Card and enemy ScriptableObjects |
| `Assets/Prefabs/` | `CardUI`, `Enemy`, `FloatingText` |
| `Assets/Scenes/SampleScene.unity` | Build scene |
| `HANDOVER.md` | Longer notes. Some sections lag behind the combat loop above. |

Cards are created with **Create > Deckbuilder > Card Data**. Enemies use `EnemyData` (`id`, `displayName`, `maxHp`, `attackDamage`, `defendBlock`).

`HandManager` keeps a small `CardUI` pool. `DeckManager` shuffles the combat deck and recycles the discard pile when the draw pile is empty.

## Editor pointer

Canonical drag command while Play Mode is running. Coordinates are bottom-left.

```text
unity command --project-path "c:\Users\jorge\source\DeckbuilderVibe" editor_play
unity command --project-path "c:\Users\jorge\source\DeckbuilderVibe" simulate_playmode_pointer --x 540 --y 240 --action down
unity command --project-path "c:\Users\jorge\source\DeckbuilderVibe" simulate_playmode_pointer --x 540 --y 1600 --action move
unity command --project-path "c:\Users\jorge\source\DeckbuilderVibe" simulate_playmode_pointer --x 540 --y 1600 --action up
```

`simulate_pointer` in this project forwards to `simulate_playmode_pointer`. Call the canonical name.

## Clone

`Library/`, `Temp/`, `Logs/`, `UserSettings/`, and generated `.csproj` / `.sln` files are gitignored. Unity recreates them on open.
