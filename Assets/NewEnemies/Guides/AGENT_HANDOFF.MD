Project / branch

• Repo: Unity team tower-defense style game
• Path: C:\DEV\YEAR_4\student-choice-project-k
• Branch: feature/new-enemies-and-bosses
• Gameplay scene: Assets/Scenes/SampleScene.unity
• Guides (human-oriented): Assets/NewEnemies/Guides/ (00–06)

───

Game design goals

Regular enemies (in addition to existing Skeleton + FastEnemy)

┌─────────┬──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┐
│ Enemy   │ Behavior                                                                                                                                                                         │
├─────────┼──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ Goblin  │ Fast, 1 HP (one-shot), occasional Y wander (not always, slower than X)                                                                                                           │
├─────────┼──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ Shield  │ Slow tank; separate shield HP; 20% less tower damage while shielded; shield absorbs tower hits first; spells bypass shield (hit HP; can die with shield left); when shield       │
│         │ breaks → visual swap + speed up                                                                                                                                                  │
├─────────┼──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ Support │ Heals + speed-buffs nearby regulars every few seconds; never buffs bosses                                                                                                        │
└─────────┴──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┘

Bosses (random one every 10 waves)

┌─────────────────────┬─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┐
│ Boss                │ Behavior                                                                                                                                                │
├─────────────────────┼─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ Charge boss (robot) │ Every ~20s charges; spawns crystal at random map position; progress beam crystal→boss; destroy crystal to interrupt; else massive castle damage         │
├─────────────────────┼─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ Magician boss       │ Form 1: disable freeze ability only (not main fire) + summon skeletons. Form 2 (~50% HP): beast form, fast, high damage, tramples regulars (not bosses) │
└─────────────────────┴─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┘

───

Code already implemented (do not re-invent)

┌──────────────────┬───────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┐
│ Script           │ Role                                                                                                                                          │
├──────────────────┼───────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ PlayerMovement   │ Move right; optional Y wander; unfreezes Y when wander on                                                                                     │
├──────────────────┼───────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ EnemyHealth      │ HP, freeze, wave gold; reportDeathToWaveManager; routes tower dmg through shield; TakeDamage(amount, DamageSourceType)                        │
├──────────────────┼───────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ DamageSourceType │ Tower / Spell / True                                                                                                                          │
├──────────────────┼───────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ EnemyAttack      │ Tower damage; useTimedAttack (needed when anim has no events)                                                                                 │
├──────────────────┼───────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ ShieldEnemy      │ Shield absorb + 20% tower reduction + speed on break + visual swap                                                                            │
├──────────────────┼───────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ SupportEnemy     │ Heal/buff radius; skips BossBase                                                                                                              │
├──────────────────┼───────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ BossBase         │ Boss marker                                                                                                                                   │
├──────────────────┼───────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ ChargeBoss       │ Crystal spawn, LineRenderer progress beam, interrupt, castle beam dmg                                                                         │
├──────────────────┼───────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ MagicianBoss     │ Summons + freeze disable + form2 speed/dmg + trample; WaveManager.RegisterExternalEnemy for summons                                           │
├──────────────────┼───────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ WaveManager      │ Boss every waveNumber % 10 == 0; bossPrefabs[]; unlock types via Mathf.Clamp(waveNumber, 1, enemyPrefab.Length)                               │
├──────────────────┼───────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ Also present     │ DemonSlimeBoss.cs, BossHealthBarUI.cs, BossWaveAnnouncement.cs, Assets/Editor/BossPrefabGenerator.cs (optional/extra — verify before relying) │
└──────────────────┴───────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┘

Damage rules: arrows/projectiles = Tower; freeze DoT = Spell (bypasses shield).

───

Prefabs / assets status

Working / mostly done

┌──────────────────────────────────────────┬────────────────────────────────────────────────────────────────────────────────────────────────────┐
│ Prefab                                   │ Notes                                                                                              │
├──────────────────────────────────────────┼────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ Assets/NewEnemies/GoblinRushEnemy.prefab │ Goblin rush — treat as done unless bugs                                                            │
├──────────────────────────────────────────┼────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ Assets/NewEnemies/ShieldEnemy.prefab     │ Has ShieldEnemy, dual visuals, shield bar                                                          │
├──────────────────────────────────────────┼────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ Assets/NewEnemies/SupportEnemy.prefab    │ Has support visual                                                                                 │
├──────────────────────────────────────────┼────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ Assets/NewEnemies/ChargeCrystal.prefab   │ Exists; Tag Enemy; reportDeathToWaveManager: 0 ✅                                                  │
├──────────────────────────────────────────┼────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ Assets/NewEnemies/ChargeBoss.prefab      │ Has BossBase + ChargeBoss; crystalPrefab assigned ✅; multi-part robot visuals from Robot Pieces_* │
└──────────────────────────────────────────┴────────────────────────────────────────────────────────────────────────────────────────────────────┘

Broken / ignore / unfinished

┌────────────────────────────────────────────┬──────────────────────────────────────────────────────────────┐
│ Prefab                                     │ Problem                                                      │
├────────────────────────────────────────────┼──────────────────────────────────────────────────────────────┤
│ RobotBoss.prefab                           │ Still a goblin clone — ignore                                │
├────────────────────────────────────────────┼──────────────────────────────────────────────────────────────┤
│ WizardBoss.prefab / WizardBossDemon.prefab │ Likely incomplete goblin-style clones — rebuild for Magician │
├────────────────────────────────────────────┼──────────────────────────────────────────────────────────────┤
│ WaveManager bossPrefabs: []                │ Empty — bosses never spawn on waves 10/20/…                  │
└────────────────────────────────────────────┴──────────────────────────────────────────────────────────────┘

Art folders

┌───────────────────────────────────┬──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┐
│ Path                              │ Use                                                                                                                                          │
├───────────────────────────────────┼──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ Assets/NewEnemies/MilitaryBot/    │ Charge robot (Elthen). Full sheet already sliced. Parts: Chest/Arms/Legs/Robot Pieces. Death Beam + Death Beam Spawn sheets for optional VFX │
├───────────────────────────────────┼──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ Assets/NewEnemies/CrystalDark/    │ Dark crystal sheets (sliced)                                                                                                                 │
├───────────────────────────────────┼──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ Assets/NewEnemies/KnightPixelArt/ │ Shield knight                                                                                                                                │
├───────────────────────────────────┼──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ Assets/NewEnemies/EVil Wizard/    │ Support                                                                                                                                      │
├───────────────────────────────────┼──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ Assets/NewEnemies/Evil Wizard 2/  │ Magician form 1                                                                                                                              │
├───────────────────────────────────┼──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ Assets/NewEnemies/BossDemonSlime/ │ Magician form 2                                                                                                                              │
├───────────────────────────────────┼──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┤
│ Dark Fantasy Goblin/Skeleton      │ Goblin + summon art                                                                                                                          │
└───────────────────────────────────┴──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────┘

Robot note: Body is intentionally multi-part (Robot Pieces_0..4 on ChargeBoss). Death Beam art is polish only for v1 — ChargeBoss already draws a progress LineRenderer and applies castle damage in code. Optional later: play Death Beam sprites on successful charge.

───

Known bugs to fix first (ChargeBoss path)

From prefab inspection:

1. ChargeBoss → EnemyHealth reportDeathToWaveManager: 0
   • Must be 1 / checked. Boss must count toward wave clear.
2. ChargeCrystal → maxHealth: 30
   • Way too tanky. Set to 3–4.
3. bossPrefabs empty in SampleScene WaveManager — assign ChargeBoss (and Magician when ready).
4. Verify ChargeBoss root: Tag Enemy, layer Enemy, collider, AttackRange + timed attack, scale/size OK vs tower.
5. Crystal must stay reportDeathToWaveManager: false.

Suggested test: drag ChargeBoss into SampleScene, Play, wait firstChargeDelay (~8s), shoot crystal, confirm interrupt vs castle damage.

───

WaveManager wiring (SampleScene)

Current regulars (GUIDs): roughly Support, Shield, Goblin, Skeleton, Fast — order may not match intended unlock curve.

Intended unlock (array index vs wave):

availableEnemyTypes = Clamp(waveNumber, 1, enemyPrefab.Length)

Suggested final lists:

Enemy Prefab

┌─────────┬─────────────────┐
│ Element │ Prefab          │
├─────────┼─────────────────┤
│ 0       │ SkeletonEnemy   │
├─────────┼─────────────────┤
│ 1       │ FastEnemy       │
├─────────┼─────────────────┤
│ 2       │ GoblinRushEnemy │
├─────────┼─────────────────┤
│ 3       │ ShieldEnemy     │
├─────────┼─────────────────┤
│ 4       │ SupportEnemy    │
└─────────┴─────────────────┘

Boss Prefab

┌─────────┬───────────────────────────┐
│ Element │ Prefab                    │
├─────────┼───────────────────────────┤
│ 0       │ ChargeBoss                │
├─────────┼───────────────────────────┤
│ 1       │ MagicianBoss (when ready) │
└─────────┴───────────────────────────┘

───

Remaining work (priority order)

P0 — Finish Charge boss pipeline

1. Fix ChargeBoss reportDeathToWaveManager = true
2. Fix ChargeCrystal HP to 3–4
3. Scene-test charge / crystal / beam / interrupt / fail damage
4. Wire ChargeBoss into WaveManager bossPrefabs
5. Optional: use Death Beam sheets as beamImpactPrefab or charge-complete VFX (not required for mechanic)

P1 — Magician boss

1. Build real Magician prefab (not WizardBoss goblin clone)
2. Form1 visual: Evil Wizard 2
3. Form2 visual: BossDemonSlime (swap on transform — may need small script fields if missing)
4. skeletonPrefab = gameplay SkeletonEnemy (with EnemyHealth reporting death)
5. Add to bossPrefabs[1]
6. Test summons wave registration, freeze disable, form2 trample

P2 — Regulars polish

1. Confirm Shield/Support/Goblin in play
2. Reorder WaveManager enemy list
3. Delete or quarantine dead prefabs (RobotBoss, bad Wizard clones)

P3 — Commit hygiene

Many NewEnemies assets/prefabs are still untracked. Commit feature work on feature/new-enemies-and-bosses when stable (user must request commits).

───

Agent constraints

• User is Unity beginner — prefer Inspector steps; avoid opaque prefab YAML unless necessary.
• Prefer duplicate existing working enemy prefabs (Skeleton/EnemyBase pattern) over building from zero.
• Enemies without anim events need EnemyAttack.useTimedAttack = true.
• Do not install Spine for FiveFinger (demo scripts stubbed; not used for gameplay).
• Crystal death must never call wave OnEnemyDied.
• Magician summons must use RegisterExternalEnemy.

───

Quick “done” checklist

• [ ] Goblin: 1 HP, Y wander, tower damage
• [ ] Shield: blue then red, speed after break, spell bypass
• [ ] Support: heal/buff non-bosses
• [ ] ChargeBoss: crystal + beam + interrupt/fail; wave death reported
• [ ] MagicianBoss: disable freeze, summons, form2 trample
• [ ] WaveManager: full enemy list + both bosses
• [ ] Boss waves 10/20 work; no Console spam

───

Safest next action for agent

1. Open ChargeBoss.prefab + ChargeCrystal.prefab
2. Apply the two critical fixes (boss reports death; crystal HP 3–4)
3. Playtest charge loop in SampleScene
4. Assign ChargeBoss to WaveManager bossPrefabs
5. Then Magician boss