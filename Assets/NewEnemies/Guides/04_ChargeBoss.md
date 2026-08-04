# 04 — Charge Boss (crystal weak point + beam)

## Goal

- Big tanky boss
- Every ~20s: stops, spawns a **crystal at a random map spot**
- **Progress beam** grows from crystal → boss (LineRenderer, automatic in script)
- Destroy crystal in time → charge cancelled
- Fail → **massive damage** to castle
- Visual: you still need final art; use temp body for now

## Scripts

| Script | Where |
|--------|--------|
| `BossBase` | Root |
| `ChargeBoss` | Root |
| `EnemyHealth` | Root (high HP) |
| `PlayerMovement` | Root |
| `EnemyAttack` | AttackRange child |

Plus separate prefab: **`ChargeCrystal`**

---

## Part A — Temporary body art (until you find robot/knight)

Pick one:

- `Assets/Brackeys/2D Mega Pack/Characters/Fantasy/Brute.png`
- or scaled Hero Knight

Import as Sprite, Point filter, reasonable PPU.

Crystal temp art:

- `Assets/Brackeys/2D Mega Pack/Items & Icons/.../Diamond.png` or `SoulFragment.png` or `Shapes/Diamond.png`

---

## Part B — Create boss prefab

1. Duplicate a sturdy enemy (Skeleton or Shield base) → **`ChargeBoss`**
2. Open Prefab mode
3. Root:

| Field | Value |
|--------|--------|
| Name | `ChargeBoss` |
| Tag | `Enemy` |
| Layer | `Enemy` |

### Enemy Health

| Field | Value |
|--------|--------|
| Max Health | `50`–`80` |
| Wave Gold Reward | `15` |
| Report Death To Wave Manager | ✅ |

### Player Movement

| Field | Value |
|--------|--------|
| Move Speed | `0.7`–`1.0` |
| Enable Vertical Wander | ❌ |

### AttackRange

| Field | Value |
|--------|--------|
| Damage | `20` |
| Use Timed Attack | ✅ |
| Attack Interval | `1.5` |

### Add components on root

1. **Add Component** → `Boss Base`  
   - Boss Display Name: `Charge Titan` (or any name)
2. **Add Component** → `Charge Boss`

### Charge Boss settings

| Field | Value |
|--------|--------|
| Charge Cooldown | `20` |
| Charge Duration | `5` |
| Beam Damage | `50` |
| First Charge Delay | `8` |
| Crystal Prefab | *(assign after Part C)* |
| Crystal Spawn Area | optional — leave empty to auto-use EnemySpawner |
| Fallback Spawn Min/Max | tune if crystal spawns off-screen |
| Min Distance From Boss | `2.5` |

Visual child: large brute/knight sprite, scale up (~1.5–2× normal enemies).

---

## Part C — ChargeCrystal prefab (critical)

This is a **separate** prefab the boss spawns.

### Create

1. Hierarchy (or empty scene object): **Create Empty** → name `ChargeCrystal`
2. Add components:

| Component | Settings |
|-----------|----------|
| **Sprite Renderer** | Crystal/diamond sprite, Sorting Layer Enemy, order high |
| **Circle Collider 2D** | Is Trigger ❌ **off** (solid) OR on if your arrows use triggers — match other enemies. Your arrows use `EnemyHealth` targeting, so collider should be hittable like enemies. Prefer **non-trigger** body collider like normal enemies, Tag Enemy. |
| **Enemy Health** | Max Health `3`–`4` |
| | **Report Death To Wave Manager** → ❌ **UNCHECKED** (must not count as wave enemy) |

3. Tag: **`Enemy`** (so player/projectiles can target it)
4. Layer: **Enemy**
5. Scale crystal so it’s easy to see and click/shoot

### Optional health bar

Tiny bar above crystal so players know to shoot it.

### Save as prefab

1. Drag `ChargeCrystal` from Hierarchy into `Assets/NewEnemies/`
2. Delete scene instance
3. Open `ChargeBoss` prefab → Charge Boss script → **Crystal Prefab** = `ChargeCrystal`

---

## Part D — WaveManager bosses

1. Hierarchy → WaveManager
2. **Boss Prefabs** array Size ≥ 1 (later 2 with magician)
3. Element 0 = `ChargeBoss`

Boss waves: 10, 20, 30… (`waveNumber % 10 == 0`)

### Testing early

Use cheat menu to jump wave / lower HP, or temporarily change code — easiest: set starting wave via permanent upgrades / cheats if available, or temporarily set `enemyCount` low and use a debug change.  
Simple test: temporarily change condition in code is advanced; prefer cheat **starting wave** if your project has it (`PermanentUpgradeManager` / cheat menu).

Or temporarily set in WaveManager inspector nothing for early test — spawn boss by putting ChargeBoss alone in a test scene.  
Easiest student approach: in Play mode use cheat menu “wave” tools if present; else temporarily set first wave high via permanent upgrade shop if available.

**Manual test without wave 10:** drag ChargeBoss into SampleScene Hierarchy, press Play, shoot crystal when charge starts (orange tint).

---

## Part E — What you should see in play

1. Boss walks toward tower
2. After first delay: stops, tints orange, crystal appears somewhere on map
3. Beam line grows from crystal toward boss
4. Shoot crystal until it dies → charge cancels
5. If crystal survives full duration → castle loses large HP

---

## Test checklist

- [ ] Boss spawns (or scene-placed works)
- [ ] Crystal appears on charge
- [ ] Beam visible and grows
- [ ] Destroying crystal stops beam / no huge damage
- [ ] Failing crystal hit damages castle a lot
- [ ] Killing crystal does **not** break wave counter early
- [ ] Killing boss still counts for wave

## Common problems

| Problem | Fix |
|---------|-----|
| No crystal | Crystal Prefab not assigned |
| Crystal unshootable | Tag Enemy + EnemyHealth + collider |
| Wave ends early when crystal dies | Report Death To Wave Manager must be **false** |
| Beam invisible | Script creates LineRenderer; camera/sorting — check Console |
| Crystal off map | Tune fallback spawn min/max or spawn area |
| No charge | ChargeBoss on root; boss not dead |

## Art TODO

Replace temp brute with your final big robot/knight when found. Crystal can stay diamond-like.
