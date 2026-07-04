# Hit & Death Effects — Setup Guide (Issue #10)

This adds **hit**, **spawn**, and **death** feedback to enemies. It works out of
the box with **zero editor setup** (effects are generated in code). The steps
below are optional polish to make it look more impressive.

## What was added

| File | Purpose |
|------|---------|
| `EnemyEffects.cs` | On the `EnemyBase` prefab. Handles spawn pop-in, hit flash + blood, **death animation**, death blood burst, and optional sound. |
| `BloodEffect.cs` | A self-playing, self-destroying blood particle burst. |
| `EnemyHealth.cs` (edited) | Calls `PlayHit()` when an enemy survives a hit and `PlayDeath()` on death. The body is kept until the death animation finishes, then destroyed. Wave flow is unchanged — the WaveManager is notified immediately. |

## Death animation

Enemies no longer vanish instantly. On death:

- If the enemy's **Animator has a `Death` trigger**, that authored clip plays
  (the **FastEnemy / HeroKnight** enemy already has one, with a matching `Hurt`
  clip that plays on non-fatal hits).
- If the animator has **no** `Death` trigger (e.g. the current **SkeletonEnemy**,
  whose live controller lacks a death state), the body **fades + shrinks out**
  from code instead — so it still animates away gracefully.

Either way, colliders/movement/attack are disabled the instant the enemy dies,
and the `WaveManager` is told immediately so waves are never delayed by the
animation.

### Optional: give the SkeletonEnemy its authored death clip
The pack ships `SceletonAnimated2D/AnimationSkeleton/DeathSkeleton.anim`, but the
controller the SkeletonEnemy uses (`BoneBody.controller`) has no Death state, so
it currently uses the code fade. To use the authored skeleton death:
1. Open the SkeletonEnemy's Animator controller.
2. Add a state using `DeathSkeleton.anim`, and a **Trigger** parameter named
   `Death` with an Any State → Death transition (condition: `Death`).
3. Done — `EnemyEffects` will detect the `Death` trigger and play it.

Because both `FastEnemy` and `SkeletonEnemy` are **prefab variants of
`EnemyBase`**, adding the component to `EnemyBase` gives every enemy the effect.

## It already works — nothing required

Press **Play**. When enemies are damaged they flash white, punch-scale, and
spray red blood; on death they burst into a larger blood splatter; on spawn they
pop in. The blood is built procedurally in code, so no art asset is needed.

---

## Optional polish (recommended, ~5 minutes)

### 1. Confirm the component is on the enemy
1. In **Project**, open `Assets/Prefab/EnemyBase.prefab`.
2. Select the root **EnemyBase** object. You should see an **Enemy Effects**
   component. If Unity shows it as *"missing script"*, it just needs to
   recompile — return to the editor and let it finish importing.

### 2. Tune the feel in the Inspector
On the **Enemy Effects** component:
- **Blood Color** — deep red `(0.7, 0, 0)` by default. Try a brighter red for a
  more cartoon look, or green for a "slime" enemy.
- **Hit Blood Scale / Death Blood Scale** — how big each splatter is.
- **Flash Duration** — `0.08` is a quick snappy flash; raise for a softer hit.
- **Hit Punch Scale** — `1.12` gives a subtle "recoil". Set to `1` to disable.
- **Spawn Duration / Spawn Start Scale** — the pop-in when an enemy appears.
  Set **Play Spawn Effect** off if you don't want it.

### 3. Add sound (assets already in the project)
1. Select **EnemyBase** prefab root.
2. On **Enemy Effects**, drag `Assets/Brackeys/2D Mega Pack/Sounds/Hit.wav`
   into **Hit Sound** (and/or **Death Sound**).
3. Adjust **Sound Volume** to taste.

### 4. (Advanced) Use a hand-authored particle prefab instead of the code one
If you want art-directed particles (e.g. using `PixelParticle.png`):
1. `GameObject > Effects > Particle System`. Tune it to look like blood.
2. Add the **Blood Effect** component to it (it will auto-play and clean up).
3. Set its **Sorting Layer** to `Enemy` and **Order in Layer** to a high value
   (e.g. 100) so it draws above enemies.
4. Drag it into `Assets/Prefab/` to make a prefab.
5. Assign that prefab to **Blood Effect Prefab** on **Enemy Effects**.
   When assigned, it is used instead of the procedural burst.

---

## How to verify
1. Enter Play mode in `Assets/Scenes/SampleScene.unity`.
2. Watch enemies **pop in** on spawn.
3. Let a defender attack: enemies **flash + spray blood** on each hit.
4. On the killing blow: a **larger blood burst** appears and lingers briefly
   after the enemy disappears.
5. Confirm waves still advance and the upgrade screen still appears — the
   kill/wave flow was not changed.

## Notes on performance (issue requirement)
- Blood bursts share a single material (no per-hit material allocation).
- Each burst auto-destroys shortly after its particles finish.
- Particle counts are small (≈18–25 per burst, capped at 60).
