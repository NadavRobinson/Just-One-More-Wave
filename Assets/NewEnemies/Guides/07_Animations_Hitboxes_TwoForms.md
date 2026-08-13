# 07 — Animations, Hitboxes & the Two-Form Magician

Written for someone who has never touched the Unity Animation windows.
Read Part A once, then Parts B–C are just "do it twice".

---

## What changed in code (already done, nothing for you to type)

| File | Change | Why |
|------|--------|-----|
| `EnemyHealth.cs` | `SetFatalDamageHandler(...)` | Lets a boss survive the killing blow once |
| `MagicianBoss.cs` | Transform now fires **at 0 HP**, not 50% | Wizard dies → demon appears with a new full bar |
| `MagicianBoss.cs` | `form2HealthMultiplier`, `form2DisplayName`, `form2ColliderScale`, `transformPauseDuration` | Second bar is bigger, renamed, and the hitbox grows with the sprite |
| `BossBase.cs` | `SetBossDisplayName(...)` | Boss bar re-labels and snaps to full on transform |
| `PlayerMovment.cs` | `RefreshAnimator()` + smarter Animator lookup | **Important** — see the Golden Rule below |
| `EnemyEffects.cs` | Same smarter Animator lookup | Death/hurt triggers reach the real Animator |

---

# PART A — Unity animation from zero

## A0. The four things Unity uses

| Thing | What it is | File |
|-------|-----------|------|
| **Sprite** | one picture | inside a `.png` |
| **Animation Clip** | a list of sprites + timings ("Idle", "Run") | `.anim` |
| **Animator Controller** | the flowchart deciding which clip plays | `.controller` |
| **Animator (component)** | the thing on your GameObject that runs the controller | on a prefab |

Flow: `sprites → clip → controller → Animator component`.

## A1. ⚠ The Golden Rule

> **The `Animator` component must sit on the exact same GameObject as the `SpriteRenderer` it animates.**

The wizard clips store their target as *"the SpriteRenderer on my own GameObject"* (`path:` is empty in the file). So the Animator goes on **`Visual_Form1`**, not on the boss root.

`EnemyBase` already puts an *empty* Animator on the root. That is why `PlayerMovment.cs` was changed — it used to grab the empty root one and give up. It now hunts for the Animator that actually has a controller, even on a child.

**You do NOT need to remove the root Animator.** Leave it alone.

## A2. Getting sprites ready

Two cases:

**Case 1 — one big sheet (`Idle.png` with 8 frames in a row)**
1. Click the `.png` in the Project window.
2. Inspector → **Sprite Mode: Multiple** → **Apply**.
3. Click **Sprite Editor**.
4. Top-left **Slice** dropdown → Type **Grid By Cell Count** → set Column/Row (e.g. 8 × 1) → **Slice** → **Apply** → close.
5. Also set **Filter Mode: Point (no filter)** and **Compression: None** for crisp pixel art.
6. The `.png` now has a ▸ arrow in the Project window. Expand it to see `Idle_0 … Idle_7`.

> The Evil Wizard 2 sheets are **already sliced**. Just expand them.

**Case 2 — separate files (`demon_idle_1.png … demon_idle_6.png`)**
Nothing to slice. Each file is already one sprite.

## A3. Making a clip — the easy way

This is the trick that does 90% of the work:

1. Expand the sheet in the Project window (or open the folder of individual pngs).
2. Click the **first** frame, hold **Shift**, click the **last** frame → all frames selected.
3. **Drag them onto the GameObject in the Hierarchy** that should be animated.
4. Unity pops a Save dialog → name it (`Demon_Idle.anim`) → Save.

Unity just did four things for you: made the clip, made a controller, added an Animator component, and assigned the controller.

**Frame rate:** open **Window → Animation → Animation** (Ctrl+6) with the object selected, click the **Samples** field at the top-left and set `10`–`12` for pixel art (default 60 is a strobe light).

**Looping:** click the `.anim` file in the Project window → tick **Loop Time** in the Inspector. Do this for Idle and Run. Leave it **off** for Attack and Death.

## A4. Building the controller (the flowchart)

Open **Window → Animation → Animator** with the animated object selected.

**Add the other clips as states:** drag each `.anim` from the Project window into the empty grey Animator grid. Each becomes a box.

**Set the default:** right-click the Idle box → **Set as Layer Default State**. It turns orange. Everything starts here.

**Add parameters** — left panel, **Parameters** tab, click **+**:

| Name | Type | Who sets it |
|------|------|-------------|
| `isMoving` | Bool | `PlayerMovment.cs`, automatically |
| `isAttacking` | Bool | `PlayerMovment.cs`, automatically |
| `Death` | Trigger | `EnemyEffects.cs`, if *Use Animator Death* is ticked |

Spelling and capitals must match **exactly**. `IsMoving` will not work.

**Add transitions** — right-click a box → **Make Transition** → click the target box. Build these six:

| From | To | Condition | Has Exit Time |
|------|----|-----------|---------------|
| Idle | Run | `isMoving` = true | ☐ off |
| Run | Idle | `isMoving` = false | ☐ off |
| Run | Attack1 | `isAttacking` = true | ☐ off |
| Idle | Attack1 | `isAttacking` = true | ☐ off |
| Attack1 | Idle | `isAttacking` = false | ☐ off |
| Any State | Death | `Death` trigger | ☐ off |

For **every** arrow: click it, then in the Inspector
- **untick `Has Exit Time`**
- set **Transition Duration** to `0`
- click **+** under Conditions and pick the parameter

> `Has Exit Time` left ticked is the single most common reason animations feel laggy or ignore your parameters. Untick it.

**Attack1 → Idle needs a loop-back**: since Attack1 is not looping, also add a second transition Attack1 → Idle with **Has Exit Time ticked** and Exit Time `1`, so the clip finishes and returns even if the boss stays in range. (Keep the `isAttacking = false` one too.)

## A5. Making the attack actually deal damage

There are two ways. **Use the first one.**

**✅ Timed attack (what this project uses)**
On the `AttackRange` child → `Enemy Attack` → tick **Use Timed Attack**, set **Attack Interval** to roughly the length of your attack clip (frames ÷ samples — e.g. 8 frames at 10 samples = 0.8s).

**❌ Animation Events** — do not use them here. An Animation Event only calls methods on components sitting on the *same GameObject as the Animator*. Our Animator lives on `Visual_Form1`, but `EnemyAnimationEvents` lives on the root, so the event would fire into nothing and spam `has no receiver` errors in the Console.

## A6. Why it "slides"

Sliding = the sprite never changes while the Rigidbody moves. Causes, in order of likelihood:

1. No Animator component on the object holding the SpriteRenderer.
2. Animator has an empty **Controller** slot.
3. Controller has states but no default state (nothing is orange).
4. Parameter names don't match `isMoving` / `isAttacking`.
5. Animator is on the root instead of the visual child (**the Golden Rule**).

---

# PART B — Form 1: the wizard (clips already exist!)

Good news: `Assets/NewEnemies/Evil Wizard 2/Animations/` already contains
`Idle.anim`, `Run.anim`, `Attack1.anim`, `Attack2.anim`, `Death.anim`, `Jump.anim`.
You only need to build **one controller** out of them.

1. Project → right-click `Evil Wizard 2/Animations` → **Create → Animation → Animator Controller** → name it **`Wizard.controller`**.
2. Double-click it (opens the Animator window).
3. Drag `Idle.anim`, `Run.anim`, `Attack1.anim`, `Death.anim` into the grid.
4. Right-click `Idle` → **Set as Layer Default State**.
5. Add the parameters and transitions from **A4**.
6. Click `Idle.anim` and `Run.anim` in Project → tick **Loop Time**.
7. Open the MagicianBoss prefab (double-click it) → select **`Visual_Form1`** → **Add Component → Animator** → drag `Wizard.controller` into its **Controller** slot.
8. Leave **Apply Root Motion** unticked and **Update Mode: Normal**.

Ignore the auto-generated `Idle_0.controller`, `Run_0.controller` etc. — those are one-state leftovers from someone dragging sprites into a scene. You can delete them later.

---

# PART C — Form 2: the demon (clips need making)

The demon has **no clips yet**, only pngs.

1. Open the MagicianBoss prefab, select **`Visual_Form2`** in the Hierarchy (temporarily tick its checkbox at the top of the Inspector so it's active while you work).
2. Project → `BossDemonSlime/individual sprites/01_demon_idle` → select `demon_idle_1` … `demon_idle_6` (click first, Shift+click last).
3. Drag them onto `Visual_Form2` → save as `Demon_Idle.anim` in a new `BossDemonSlime/Animations` folder.
4. Repeat with `02_demon_walk` (12 frames) → `Demon_Walk.anim`.
5. Repeat with `03_demon_cleave` → `Demon_Attack.anim`.
6. Repeat with `05_demon_death` → `Demon_Death.anim`.
7. Set **Samples 10** on each, tick **Loop Time** on Idle and Walk only.
8. Unity made a controller on the first drag — rename it **`Demon.controller`**, then drag the other three clips into it and wire up **A4** (`Demon_Walk` is the "Run" state, `Demon_Attack` is the "Attack1" state).
9. Make sure `Visual_Form2` ends up **unticked (inactive)** before you save — `MagicianBoss.Awake()` forces it off anyway, but keeping the prefab tidy avoids a one-frame flash.

**Pixel size:** the demon frames are much bigger than the wizard frames. Fix it with `Visual_Form2`'s **Scale**, not by changing Pixels Per Unit.

---

# PART D — Two health bars (0 HP → new full bar)

This is now **automatic**. `MagicianBoss` registers itself with `EnemyHealth` and takes over the killing blow.

Timeline:
1. Wizard bar drains to 0.
2. `EnemyHealth` asks the boss "should you die?" → boss says no.
3. Max health is set to `form1 max × Form 2 Health Multiplier`, current health refills to full.
4. Boss bar re-registers → **snaps** to full and renames itself.
5. Visual swaps, collider grows, speed/damage jump, boss freezes for a beat.
6. From now on 0 HP means dead for real.

### Inspector fields on `Magician Boss`

| Field | Suggested | Meaning |
|-------|-----------|---------|
| Form 2 Health Multiplier | `1.5` | second bar is 50% bigger than the first |
| Form 2 Display Name | `Demon Magician` | name on the big bar after transforming |
| Beast Speed | `5` | it charges |
| Beast Damage | `100` | melts the castle if you let it in |
| Form 2 Scale Multiplier | `1.3` | how much the sprite grows |
| Form 2 Collider Scale | `1.3` | **keep equal to the scale multiplier** so the hitbox matches |
| Transform Pause Duration | `0.6` | dramatic beat before the charge |
| Trample Radius | `1.25` | grow this if the demon sprite is large |

Wave scaling is inherited automatically — the second bar is computed from the already-scaled first bar, so a wave-20 Magician is tougher in both phases.

**Console proof:** `Magician transformed into Beast Form with a fresh health bar!`

---

# PART E — Skeleton summons

Summons only happen in **form 1**. Once the demon appears, summoning stops.

### Wiring
1. Prefab root → `Magician Boss` → **Skeleton Prefab** → drag `Assets/Prefab/SkeletonEnemy.prefab`.
2. **Skeletons Per Summon** `2`, **Summon Interval** `8`, **First Summon Delay** `3`.

### The rule that must not be broken
The summon prefab's `EnemyHealth` must have **Report Death To Wave Manager ✅**. `SkeletonEnemy` already does (it inherits the default).

`MagicianBoss` calls `WaveManager.RegisterExternalEnemy()`, which bumps the alive counter. If the summons never report their death, the alive count never reaches zero and **the wave hangs forever**.

### Checking it works
Console shows, roughly every 8 seconds:
```
Magician summoned 2 skeletons!
External enemy registered. Alive enemies: 7
```

| Symptom | Cause |
|---------|-------|
| `MagicianBoss missing skeletonPrefab` | slot is empty |
| Skeletons appear but wave never ends | summon prefab has Report Death **unticked** |
| Skeletons spawn inside the boss | normal — they walk out; widen the random offset in code if you hate it |
| Too many skeletons | raise Summon Interval to 12 |

---

# PART F — Hitboxes

## F0. What each collider on a boss is for

| GameObject | Collider | Trigger? | Job |
|-----------|----------|----------|-----|
| **root** (`MagicianBoss`) | Circle or Box 2D | **No** | (a) bullets hit it, (b) it bumps the Wall and stops |
| **`AttackRange`** child | Circle 2D | **Yes** | notices the Wall so `EnemyAttack` can start hitting |
| `Visual_Form1` / `Visual_Form2` | **none** | — | pictures only. Never put a collider here. |

## F1. What makes a hitbox shootable

`DirectionalProjectile.cs` does exactly this:

```csharp
if (collision.CompareTag("Enemy"))
{
    EnemyHealth enemyHealth = collision.GetComponentInParent<EnemyHealth>();
```

So a collider is shootable **only if**:
- its GameObject's **Tag is `Enemy`**, and
- `EnemyHealth` is on that same object or a parent.

The boss root satisfies both. That is why the body collider belongs on the root.

## F2. Seeing your hitboxes

- Select the object. Colliders draw as **bright green outlines** in the Scene view.
- If you see nothing: click the **Gizmos** button in the Scene view toolbar and make sure it's on.
- In the Inspector, on the collider component, click the small **Edit Collider** button (the icon next to `Offset`) → green square handles appear → drag them.
- `Physics 2D` gizmos also render **during Play mode** — the best time to check, because that's when the demon's grown collider exists.

## F3. Sizing them properly

1. Open the prefab (double-click → Prefab Mode, plain grey background).
2. Select the root. Its collider is what you see.
3. **Body collider**: should cover the *torso and head*, not the empty air in the sprite's bounding box. Sprite sheets have lots of transparent padding — a collider matching the full frame feels awful to shoot at, because bullets "hit" nothing.
4. **Offset** moves the collider without moving the object. Use it to push the circle up onto the body when the sprite's pivot is at the feet.
5. **`AttackRange`**: should stick out only slightly in front of the body — about `0.3`–`0.6` units past the sprite's edge. Too big and the boss attacks the castle from off-screen.

## F4. The scale trap

The root stays at **Scale 1** on purpose: the health bar, spawn offsets and trample all measure from the root. Only the **visual children** are scaled.

Consequence: **scaling the sprite does not scale the collider.** That is why:
- You size the root collider by hand to match `Visual_Form1`.
- `Form 2 Collider Scale` grows it in code when the demon appears — set it to the same number as `Form 2 Scale Multiplier`.

## F5. Common hitbox bugs

| Symptom | Fix |
|---------|-----|
| Bullets pass straight through | root Tag isn't `Enemy`, or the collider is ticked **Is Trigger** |
| Bullets hit empty space near the boss | collider bigger than the visible sprite — shrink it |
| Boss walks into the castle and overlaps it | root collider **Is Trigger** is ticked, or the root has no Rigidbody2D |
| Boss stops far from the wall | root collider too wide |
| Boss never attacks | `AttackRange` collider is not a trigger, or the castle isn't tagged `Wall` |
| Boss attacks from miles away | `AttackRange` radius too big |
| Demon form is hard to hit | raise **Form 2 Collider Scale** |
| Trample doesn't kill enemies | raise **Trample Radius** (draws as a red wire circle when the boss is selected) |

---

# Full test checklist

**Animation**
- [ ] Wizard's legs move while it walks in
- [ ] It switches to an attack animation at the castle
- [ ] Console has no `has no receiver` errors
- [ ] Demon animates too after transforming (this is what `RefreshAnimator()` fixes)

**Two forms**
- [ ] Bar empties → boss does **not** die
- [ ] Bar instantly refills, larger, name changes to "Demon Magician"
- [ ] Demon is bigger, faster, hits harder
- [ ] Second bar reaching 0 kills it for real, gold is awarded once
- [ ] Wave advances after it dies

**Summons**
- [ ] 2 skeletons every ~8s during form 1
- [ ] Summons stop once the demon appears
- [ ] Wave will not end while summons are alive

**Hitboxes**
- [ ] Shots land on the wizard's body, not on air
- [ ] Shots still land after the transformation
- [ ] Boss stops at the castle and damages it

---

## Reminder before you hand this in

`WaveManager → Boss Wave Interval` is set to **2** for testing. Put it back to **10**.
