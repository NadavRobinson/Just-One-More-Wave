# 02 — Shield Enemy (slow tank)

## Goal

- Slow walk
- High HP + separate **shield** HP
- Tower arrows: **20% less damage**, hit **shield first**
- Spells (freeze DoT): **ignore shield**, hit real HP (can kill with shield left)
- When shield breaks: visual swap + **speed up**
- Two bars: blue shield + red HP

## Art (your zip — already extracted)

`Assets/NewEnemies/KnightPixelArt/`

Suggested:

| Look | Files |
|------|--------|
| **Shielded** | `Knight_1/Protect.png` or `Defend.png` (or Idle + shield feel) |
| **Unshielded** | `Knight_1/Idle.png` or `Walk.png` / `Hurt.png` |
| Optional walk | `Walk.png` / `Run.png` sheets |

There are Knight_1, Knight_2, Knight_3 color variants — pick one.

## Script

`ShieldEnemy.cs` on **root** (same object as `EnemyHealth`)

---

## Part A — Import sprites correctly (pixel art)

Do this for each sheet you will use (`Protect.png`, `Idle.png`, `Walk.png`, …):

1. Project → click the PNG
2. Inspector:

| Setting | Value |
|---------|--------|
| Texture Type | Sprite (2D and UI) |
| Sprite Mode | **Multiple** (if sheet has many frames) or Single |
| Pixels Per Unit | `32` or `64` (try 32 first) |
| Filter Mode | **Point (no filter)** |
| Compression | None |

3. Click **Apply**
4. If Multiple: open **Sprite Editor** → **Slice** → Automatic (or grid) → Apply
5. Expand the PNG arrow in Project to see sliced frames

---

## Part B — Create prefab from working enemy

1. Project → `Assets/Prefab`
2. Right-click **SkeletonEnemy** or **FastEnemy** → **Duplicate**
3. Rename → **`ShieldEnemy`**
4. Move to `Assets/NewEnemies/` (optional)
5. Double-click to open Prefab mode

---

## Part C — Root basics

Select root:

| Field | Value |
|--------|--------|
| Name | `ShieldEnemy` |
| Tag | `Enemy` |
| Layer | `Enemy` |

### Enemy Health

| Field | Value |
|--------|--------|
| Max Health | `8` |
| Wave Gold Reward | `4` |
| Report Death To Wave Manager | ✅ |

### Player Movement

| Field | Value |
|--------|--------|
| Move Speed | `0.45`–`0.6` (slow) |
| Enable Vertical Wander | ❌ off |

### Rigidbody 2D

| Field | Value |
|--------|--------|
| Gravity Scale | `0` |
| Freeze Position Y | ✅ OK for this enemy (straight lane) |
| Freeze Rotation Z | ✅ |

### AttackRange

| Field | Value |
|--------|--------|
| Damage | `15` |
| Use Timed Attack | ✅ |
| Attack Interval | `1.5` |

---

## Part D — Add ShieldEnemy script

1. Root selected
2. Inspector → **Add Component** → type `Shield Enemy`
3. Settings:

| Field | Value |
|--------|--------|
| Max Shield | `8` |
| Tower Damage Taken While Shielded | `0.8` (20% less) |
| Regenerate Shield | ❌ off (simpler) |
| Unshielded Speed Multiplier | `1.75` |

---

## Part E — Visuals (two looks)

### Clean root sprite

1. Root **Sprite Renderer** → Sprite None / disable  
2. Hide old HeroKnight / skeleton mesh children

### Create two visual children

1. Hierarchy (prefab) → right-click root → **Create Empty** → name `Visual_Shielded`
2. Select it → **Add Component** → **Sprite Renderer**
3. Sprite = first frame of Protect/Defend (or Idle with “armored” color)
4. Sorting Layer = **Enemy** (or match other enemies)
5. Scale until size looks right vs goblin/skeleton

6. Duplicate `Visual_Shielded` → rename `Visual_Unshielded`
7. Change its Sprite to Idle/Walk unarmored look  
   OR change Color so it looks different (weaker)

8. Default:
   - `Visual_Shielded` → **active** ✅
   - `Visual_Unshielded` → **inactive** ❌

### Wire script

Root → Shield Enemy:

| Slot | Drag |
|------|------|
| Shielded Visual | `Visual_Shielded` |
| Unshielded Visual | `Visual_Unshielded` |

---

## Part F — Blue shield bar + red HP bar

You already have something like:

`Canvas` → `EnemyHealthBar` → `Background` + `Fill`

### Copy for shield

1. Right-click `EnemyHealthBar` → Duplicate → rename `EnemyShieldBar`
2. Move `EnemyShieldBar` **above** health bar (higher Pos Y on Rect Transform)
3. Select `EnemyShieldBar` → `Fill` child → **Image** → Color = **blue**
4. Image Type = **Filled** (same as HP)

### Wire

| Component | Field | Assign |
|-----------|--------|--------|
| Enemy Health | Health Fill | red Fill under `EnemyHealthBar` |
| Shield Enemy | Shield Bar Root | `EnemyShieldBar` object |
| Shield Enemy | Shield Fill | blue Fill Image |
| Shield Enemy | Health Bar Root | `EnemyHealthBar` (optional) |

---

## Part G — Save + WaveManager

1. Ctrl+S, exit Prefab mode
2. Hierarchy → **WaveManager**
3. Enemy Prefab → add **ShieldEnemy** as next Element (e.g. Element 3 → wave 4+)

Suggested order:

| Element | Prefab |
|---------|--------|
| 0 | Skeleton |
| 1 | FastEnemy |
| 2 | GoblinRushEnemy |
| 3 | **ShieldEnemy** |

---

## Test checklist

- [ ] Spawns, walks slowly
- [ ] Blue bar + red bar visible
- [ ] Arrows drain **blue first**
- [ ] Shield empty → blue bar hides, visual swaps, **moves faster**
- [ ] Freeze DoT (if unlocked) hits **red** even with blue remaining
- [ ] Can die from spells while shield still up
- [ ] Damages tower at wall

## Common problems

| Problem | Fix |
|---------|-----|
| No ShieldEnemy fields | Add Component failed / Console errors |
| Shield never breaks | Max Shield high / not enough damage |
| No speed boost | Multiplier 1.75; movement on same root |
| Both visuals always on | Unshielded starts off; slots wired |
| Bar empty | Shield Fill not assigned |
| Pixel blur | Filter Mode Point on textures |
