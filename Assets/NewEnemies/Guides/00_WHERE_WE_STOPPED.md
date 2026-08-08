# Where we stopped + enemy roadmap

Branch: `feature/new-enemies-and-bosses`

## Status (updated)

| Unit | Status | Art / prefab |
|------|--------|----------------|
| **GoblinRushEnemy** | Done-ish | `GoblinRushEnemy.prefab` |
| **ShieldEnemy** | Prefab exists | `ShieldEnemy.prefab` + KnightPixelArt |
| **SupportEnemy** | Prefab exists | `SupportEnemy.prefab` + EVil Wizard |
| **Skeleton / FastEnemy** | Old game enemies | `Assets/Prefab/` |
| **ChargeBoss** | **NEXT — rebuild with robot + crystal** | MilitaryBot + CrystalDark (imported). Old `RobotBoss.prefab` is still a goblin clone — do **not** trust it |
| **MagicianBoss** | Prefabs started (`WizardBoss`, `WizardBossDemon`) | Evil Wizard 2 + BossDemonSlime |
| **WaveManager** | Regulars partly wired; **Boss Prefabs empty** | SampleScene |

## Assets in project

| Folder | Use |
|--------|-----|
| `MilitaryBot/` | Charge boss robot (Elthen) |
| `CrystalDark/` | Charge weak-point crystal |
| `KnightPixelArt/` | Shield enemy |
| `EVil Wizard/` | Support |
| `Evil Wizard 2/` | Magician form 1 |
| `BossDemonSlime/` | Magician form 2 |
| `Dark fantasy.../Goblin` | Goblin |
| `Dark fantasy.../Skeleton` | Summons art |

## Build order now

1. ~~Goblin~~  
2. Shield / Support — polish if needed  
3. **ChargeCrystal + ChargeBoss** ← **you are here** → guide `04_ChargeBoss.md`  
4. Magician boss → `05_MagicianBoss.md`  
5. Wire bosses into WaveManager → `06_WaveManager_And_Testing.md`

## WaveManager note

Enemy list is already mixed (Support, Shield, Goblin, Skeleton, Fast).  
**Boss Prefabs is still empty** — charge + magician must be assigned for waves 10/20/…

Unlock order still = array index vs wave number in `WaveManager.cs` (`Mathf.Clamp(waveNumber, …)`).
