# 05 — Magician Boss (2 forms + skeleton summons)

## Goal

**Form 1 (Evil Wizard 2)**

- Walks / fights as a boss
- Periodically **disables freeze ability** (not main shooting)
- Summons **Dark Fantasy skeletons**

**Form 2 (Demon Slime — your zip)**

- Triggers at ~50% HP
- Becomes fast beast
- High damage
- **Tramples** regular enemies in path (not bosses)

## Art

| Form | Path |
|------|------|
| Form 1 | `Assets/NewEnemies/Evil Wizard 2/Sprites/` (Idle, Run, Attack1, Death, …) |
| Form 2 | `Assets/NewEnemies/BossDemonSlime/` (spritesheets / individual sprites) |
| Summons | `Assets/NewEnemies/Dark fantasy.../Skeleton/` — but use a **gameplay** skeleton prefab (your `SkeletonEnemy` or a dedicated summon prefab) |

## Scripts on boss root

| Script | Role |
|--------|------|
| `BossBase` | Marks as boss |
| `MagicianBoss` | Forms, summons, disable freeze, trample |
| `EnemyHealth` | High HP |
| `PlayerMovement` | Movement |
| `EnemyAttack` | Melee when at wall |

---

## Part A — Import Demon Slime + Wizard 2 sprites

### Evil Wizard 2

Already in project under `Evil Wizard 2/Sprites/`.  
Set each sheet: Sprite, Multiple if needed, **Point** filter, PPU 32–64, slice.

### Boss Demon Slime

1. Project → `Assets/NewEnemies/BossDemonSlime`
2. Prefer `spritesheets/demon_slime_FREE_v1.0_288x160_spritesheet.png`  
   **or** `individual sprites` folders
3. Import: Sprite (2D), Multiple, Point, slice in Sprite Editor
4. Note walk/run/attack frames for form 2 visual

---

## Part B — Create MagicianBoss prefab

1. Duplicate a boss-capable enemy base → **`MagicianBoss`**
2. Prefab mode, root:

| Field | Value |
|--------|--------|
| Tag | `Enemy` |
| Layer | `Enemy` |
| Max Health | `60`–`100` |
| Move Speed | `0.8`–`1.0` (form 1) |
| Attack damage | `15`–`25` |
| Use Timed Attack | ✅ |

3. Add Component → **Boss Base**  
   - Display name: `Magician`
4. Add Component → **Magician Boss**

### Magician Boss fields

| Field | Value |
|--------|--------|
| Skeleton Prefab | your gameplay skeleton (`SkeletonEnemy` or dedicated summon) |
| Skeletons Per Summon | `2` |
| Summon Interval | `8` |
| Disable Ability Duration | `5` |
| Disable Ability Interval | `15` |
| Form 2 Health Threshold | `0.5` |
| Beast Speed | `5` |
| Beast Damage | `100` |
| Trample Radius | `1.25` |

**Important:** Skeleton prefab must have full enemy setup (`EnemyHealth` with Report Death ✅, movement, attack) so summons are real enemies.  
`MagicianBoss` calls `WaveManager.RegisterExternalEnemy` so wave waits for summons.

---

## Part C — Two visuals (form 1 / form 2)

### Structure

```
MagicianBoss (root — scripts, collider, rb)
  Visual_Form1   ← Evil Wizard 2 idle/run sprite(s)
  Visual_Form2   ← Demon slime sprite(s)  [start DISABLED]
  AttackRange
  Canvas / health bar
```

1. Create `Visual_Form1` + Sprite Renderer (Wizard 2 Idle frame)
2. Create `Visual_Form2` + Sprite Renderer (Demon slime frame)
3. Form2 starts **inactive**
4. Scale both appropriately (form 2 can be larger)

### Optional form swap in code later

`MagicianBoss.TransformToForm2()` currently sets speed/damage and tries animator trigger `TransformToBeast`.  

**For your first version (no code change required if you accept manual test):**  
You can add a tiny helper later, or for now after form 2 triggers watch Console log `"transformed into Beast Form!"` and optionally swap visuals yourself by extending the script.

**Recommended small manual step in Unity only for v1:**  
When testing form 2, if visual doesn’t swap, tell me — we can add 2 serialized fields `form1Visual` / `form2Visual` to `MagicianBoss` in one quick code edit.

*(If you want that code now, ask — guides assume we may add it when you reach this step.)*

---

## Part D — Summon prefab

Best: use existing **`SkeletonEnemy`** from `Assets/Prefab/SkeletonEnemy.prefab`  
OR duplicate Dark Fantasy skeleton art onto a gameplay clone named `SummonSkeleton`.

Assign that prefab to MagicianBoss → **Skeleton Prefab**.

Do **not** assign the raw art-only `skeleton.prefab` from the pack unless it has your EnemyHealth/movement/attack.

---

## Part E — WaveManager

Boss Prefabs:

| Element | Prefab |
|---------|--------|
| 0 | ChargeBoss |
| 1 | **MagicianBoss** |

Random pick each boss wave (10, 20, …).

---

## Test checklist

### Form 1

- [ ] Spawns on a boss wave (or place in scene)
- [ ] Summons 2 skeletons periodically
- [ ] Summons must be killed for wave to end
- [ ] If freeze unlocked: gets disabled for a few seconds periodically
- [ ] Main mouse shooting still works during disable

### Form 2

- [ ] At ≤50% HP, Console: transformed
- [ ] Speed jumps to beast speed
- [ ] Walks into regular enemies → they die (trample)
- [ ] Does not delete itself / other bosses
- [ ] Hits tower very hard at wall

## Common problems

| Problem | Fix |
|---------|-----|
| Summons break wave count | Must use RegisterExternalEnemy path (already in script) + EnemyHealth report death true on summons |
| No summons | Skeleton Prefab null or wrong |
| Freeze never disabled | Freeze not unlocked this run |
| No form 2 | Threshold 0.5; damage boss to half |
| No trample | Trample radius; enemies need colliders; CountsTowardWave |
| Wrong art pack | Support uses **EVil Wizard**; boss form 1 uses **Evil Wizard 2** |
