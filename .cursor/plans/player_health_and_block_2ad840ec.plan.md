---
name: Player health and block
overview: Add a player stats component that starts combat at 80/80 health and 0 block, spends block before health when taking damage, and can gain block.
todos:
  - id: player-stats
    content: Add PlayerStats with 80/80 health, block-first damage, and gain block
    status: completed
  - id: stats-label
    content: Show health and block on a top-left label that is not tied to energy or version
    status: completed
  - id: version-2-1
    content: Set version to 2.1.1 and verify combat start, block mitigation, and zero health
    status: completed
isProject: false
---

# Player health and block

`CardData.damageValue` and `blockValue` are stored and never applied. There is no player. Combat start today is [`DeckManager.Start`](Assets/Scripts/Cards/DeckManager.cs) calling `InitializeCombatDeck`. This story does not change card play; it only adds the player model.

## PlayerStats

Add [`Assets/Scripts/Cards/PlayerStats.cs`](Assets/Scripts/Cards/PlayerStats.cs) on the Canvas.

- Serialized max health is 80. `BeginCombat()` sets current health to that max and block to 0. `Start` calls `BeginCombat` once. Do not reset on `BeginPlayerTurn`, so a later turn does not heal the player or wipe block.
- `TakeDamage(int amount)` ignores `amount <= 0`. Block absorbs first: subtract `min(block, amount)` from block, then subtract the remainder from current health. Health does not go below 0. Block does not go below 0.
- `GainBlock(int amount)` ignores `amount <= 0` and otherwise adds to the current block.
- Expose current health, max health, and block as read-only properties.

## Visible stats

Add a TextMeshPro label on the Canvas, top-left, its own object. Not parented to the energy label (top-right) or the version label (bottom-right). It shows health and block, for example `80/80` and `Block 0`, and updates when combat starts, damage is taken, or block is gained. Raycast target stays off.

## Version

This is user story 2.1. Set `IncrementBuildNumber.UserStory` to `2.1` and the player version to `2.1.1`.

## Check

At combat start the label reads 80/80 and block 0. `GainBlock(5)` then `TakeDamage(8)` leaves block 0 and health 77. `TakeDamage(0)` and `GainBlock(0)` change nothing. Damage greater than health leaves health at 0.
