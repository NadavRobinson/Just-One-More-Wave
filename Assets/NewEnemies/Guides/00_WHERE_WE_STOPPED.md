# Where we stopped + enemy roadmap

Branch: `feature/new-enemies-and-bosses`

## Status right now

| Unit | Status | Art source |
|------|--------|------------|
| **GoblinRushEnemy** | Mostly done (visual, Y wander, tower damage via timed attack) | Dark Fantasy Goblin |
| **Skeleton / FastEnemy** | Already in game | Existing prefabs |
| **ShieldEnemy** | Scripts ready, prefab **not finished** | `Assets/NewEnemies/KnightPixelArt` (from your zip) |
| **SupportEnemy** | Scripts ready, prefab **not finished** | `Assets/NewEnemies/EVil Wizard` |
| **ChargeBoss** | Scripts ready, prefab **not finished**, **you still need a big knight/robot body art** | Temporary: Brackeys Brute / Hero Knight + crystal |
| **MagicianBoss** | Scripts ready, prefab **not finished** | Form 1: Evil Wizard 2 · Form 2: BossDemonSlime · Summons: Dark Fantasy Skeleton |

## What the code already does

Scripts in `Assets/Scripts/`:

- `PlayerMovement` — move right + optional Y wander (goblin)
- `EnemyHealth` — HP, freeze, wave gold, shield routing
- `EnemyAttack` — tower damage (timed attack + optional anim events)
- `ShieldEnemy` — shield bar, 20% less tower damage, speed up when broken, spell bypass
- `SupportEnemy` — heal + speed buff allies (not bosses)
- `ChargeBoss` — random crystal + progress beam + massive tower hit
- `MagicianBoss` — disable freeze, summon skeletons, form 2 beast trample
- `WaveManager` — boss every 10 waves; enemy types unlock by list index vs wave number

## Recommended build order

1. Finish goblin polish if needed → guide `01_GoblinRushEnemy.md`
2. **ShieldEnemy** → `02_ShieldEnemy.md` ← start here next
3. **SupportEnemy** → `03_SupportEnemy.md`
4. **ChargeBoss** + crystal → `04_ChargeBoss.md` (temp art OK)
5. **MagicianBoss** → `05_MagicianBoss.md`
6. Wire all into WaveManager → `06_WaveManager_And_Testing.md`

## Unity windows (quick map)

| Window | Use |
|--------|-----|
| **Project** | Files (prefabs, art, scripts) |
| **Hierarchy** | Objects in open scene / prefab |
| **Inspector** | Settings of selected object |
| **Scene** | Edit view |
| **Game** | Play view |
| **Console** | Errors / logs |

## How enemy unlock order works (not a named field)

In `WaveManager.cs` (spawn loop):

```csharp
availableEnemyTypes = Mathf.Clamp(waveNumber, 1, enemyPrefab.Length);
enemyRnd = Random.Range(0, availableEnemyTypes);
```

| Wave | Can spawn |
|------|-----------|
| 1 | Element 0 only |
| 2 | Element 0–1 |
| 3 | Element 0–2 |
| … | up to full list |

**Bosses:** waves 10, 20, 30… pick random from **Boss Prefabs**.

## Assets imported for you

From your Downloads zips (extracted into the project):

- `Assets/NewEnemies/KnightPixelArt/` — shield knight (Knight_1 / 2 / 3, Defend/Protect sheets)
- `Assets/NewEnemies/BossDemonSlime/` — magician form 2 beast

Already in project:

- `Assets/NewEnemies/EVil Wizard/` — support
- `Assets/NewEnemies/Evil Wizard 2/` — magician form 1
- `Assets/NewEnemies/Dark fantasy.../Goblin` — goblin
- `Assets/NewEnemies/Dark fantasy.../Skeleton` — summons

## Charge boss art gap

You said charge boss is the only missing visual. Until you find one:

- Body: Brackeys `Characters/Fantasy/Brute.png` or scaled Hero Knight
- Crystal: Brackeys `Items & Icons` Diamond / SoulFragment / Ring

Replace later without changing scripts.

## When you get stuck

Message with:

1. Which guide number (e.g. 02 Shield)
2. Which step number
3. What you see vs expected
4. Console red errors if any
5. Screenshot if helpful
