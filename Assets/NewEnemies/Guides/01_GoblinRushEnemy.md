# 01 — Goblin Rush Enemy (fast one-shot + Y wander)

## Goal

- Very fast
- **1 HP** (one shot)
- Sometimes drifts **up/down** (not always, slower than X)
- Damages tower when stopped at wall
- Visual: Dark Fantasy goblin only (no Hero Knight)

## Prefab

`Assets/NewEnemies/GoblinRushEnemy.prefab` (already created)

## Art

`Assets/NewEnemies/Dark fantasy - popular enemies- Free Sample/Goblin/`

## Scripts used

| Script | On |
|--------|-----|
| `PlayerMovement` | Root |
| `EnemyHealth` | Root |
| `EnemyAttack` | Child `AttackRange` |
| `EnemyEffects` (optional) | Root |

No extra special script.

---

## Setup checklist (if redoing / fixing)

### 1. Open prefab

1. Project → `Assets/NewEnemies/GoblinRushEnemy`
2. Double-click (Prefab mode)
3. Play mode OFF

### 2. Root identity

Select **root** `GoblinRushEnemy`:

| Field | Value |
|--------|--------|
| Tag | `Enemy` |
| Layer | `Enemy` |

### 3. Remove double sprite

On **root**:

- **Sprite Renderer** → Sprite = **None**, or disable component
- Disable/delete child **HeroKnight** if present
- Keep only **Goblin_Thief** (or goblin visual) child active

### 4. Scale goblin

Select goblin child → Transform Scale ≈ `0.3, 0.3, 1` (tune to match others)

### 5. Stats — root Player Movement

| Field | Value |
|--------|--------|
| Move Speed | `6` |
| Enable Vertical Wander | ✅ |
| Vertical Wander Speed | `0.55`–`1.2` |
| Wander Start Chance | `0.4`–`0.7` |
| Min Y / Max Y | match playable height (e.g. -4 / 4) |

### 6. Rigidbody 2D (root)

| Field | Value |
|--------|--------|
| Gravity Scale | `0` |
| Freeze Position Y | ❌ **off** (wander needs Y) |
| Freeze Rotation Z | ✅ on |

(Script also unfreezes Y when wander is enabled.)

### 7. Enemy Health (root)

| Field | Value |
|--------|--------|
| Max Health | `1` |
| Report Death To Wave Manager | ✅ |

### 8. AttackRange child

| Field | Value |
|--------|--------|
| Circle Collider 2D → Is Trigger | ✅ |
| Enemy Attack → Damage | `8`–`12` |
| Use Timed Attack | ✅ |
| Attack Interval | `1.0`–`1.5` |

Move AttackRange slightly toward the tower (positive X if enemies walk right) so it touches Wall.

### 9. WaveManager

Enemy Prefab list — put goblin at the index you want unlocked by wave number  
(e.g. Element 2 → from wave 3).

---

## Test

- [ ] Only goblin visible
- [ ] Fast horizontal move
- [ ] Occasional Y drift
- [ ] Dies in 1 hit
- [ ] Damages castle at wall
- [ ] Console: attack logs when hitting

## Common fixes

| Problem | Fix |
|---------|-----|
| Two sprites | Clear root Sprite Renderer + hide HeroKnight |
| No Y move | Freeze Y off + Enable Vertical Wander |
| No tower damage | AttackRange trigger + Use Timed Attack + Wall tag on castle |
| Too big | Scale goblin child down |
