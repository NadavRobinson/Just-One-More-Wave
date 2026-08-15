# 08 — Animation Fix Checklist (issue #58)

Concrete per-enemy diagnosis of *why each one slides* and exactly what to author
in the Unity editor to fix it. Read `07_Animations_Hitboxes_TwoForms.md` first for
the "how to use the Animation/Animator windows" mechanics — this file is the
"what's broken and what to build" list.

## The parameter contract (what the code actually drives)

`PlayerMovment.cs` sets these on the enemy's real Animator **every frame**:

| Parameter | Type | When |
|---|---|---|
| `isMoving` | Bool | true while walking, false while stopped/frozen |
| `isAttacking` | Bool | true while stopped at the wall (attacking) |
| `Speed` | Float | current move speed (0 when stopped/frozen) |
| `ShieldUp` | Bool | only on enemies with a `ShieldEnemy`; true while shield holds |

`EnemyEffects.cs` additionally fires `Death` (Trigger) and a hurt trigger when
its "Use Animator" options are ticked.

> A controller may use **either** the bool style (`isMoving`/`isAttacking`) **or**
> the float style (`Speed`) — whichever its transitions are built on. But the
> parameter must actually **exist in the controller**, or `SafeSetBool/SafeSetFloat`
> silently does nothing (that is the root cause of most sliding here).

---

## Per-enemy status

### GoblinRush — controller `Goblin_Thief.controller`
**Broken.** The controller has states (Idle/Walking/Running/Attack/Dying) but
`m_AnimatorParameters: []` — **zero parameters**, so no transitions can fire and
`PlayerMovment`'s `isMoving`/`isAttacking` calls no-op. It sits in the default
state forever = slides.

**Fix (Animator window, Goblin_Thief.controller):**
1. Parameters tab → add `isMoving` (Bool), `isAttacking` (Bool). Optionally `Death` (Trigger).
2. Set `Goblin_Idle` as Layer Default State (orange).
3. Transitions (all: Has Exit Time OFF, Duration 0):
   - Idle → Running : `isMoving` = true
   - Running → Idle : `isMoving` = false
   - Idle/Running → Goblin_Attack : `isAttacking` = true
   - Goblin_Attack → Idle : `isAttacking` = false  **and** a second Attack→Idle with Has Exit Time = 1
   - Any State → Goblin_Dying : `Death` (only if using animator death)
4. Tick **Loop Time** on Goblin_Idle and Goblin_Running clips (Project → select .anim).

### Support — controller `Idle_0.controller`  (art: **EVil Wizard**)
**Broken.** `Idle_0.controller` (in `NewEnemies/EVil Wizard/Animations/`) is a
one-state leftover — a single Idle box, no parameters. Support can only ever show
Idle = slides. Support uses the **EVil Wizard** sprite set
(`NewEnemies/EVil Wizard/Sprites/`), which has sheets but only one authored clip.

**Fix — build clips + a real controller:**
1. Slice each sheet (per `07` A2): `Idle.png`, `Move.png`, `Attack.png`, `Death.png`
   (Sprite Mode: Multiple → Slice → Apply; Filter Point, Compression None).
2. Drag each sliced set onto Support's Visual child to make:
   `EvilWizard_Idle.anim`, `EvilWizard_Move.anim`, `EvilWizard_Attack.anim`,
   `EvilWizard_Death.anim` (Samples 10–12; Loop on Idle + Move only).
3. Build `EvilWizard.controller`, default = Idle, wire the same params/transitions
   as Goblin below (`isMoving`, `isAttacking`, optional `Death`).
4. Assign it to the Animator on Support's **Visual child** (the SpriteRenderer
   object), not the root. Delete the dead `Idle_0.controller` afterward.

### Shield — controller `HeroKnight_AnimController.controller`
**Likely OK, verify.** That controller has `isMoving`, `isAttacking`, `Attack`,
`Death` params. It does **not** have `Speed` or `ShieldUp`, so:
- Shield's movement must be driven by `isMoving` (bool style) — fine, the code sets it.
- If you want the shield-up/broken visual to be animator-driven you'd add a
  `ShieldUp` bool + transitions. Currently `ShieldEnemy.ApplyVisualState` swaps
  whole GameObjects instead, so this is optional.
Test: does the knight walk-cycle play when Shield walks in? If yes, Shield is done.

### Charge Boss — controller **null** (`m_Controller: {fileID: 0}`)
**Broken.** No controller at all on its Animator = slides, no attack anim.
The Charge Boss uses the **MilitaryBot** sprite set (`Assets/NewEnemies/MilitaryBot/`).

**Fix:** build a controller from MilitaryBot frames (slice the sprite sheets per
`07`'s A2), make Idle/Walk/Attack/Death clips, wire the parameter contract, and
assign it to the Animator on the Charge Boss's **visual child** (the object with
the SpriteRenderer), not the root.

### Magician form 1 (wizard) — controller `Wizard.controller`
**OK.** Fully wired per issue #58. No action.

### Magician form 2 (demon) — no clips, no controller
**Missing entirely.** Frames exist:

| Folder | Frames | Clip | Loop |
|---|---|---|---|
| `BossDemonSlime/individual sprites/01_demon_idle` | 6 | `Demon_Idle.anim` | ✅ |
| `.../02_demon_walk` | 12 | `Demon_Walk.anim` | ✅ |
| `.../03_demon_cleave` | 15 | `Demon_Attack.anim` | ❌ |
| `.../04_demon_take_hit` | 5 | `Demon_Hurt.anim` (optional) | ❌ |
| `.../05_demon_death` | 22 | `Demon_Death.anim` | ❌ |

**Fix:** follow `07` Part C — create the four clips (Samples 10–12), build
`Demon.controller` (Demon_Walk = the "Run" state, Demon_Attack = "Attack1"),
attach to `Visual_Form2`. `MagicianBoss.RefreshAnimator()` picks it up on transform.

---

## Attacks (all enemies)
Do **not** use Animation Events (they fire into nothing from a child Animator →
`has no receiver` spam). Instead on each enemy's `AttackRange` child → `EnemyAttack`
→ tick **Use Timed Attack**, set **Attack Interval** ≈ attack clip length
(frames ÷ samples, e.g. 15 cleave frames ÷ 10 = 1.5s).

## Quick verification (what to look for)
- Legs/body cycle while walking in (not a frozen idle pose sliding).
- Switches to attack anim at the castle.
- No `has no receiver` errors in Console.
- Demon animates after the Magician transforms.
