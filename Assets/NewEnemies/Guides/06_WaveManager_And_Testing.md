# 06 — WaveManager wiring + full test plan

## Where to click

1. Open `Assets/Scenes/SampleScene`
2. Hierarchy → select **`WaveManager`**
3. Inspector → **Wave Manager (Script)**

---

## Enemy Prefab list (regulars)

Suggested final order:

| Element | Prefab | Appears from wave |
|---------|--------|-------------------|
| 0 | SkeletonEnemy | 1 |
| 1 | FastEnemy | 2 |
| 2 | GoblinRushEnemy | 3 |
| 3 | ShieldEnemy | 4 |
| 4 | SupportEnemy | 5 |

Code (not a separate Inspector field):

```csharp
availableEnemyTypes = Mathf.Clamp(waveNumber, 1, enemyPrefab.Length);
enemyRnd = Random.Range(0, availableEnemyTypes);
```

---

## Boss Prefab list

| Element | Prefab |
|---------|--------|
| 0 | ChargeBoss |
| 1 | MagicianBoss |

Spawns when `waveNumber % 10 == 0` and list not empty.  
One random boss + half normal enemy count.

---

## How to assign

1. Set **Size** of Enemy Prefab array to 5 (or your count)
2. Drag each prefab from **Project** into Element slots
3. Set Boss Prefabs Size to 2
4. Drag both bosses

---

## Full playtest checklist

### Regulars

- [ ] Wave 1: skeleton only (if Element 0)
- [ ] Later waves introduce fast → goblin → shield → support
- [ ] Goblin: 1 HP, Y wander, tower damage
- [ ] Shield: blue then red, speeds up after break
- [ ] Support: heals/buffs allies in radius, not bosses

### Boss waves (10 / 20 / …)

- [ ] Random Charge or Magician
- [ ] Charge: crystal + beam + interrupt
- [ ] Magician: summons + freeze disable + form 2

### Systems

- [ ] Wave completes only when all counted enemies dead (including summons)
- [ ] Crystal death does not steal a wave kill
- [ ] Upgrade UI still appears after waves
- [ ] No red Console spam

---

## Temporary testing tricks

| Goal | Trick |
|------|--------|
| Test goblin on wave 1 | Put Goblin in Element 0 temporarily |
| Test shield early | Element 0 = Shield temporarily |
| Test boss without wave 10 | Drag boss prefab into scene Hierarchy and Play |
| See attack logs | Console tab open |

Always **revert** temporary Element 0 changes before final play.

---

## Implementation order reminder

1. Goblin done → polish only if needed  
2. **Shield** (`02_…`) ← next  
3. Support (`03_…`)  
4. Charge boss + crystal (`04_…`) — temp art OK  
5. Magician (`05_…`)  
6. Final WaveManager pass (`06_…`)

Bring questions with: guide number + step + screenshot/error.
