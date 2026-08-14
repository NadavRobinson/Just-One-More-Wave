# 03 — Support Enemy (healer / buffer wizard)

## Goal

- Medium speed / medium HP
- Every few seconds: **heal** + **speed buff** nearby regular enemies
- **Does not** buff/heal bosses
- Visual: first Evil Wizard pack

## Art

`Assets/NewEnemies/EVil Wizard/`

| Use | File |
|-----|------|
| Idle / body | `Sprites/Idle.png` |
| Move | `Sprites/Move.png` |
| Attack (optional) | `Sprites/Attack.png` |
| Death (optional) | `Sprites/Death.png` |

Note: folder name is `EVil Wizard` (capital V).

## Script

`SupportEnemy.cs` on root (or same object with EnemyHealth)

---

## Part A — Sprite import

For each PNG in `EVil Wizard/Sprites`:

1. Select PNG in Project
2. Texture Type: Sprite (2D and UI)
3. Sprite Mode: **Multiple** if sheet, else Single
4. Filter Mode: **Point**
5. PPU: 32 or 64
6. Apply → Sprite Editor slice if needed

---

## Part B — Create prefab

1. Duplicate `SkeletonEnemy` or `GoblinRushEnemy` → rename **`SupportEnemy`**
2. Open Prefab mode
3. Root: Tag `Enemy`, Layer `Enemy`

### Stats

**Enemy Health**

| Field | Value |
|--------|--------|
| Max Health | `4`–`5` |
| Wave Gold Reward | `3` |

**Player Movement**

| Field | Value |
|--------|--------|
| Move Speed | `1.0`–`1.3` |
| Enable Vertical Wander | ❌ off |

**AttackRange → Enemy Attack**

| Field | Value |
|--------|--------|
| Damage | `6`–`8` (weaker melee; support is the threat) |
| Use Timed Attack | ✅ |

---

## Part C — Visual

1. Clear root Sprite Renderer / hide old knight-skeleton
2. Create child `Visual_Support`
3. Add Sprite Renderer → first Idle frame
4. Scale to match other enemies
5. Sorting Layer Enemy

Optional: Animator with Move/Idle later (not required for gameplay).

---

## Part D — Add SupportEnemy script

1. Root → Add Component → **Support Enemy**
2. Settings:

| Field | Value | Meaning |
|--------|--------|---------|
| Support Radius | `5` | How far allies must be |
| Support Interval | `5` | Seconds between pulses |
| Heal Amount | `2` | HP restored per pulse |
| Speed Buff Multiplier | `1.5` | Ally speed × 1.5 |
| Speed Buff Duration | `2` | Buff length |
| First Support Delay | `1.5` | Wait after spawn |

3. In Scene view with prefab open, select root — green gizmo sphere shows radius (OnDrawGizmosSelected).  
   In play mode, select a living support enemy to see the sphere if Gizmos enabled.

---

## Part E — WaveManager

Add `SupportEnemy` as next Element (e.g. Element 4 → wave 5+).

| Element | Prefab |
|---------|--------|
| 0 | Skeleton |
| 1 | FastEnemy |
| 2 | Goblin |
| 3 | Shield |
| 4 | **Support** |

---

## Test checklist

- [ ] Spawns and walks
- [ ] Nearby non-boss enemies get healed (HP bar ticks up)
- [ ] Nearby allies briefly move faster
- [ ] Bosses are **not** healed/buffed (test later with bosses)
- [ ] Killing support stops future pulses
- [ ] Damages tower if it reaches wall

## Common problems

| Problem | Fix |
|---------|-----|
| Never heals | Radius too small; no other enemies nearby; allies already full HP |
| Heals self only | Script skips self by root — need other enemies in radius |
| Buffs stack weird | Design is non-stacking while buff active |
| No damage | AttackRange + timed attack like goblin |
