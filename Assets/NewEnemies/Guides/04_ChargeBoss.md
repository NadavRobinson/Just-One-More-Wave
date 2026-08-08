# 04 — Charge Boss (Robot + Crystal)

## Goal

- Big **robot** boss walks toward the tower
- Every ~20s: stops, spawns a **dark crystal** at a random map spot
- A **progress beam** grows from crystal → boss (script draws this automatically)
- Destroy the crystal in time → charge cancelled
- Fail → **massive damage** to the castle

## Your art (already in the project)

| Role | Path |
|------|------|
| Robot body | `Assets/NewEnemies/MilitaryBot/Military Incursion Bot Sprite Sheet.png` |
| Extra parts (optional later) | Arms/Legs/Chest/Death Beam sheets in same folder |
| Crystal | `Assets/NewEnemies/CrystalDark/free_crystal_dark_frakassets/crystal_dark_64x64_12f_20d.png` (best size) |

Credit: robot from [Elthen – Military Incursion Bot](https://elthen.itch.io/2d-pixel-art-military-incursion-bot-sprites)

## Scripts (code already exists)

| Script | On |
|--------|-----|
| `BossBase` | Root |
| `ChargeBoss` | Root |
| `EnemyHealth` | Root (high HP) |
| `PlayerMovement` | Root |
| `EnemyAttack` | Child `AttackRange` |

Plus separate prefab: **`ChargeCrystal`**

---

## Important: fix `RobotBoss.prefab` first

Your current `Assets/NewEnemies/RobotBoss.prefab` is still a **goblin copy** (Max Health 1, Y wander, Goblin_Thief child).  
We will **rebuild it properly** as the charge boss (you can keep the name `RobotBoss` or rename to `ChargeBoss`).

---

# STEP 1 — Import sprites (Unity Inspector)

Do this for **both** PNGs below. Play mode must be **OFF**.

### A) Robot sheet

1. **Project** → `Assets/NewEnemies/MilitaryBot`
2. Click **`Military Incursion Bot Sprite Sheet.png`**
3. **Inspector**:

| Setting | Value |
|---------|--------|
| Texture Type | Sprite (2D and UI) |
| Sprite Mode | **Multiple** |
| Pixels Per Unit | `32` (try 32; if huge later, use 64) |
| Filter Mode | **Point (no filter)** |
| Compression | None |

4. Click **Apply**
5. Click **Sprite Editor** (button in Inspector)
6. Top-left **Slice** → Type **Automatic** (or Grid By Cell Size if you know frame size) → **Slice** → **Apply**
7. In Project, click the **arrow** on the PNG — you should see many frames (`…_0`, `…_1`, …)

**For v1 gameplay:** pick **one standing/walk frame** as the body sprite. Full animation can wait.

### B) Crystal sheet

1. Project → `Assets/NewEnemies/CrystalDark/free_crystal_dark_frakassets`
2. Click **`crystal_dark_64x64_12f_20d.png`** (good default)
3. Same import settings as robot (Multiple, Point, PPU 32 or 64)
4. Apply → Sprite Editor → Slice → Apply
5. Expand arrow — use frame 0 as crystal look

---

# STEP 2 — Create `ChargeCrystal` prefab (do this before the boss)

### 2.1 Create empty object

1. Open **SampleScene** (or any scene)
2. Hierarchy empty area → right-click → **Create Empty**
3. Name it **`ChargeCrystal`**
4. Inspector top:
   - **Tag** = `Enemy` (so arrows can hit it)
   - **Layer** = `Enemy`

### 2.2 Sprite

1. With `ChargeCrystal` selected → **Add Component** → **Sprite Renderer**
2. **Sprite** = first crystal frame (drag from Project)
3. **Sorting Layer** = `Enemy` (or same as other enemies)
4. **Order in Layer** = `20` (on top)
5. **Scale** ≈ `1.5, 1.5, 1` so it’s easy to see/shoot

### 2.3 Collider

1. **Add Component** → **Circle Collider 2D**
2. **Is Trigger** = ❌ **unchecked** (same style as normal enemies)
3. Adjust **Radius** so it covers the crystal

### 2.4 Health (CRITICAL setting)

1. **Add Component** → **Enemy Health**
2. Set:

| Field | Value | Why |
|--------|--------|-----|
| Max Health | `3` | 2–4 shots to break |
| **Report Death To Wave Manager** | ❌ **OFF** | Crystal must NOT count as a wave enemy |
| Health Fill | leave empty for now (optional bar later) |

### 2.5 Save as prefab

1. Project → open `Assets/NewEnemies`
2. Drag **`ChargeCrystal`** from Hierarchy into that folder
3. Delete the scene instance from Hierarchy (blue prefab icon in Project is enough)

---

# STEP 3 — Build the robot charge boss prefab

### 3.1 Duplicate a clean base (not the broken RobotBoss)

1. Project → `Assets/Prefab` → **SkeletonEnemy** (or `FastEnemy`)
2. Right-click → **Duplicate**
3. Rename to **`ChargeBoss`** (clearer than RobotBoss)
4. Optional: move to `Assets/NewEnemies/`
5. **Double-click** to open Prefab mode

### 3.2 Root identity

Select **root**:

| Field | Value |
|--------|--------|
| Name | `ChargeBoss` |
| Tag | `Enemy` |
| Layer | `Enemy` |

### 3.3 Stats — Enemy Health (root)

| Field | Value |
|--------|--------|
| Max Health | `60`–`80` |
| Wave Gold Reward | `15` |
| Report Death To Wave Manager | ✅ **ON** |

### 3.4 Stats — Player Movement (root)

| Field | Value |
|--------|--------|
| Move Speed | `0.7`–`1.0` |
| Enable Vertical Wander | ❌ **OFF** |

### 3.5 Rigidbody 2D (root)

| Field | Value |
|--------|--------|
| Gravity Scale | `0` |
| Freeze Position Y | ✅ OK (boss walks in a lane) |
| Freeze Rotation Z | ✅ ON |

### 3.6 AttackRange child

Hierarchy → **AttackRange**:

| Field | Value |
|--------|--------|
| Is Trigger (collider) | ✅ |
| Enemy Attack → Damage | `20` |
| Use Timed Attack | ✅ |
| Attack Interval | `1.5` |

Move AttackRange a bit toward the tower (usually +X) so it touches the Wall.

### 3.7 Visual — robot only

1. On **root**: Sprite Renderer → Sprite **None** / disable component  
2. Hide/delete old skeleton / HeroKnight / Goblin children  
3. Hierarchy → right-click root → **Create Empty** → name **`Visual_Robot`**
4. Select `Visual_Robot` → **Add Component** → **Sprite Renderer**
5. Sprite = one robot frame from the Military Bot sheet
6. Sorting Layer = Enemy  
7. Scale: start `1, 1, 1` then grow until boss looks **bigger** than normal enemies (often `1.5`–`2.5`)
8. If facing wrong way: Scale X = negative

### 3.8 Add boss scripts on **root**

1. Root selected → **Add Component** → **`Boss Base`**
   - Boss Display Name: `Incursion Bot`
2. **Add Component** → **`Charge Boss`**

### 3.9 Wire Charge Boss fields

| Field | Value |
|--------|--------|
| Charge Cooldown | `20` |
| Charge Duration | `5` |
| Beam Damage | `50` |
| First Charge Delay | `6`–`8` (faster for testing; raise later) |
| **Crystal Prefab** | drag **`ChargeCrystal`** from Project |
| Crystal Spawn Area | leave empty (auto uses EnemySpawner) |
| Fallback Spawn Min | `-7, -3` |
| Fallback Spawn Max | `1.5, 3` |
| Min Distance From Boss | `2.5` |

Leave beam colors default (script creates LineRenderer at runtime).

### 3.10 Save

`Ctrl+S` → exit Prefab mode (back arrow)

### Optional cleanup

You can delete or ignore the old broken `RobotBoss.prefab` so you don’t confuse it with `ChargeBoss`.

---

# STEP 4 — Put boss on WaveManager

1. Open **SampleScene**
2. Hierarchy → **WaveManager**
3. Inspector → **Boss Prefabs**
4. Set **Size** to `1` (or `2` if Magician is ready)
5. **Element 0** = drag **`ChargeBoss`**

Boss waves: **10, 20, 30…**

### Test without waiting for wave 10

**Easiest:**

1. Stop Play
2. Drag `ChargeBoss` from Project into Hierarchy (place left of tower)
3. Press Play
4. Wait for first charge delay (~6–8s)
5. You should see: orange tint, crystal appears, beam grows
6. Shoot the crystal → charge should cancel
7. Or ignore crystal → castle takes big hit

Delete the scene instance after testing (keep only the Project prefab).

---

# STEP 5 — Test checklist

- [ ] Robot visible, bigger than normal enemies  
- [ ] Walks right, attacks tower at wall  
- [ ] After delay: stops + orange tint  
- [ ] Crystal spawns on map  
- [ ] Beam grows crystal → boss  
- [ ] Destroy crystal → no massive castle hit  
- [ ] Let charge finish → castle loses ~50 HP  
- [ ] Killing crystal does **not** end the wave early  
- [ ] Killing boss still counts for the wave  

---

## Common problems

| Problem | Fix |
|---------|-----|
| Still looks like goblin | You edited old `RobotBoss`; use new `ChargeBoss` from Skeleton duplicate |
| No crystal | Crystal Prefab slot empty on ChargeBoss |
| Crystal unshootable | Tag `Enemy` + EnemyHealth + collider |
| Wave ends when crystal dies | **Report Death To Wave Manager** must be **OFF** on crystal |
| Beam invisible | Wait until charge starts; check Console; sorting order 50 |
| Crystal off-screen | Tune Fallback Spawn Min/Max in ChargeBoss |
| Sprite blurry | Filter Mode **Point** on PNGs |
| Robot huge/tiny | Change PPU or Visual_Robot scale |
| No ChargeBoss component | Add Component on **root**, not on visual child |

---

## What the robot “charge attack” sheets mean

The pack includes **Death Beam** sheets. Our game logic does **not** need those for v1:

- Gameplay charge = `ChargeBoss` script (crystal + LineRenderer + castle damage)
- Death Beam art is optional polish later (impact VFX)

Same for multi-part arms/legs — optional later assembly. **One full body frame is enough** to ship the mechanic.

---

## After this works

1. Add **MagicianBoss** (`05_MagicianBoss.md`) to Boss Prefabs Element 1  
2. Confirm regulars list in WaveManager (`06_…`)  
3. Message with any step that fails  

**Do only ChargeCrystal + ChargeBoss now.** Don’t start Magician until crystal interrupt works once.
