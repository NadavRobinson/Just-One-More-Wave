# Just One More Wave

> Temporary README draft. `README.md` and `README_template.md` remain unchanged until the final project audit is complete.

Just One More Wave is an endless 2D castle-defense game. Aim from the castle, defeat increasingly dangerous enemy waves, choose upgrade cards between waves, recruit additional defenders, and invest earned gold in permanent upgrades. A run ends when the castle loses all its health.

## Team

- **Team name:** Group K
- **Project:** Just One More Wave
- **Participants:**
  - Daniel Cohen (GitHub: KoKaTiM1)
  - Nadav Robinson
  - Yuval Cohen
  - Sawsan Iyad (GitHub: sawsaniyad)
  - Yarden Ben-Tal

## Table of Contents

1. [Game Overview](#game-overview)
2. [How to Run the Project](#how-to-run-the-project)
3. [How to Play](#how-to-play)
4. [Controls](#controls)
5. [Objectives and Progression](#objectives-and-progression)
6. [Gameplay Mechanics and Features](#gameplay-mechanics-and-features)
7. [Menus, Settings, and Accessibility](#menus-settings-and-accessibility)
8. [Development Cheat Menu](#development-cheat-menu)
9. [Scenes and Project Structure](#scenes-and-project-structure)
10. [Credits and Asset Acknowledgements](#credits-and-asset-acknowledgements)
11. [System Requirements](#system-requirements)
12. [Known Issues and Troubleshooting](#known-issues-and-troubleshooting)
13. [Media](#media)
14. [Project Management](#project-management)

## Game Overview

- **Genre:** 2D endless castle defense / wave survival
- **Engine:** Unity 6 (`6000.0.40f1`), approved by the course instructor
- **Primary platform:** Windows
- **Input:** Mouse and keyboard
- **Goal:** Protect the castle for as many waves as possible.
- **Lose condition:** The run ends when castle health reaches zero.

Enemies advance from the left toward the castle. The player controls the aiming reticle and the Archer's attacks while additional fixed-position defenders automatically attack enemies in range. Each cleared wave presents upgrade cards and awards gold that can be used for permanent progression.

## How to Run the Project

### Open in Unity

1. Install [Git LFS](https://git-lfs.com/) and run:

   ```powershell
   git lfs install
   ```

2. Clone the repository:

   ```powershell
   git clone https://github.com/Azrieli-College-of-Engineering/student-choice-project-k.git
   cd student-choice-project-k
   git lfs pull
   ```

3. Open the repository folder as a Unity project using Unity `6000.0.40f1`.
4. Open `Assets/Scenes/MainMenu.unity`.
5. Enter Play Mode and select **Play**.

### Run a Build

1. Open the project in Unity.
2. Confirm these scenes are enabled in the build profile in this order:
   - `Assets/Scenes/MainMenu.unity`
   - `Assets/Scenes/SampleScene.unity`
3. Create the required platform build.
4. Launch the generated application.

> A downloadable build link and final tested platform list will be added before submission.

## How to Play

1. Select **Play** from the Main Menu.
2. Choose a starting defender. Until permanent defenders are purchased, only that chosen defender joins the run. Purchased defenders automatically join at their fixed castle positions.
3. Aim with the mouse and fire at enemies before they reach the castle.
4. Use unlocked abilities with `Q`, `W`, and `E`.
5. After clearing a wave, choose one of three upgrade cards.
6. Continue through increasingly difficult waves.
7. When the castle falls, the run ends and the earned progression is recorded.
8. Spend accumulated gold in the Main Menu **Shop** to unlock permanent upgrades and defenders for future runs.

## Controls

| Action | Input |
| --- | --- |
| Aim | Move the mouse |
| Fire Archer attack | Left Mouse Button |
| Freeze ability | `Q` after unlocking its card |
| Candy Shower ability | `W` after unlocking its card |
| Emotional Damage targeting | `E` after unlocking its card |
| Confirm Emotional Damage target | Left Mouse Button |
| Cancel Emotional Damage targeting | Right Mouse Button or `Escape` |
| Pause / resume | `Escape` or `P` |
| Select menus, cards, and defenders | Left Mouse Button |
| Toggle development cheat menu | `F1` in the Unity Editor or a Development Build |

## Objectives and Progression

### Main Objective

Survive for as many waves as possible while preventing enemies from destroying the castle.

### Run Progression

- Enemy count, health, damage, and spawn pressure increase as waves advance.
- Defeated enemies and completed waves award gold.
- Clearing a wave opens a three-card upgrade selection.
- Upgrade cards use weighted rarities: Common, Rare, Epic, Legendary, and special Mystic defender cards.
- Run upgrades last until the castle falls.

### Permanent Progression

Gold saved across runs can be spent in the Upgrade Shop on:

- Castle health upgrades
- Archer damage and range upgrades
- Gold reward multipliers
- Freeze cooldown and damage upgrades
- Permanent Archer, Soldier, Warrior, Wizard, and Bomber party unlocks
- A repeatable upgrade that allows future runs to start at a later wave

The Archer and the other defenders must first be discovered through their Mystic recruitment cards before becoming available through normal Shop progression.

## Gameplay Mechanics and Features

### 1. Mouse-Aimed Ranged Combat

The player aims with a crosshair and fires the Archer's projectiles toward the selected position.

### 2. Endless Wave System

Enemies spawn in waves and scale over time. The game has no final victory wave; the score is represented by survival progress and the highest/recent wave reached.

### 3. Castle Defense and Defeat State

Enemies damage the castle after reaching it. Castle health is shown on the HUD, and reaching zero opens the defeat flow with restart, Main Menu, and exit options.

### 4. Weighted Upgrade Cards

After each wave, the game randomly offers three upgrade cards. Rarity weights influence which upgrades appear, allowing each run to develop differently.

### 5. Active Ability Slots

- **Freeze (`Q`)** temporarily stops enemies and can gain damage through permanent upgrades.
- **Candy Shower (`W`)** rains animated candy across the battlefield and damages enemies in several waves.
- **Emotional Damage (`E`)** enters a targeting mode, drops large rainbow-styled 3D text on the selected area, damages and stuns enemies, and plays its dedicated sound effect at double speed.

### 6. Defender Roster

The Archer, Soldier, Warrior, Wizard, and Bomber occupy fixed castle positions. Defenders can be selected at the start, recruited temporarily through Mystic cards, or unlocked permanently in the Shop.

Each defender has a distinct attack presentation:

- Archer: arrows
- Soldier: egg projectiles
- Warrior: flying sword and shield
- Wizard: purple magic with an occasional fish projectile
- Bomber: bombs with an explosion impact

### 7. Economy and Permanent Upgrade Shop

Run gold, wave rewards, persistent currency, prerequisite-based upgrades, defender unlocks, and shop reset/refund behavior create progression across multiple runs.

### 8. Audio and Visual Feedback

The project includes background music, menu feedback, attack and ability sounds, enemy spawn/hit/death effects, panel transitions, upgrade presentation, and a dedicated settings menu.

## Menus, Settings, and Accessibility

### Main Menu

- Play
- How to Play
- Settings
- Upgrade Shop
- Credits
- Quit to Desktop

### Settings

- Master volume
- Music volume
- Sound-effects volume
- Fullscreen toggle

### Pause Menu

The pause menu stops gameplay and ability cooldown progression. It provides Resume, Restart, Settings, and Main Menu controls without allowing paused abilities to activate.

Pause remains available while choosing a starting defender or an upgrade card. The active selection is temporarily hidden while Pause or Settings owns the screen, then the same pending choices return when the player resumes. Gameplay remains stopped until the required defender or card selection is completed.

## Development Cheat Menu

Press `F1` in the Unity Editor or a Development Build to open the tabbed cheat menu. Game-speed controls remain available across tabs. The grouped testing controls include:

- Direct wave-number entry, plus/minus adjustment, next-wave start, enemy spawning, and clearing all active enemies
- Castle health editing and invincibility
- Persistent currency, Shop prerequisites, defender-card discovery, and permanent defender unlocks
- Ability unlocks and ability-value testing
- Forced upgrade-card selections by rarity
- Per-defender damage, attacks per second, and attack-range overrides for Archer, Soldier, Warrior, Wizard, and Bomber
- Per-enemy maximum health, attack damage, attack-animation speed, and movement-speed overrides for Skeleton and Fast enemies
- Individual type resets and a complete reset of active cheat overrides

Enemy health and damage overrides represent exact runtime values and can bypass normal wave scaling for reproducible tests. Clearing an override restores the correct value for the active wave.

The cheat menu is intended only for development and evaluation testing. Its implementation is conditionally compiled only in the Unity Editor or Development Builds, as required by the course instructions, and is absent from an ordinary Windows build.

The **Reset Shop** button is not a cheat. It is a normal player-facing Shop control that refunds all gold spent on permanent upgrades and clears those upgrades so the player can rebuild their progression tree.

## Scenes and Project Structure

The build currently contains two enabled scenes:

| Scene | Purpose |
| --- | --- |
| `Assets/Scenes/MainMenu.unity` | Main Menu, How to Play, Settings, Shop, and Credits |
| `Assets/Scenes/SampleScene.unity` | Core gameplay, waves, castle defense, upgrades, pause, and defeat flow |

Important gameplay code is organized under `Assets/Scripts/`. Third-party and project art/audio resources are stored under their corresponding directories in `Assets/`.

## Credits and Asset Acknowledgements

### Development Team

- **Daniel Cohen (KoKaTiM1)** — abilities and HUD integration, pause-behavior fixes, defender roster and attacks, Shop/cheat tools, Credits integration
- **Nadav Robinson** — Main Menu and How to Play, audio and effects systems, enemy/boss animations, hitboxes and health bars, plus combat and UI polish
- **Yuval Cohen** — crosshair shooting, settings and pause UI foundations, upgrade-card mechanics, enemy/boss work
- **Sawsan Iyad (sawsaniyad)** — endless defeat/lose condition (`GameFlowManager`, castle-death handling), styled defeat screen with button hover/press feedback, and the full screen-transition system (issue #9): scene fades via `ScreenFader` plus panel fade-in/out for the pause, settings, upgrade-card, and starter-selection menus (`UIPanelTransition`); also fixed the stale freeze-ability UI
- **Yarden Ben-Tal** — UI updates, layout improvements, and final interface polish

These role summaries are based on the repository issues and Git history and must receive final team approval before submission.

### Third-Party Assets and Tools

The following package identities, versions, and product IDs were extracted from their Unity `.meta` files. Usage was checked against the current scenes and prefabs.

| Asset/package | Creator and source | License | Local content used |
| --- | --- | --- | --- |
| [Hero Knight - Pixel Art](https://assetstore.unity.com/packages/2d/characters/hero-knight-pixel-art-165188), version 1.2, product ID 165188 | Sven Thole, Unity Asset Store | Standard Unity Asset Store EULA | Hero Knight sprite, prefab, animator, and color-swap material under `Assets/Hero Knight - Pixel Art/`; used by `FastEnemy.prefab` and game/menu presentation |
| [Free Simple 2D Cute Characters Pack](https://www.jovialgames.com/store/p/free-simple-2d-cute-characters-pack-9-characters-svg-prefabs), imported as **2D Simple Cute Characters Pack** version 1.0.0, product ID 371120 | Jovial Games | Standard Unity Asset Store EULA for the imported Asset Store copy | Archer, Soldier, Warrior, and Wizard prefabs plus Warrior weapon sprites under `Assets/Jovial Games/2D Simple Cute Characters/` |
| [Free 2D Mega Pack](https://assetstore.unity.com/packages/2d/free-2d-mega-pack-177430), version 1.0, product ID 177430 | Brackeys, Unity Asset Store | Standard Unity Asset Store EULA | Battlefield backgrounds/environment, Fireball, Fish, Magic Egg, and Click/Shot/Hit/Grunt sounds under `Assets/Brackeys/2D Mega Pack/` |
| **Animated Sceleton Warrior**, version 1.0, product ID 262058 | PONETI, imported from the Unity Asset Store | Standard Unity Asset Store EULA | Skeleton PSB artwork and animation controllers under `Assets/SceletonAnimated2D/`; used by `SkeletonEnemy.prefab` |
| [Free Castle 2D Game Assets](https://craftpix.net/freebies/free-castle-2d-game-assets/) | CraftPix | CraftPix Freebie License: royalty-free use in unlimited personal and commercial projects; modification and distribution inside a game are allowed, but redistribution of reusable source art is prohibited | `Assets/Background/2D_packge_art/png/Asset 21.png`, used as the castle artwork in Main Menu and gameplay |
| [Sofija](https://www.dafont.com/sofija.font) | Vladimir Nikolic, DaFont | Free for personal use; a separate license is required for commercial use | `Assets/Background/2D_packge_art/TXT/Sofija.ttf` is present in the imported source package but is not referenced by the project and is scheduled for removal before final submission |
| **Bow and Arrow - 2D**, version 1.0, product ID 61904 | Digital Ruby, LLC / Jeff Johnson; [Digital Ruby](https://www.digitalruby.com/); identity confirmed from the Unity `AssetOrigin` metadata and the package README | Imported Unity Asset Store asset; Standard Unity Asset Store EULA expected, but the importing team member/account should confirm the original marketplace license or receipt before submission | `Assets/Scripts/BowAndArrow/Textures/Arrow.png`; used by `Assets/Prefab/Arrow.prefab` for the player Archer and defender attacks |
| **TextMesh Pro and bundled font/emoji samples** | Unity Technologies; EmojiOne; Vernon Adams; Google/Ascender | Package notices include the SIL Open Font License 1.1, Apache License 2.0, and bundled EmojiOne attribution as applicable | Text rendering, Bangers, Roboto, Liberation Sans, and EmojiOne resources under `Assets/TextMesh Pro/` |
| [Emotional Damage Meme](https://www.myinstants.com/en/instant/emotional-damage-meme-74555/) | Underlying recording creator not identified on the source page; uploaded to Myinstants by user `metal_sonic`; downloaded and integrated by Daniel Cohen | No separate redistribution license was identified. Used as a brief excerpt in a noncommercial educational project submitted for instruction and examination; the team relies on fair use under Section 19 of Israel's Copyright Act, 2007. If the repository or build is distributed publicly beyond the course context, replace the recording with licensed/original audio or obtain permission. | `Assets/Resources/emotional-damage.mp3`; played at double speed by the Emotional Damage ability |
| **Evil Wizard**, product ID 168007 | LuizMelo, Unity Asset Store; identity from the Unity `AssetOrigin` metadata | Creative Commons Zero (CC0) per the bundled `License.txt`; free for commercial and non-commercial use | Wizard sprites, animation clip, and controller under `Assets/NewEnemies/EVil Wizard/`; used by `SupportEnemy.prefab` |
| **Evil Wizard 2**, product ID 284501 | LuizMelo, Unity Asset Store; identity from the Unity `AssetOrigin` metadata | Standard Unity Asset Store EULA | Wizard sprites and animations under `Assets/NewEnemies/Evil Wizard 2/`; used for the magician boss form in `MagicianBoss.prefab` |
| **Dark Fantasy - Popular Enemies (Free Sample)**, product ID 327389 | Unity Asset Store publisher (per `AssetOrigin` metadata); exact studio to be confirmed | Standard Unity Asset Store EULA | Goblin sprites, animations, and controller under `Assets/NewEnemies/Dark fantasy - popular enemies- Free Sample/`; used by `GoblinRushEnemy.prefab` |
| [Free Shield Knight Pixel Art](https://craftpix.net/) (KnightPixelArt) | CraftPix | CraftPix Freebie License (see bundled `License.txt`, `Font.txt`, `Patreon.txt`); royalty-free use in personal and commercial projects, redistribution of reusable source art prohibited | Knight sprites, shielded/unshielded animations, and controllers under `Assets/NewEnemies/KnightPixelArt/`; used by `ShieldEnemy.prefab` |
| **Demon Slime (FREE) boss sprites** | LuizMelo (itch.io free asset; identity from the `demon_slime_FREE_v1.0.aseprite` source file); to be confirmed by the importing team member | Free asset; the importing team member should confirm the exact license from the original download page before submission | Demon sprites under `Assets/NewEnemies/BossDemonSlime/`; used for the magician boss demon form in `MagicianBoss.prefab` |
| **Animated Dark Crystal** (frakassets) | frakassets (itch.io; identity from the `..._frakassets` folder/file names); to be confirmed by the importing team member | Free asset; the importing team member should confirm the exact license from the original download page before submission | Crystal sprite sheets under `Assets/NewEnemies/CrystalDark/`; used by `ChargeCrystal.prefab` |
| **Military Incursion Bot** sprite pack | Third-party sprite pack; no embedded `AssetOrigin`/license metadata, so the original author and source must be confirmed by the importing team member before submission | Unconfirmed; the importing team member should record the original source and license before submission | Robot body-part sprite sheets under `Assets/NewEnemies/MilitaryBot/`; used by `ChargeBoss.prefab` |

### Project-Created and Pending Asset Credits

- **AI-assisted artwork directed and integrated by Daniel Cohen using OpenAI image tools:** Freeze, Candy Shower and its individual candy sprites, Emotional Damage, and the Bomber character and bomb projectile were generated from Daniel's direction, then selected, separated or adapted as needed, imported, configured, and integrated into the Unity project by Daniel.
  - Freeze artwork: `Assets/Resources/FreezeOverlay.png`; used by the Freeze HUD/card presentation and the transparent overlay applied to frozen enemies.
  - Candy Shower artwork: `Assets/Resources/CandyShower.png` and the five falling-candy sprites under `Assets/Resources/CandyShowerCandies/`.
  - Emotional Damage artwork: `Assets/Resources/EmotionalDamage.png`; used by the ability HUD/card and rainbow impact presentation.
  - Bomber artwork and generated projectile: `Assets/Generated/Defenders/Bomber/Body.png`, `Head.png`, `Left_Foot.png`, `Right_Foot.png`, and `Bomb.png`; used to assemble the Bomber defender and the bomb projectile visual.
  - Other defender projectile visuals are not AI-generated: the Archer arrow is from Bow and Arrow - 2D, while the Wizard fish and Soldier egg come from Brackeys' Free 2D Mega Pack; their package credits appear above.
- **Project-created UI artwork:** `MenuGradient.png` and `Vignette.png` are project UI presentation assets.
- Enemy and boss artwork is covered by the audited Hero Knight, Brackeys, Animated Sceleton Warrior, Evil Wizard, Evil Wizard 2, Dark Fantasy Popular Enemies, Shield Knight (CraftPix), Demon Slime, Animated Dark Crystal, and Military Incursion Bot packages listed above. Existing card artwork is either project-created AI-assisted ability art or UI assembled by the project. Sources or licenses still marked "to be confirmed" above must be verified by the importing team member before final submission.
- Audio and music credits remain pending until the team supplies or verifies the source, creator, URL, and license for every file under `Assets/Audio/` and `Assets/Music/`.
- Before final submission, remove unused CraftPix AI/EPS/source files that are not required by the game so the repository retains only the licensed artwork actually used by the project.

## System Requirements

### Unity Project

- Unity `6000.0.40f1`
- Git `2.4` or newer
- Git LFS
- Enough storage for the repository, imported Unity Library, and generated build [MEASURE BEFORE SUBMISSION]

### Player Build

Final minimum and recommended specifications will be recorded after testing the Windows built version on the target machines.

## Known Issues and Troubleshooting

### Large assets appear missing after cloning

Install Git LFS and run:

```powershell
git lfs install
git lfs pull
```

### Unity opens the project with import errors

Confirm the project is opened with Unity `6000.0.40f1`, wait for the initial import to finish, and check that all LFS assets were downloaded.

### No game scene opens when Play is pressed

Confirm `MainMenu.unity` and `SampleScene.unity` are enabled in the build profile and that Main Menu is first.

### Final known issues

[COMPLETE AFTER THE FINAL CLEAN-CLONE, PLAYTHROUGH, AND BUILD TESTS]

## Media

### Gameplay Video

[ADD A 5–10 MINUTE NARRATED YOUTUBE VIDEO LINK]

The video should demonstrate:

- Main Menu, Settings, How to Play, Shop, and Credits
- Starting-defender selection
- Archer shooting and each additional defender
- Upgrade-card selection and rarity
- Freeze, Candy Shower, and Emotional Damage
- Gold rewards and permanent upgrades
- Pause behavior
- Castle defeat and restart/Main Menu flow
- A short explanation of the main Unity systems and project structure

### Screenshots

[ADD FINAL SCREENSHOTS AND COMMIT THEM UNDER A DOCUMENTATION/MEDIA DIRECTORY]

Recommended screenshots:

1. Main Menu
2. Core castle-defense gameplay
3. Upgrade-card selection
4. Defender roster and unique attacks
5. Ability effects
6. Permanent Upgrade Shop
7. Credits panel
8. Defeat screen

## Project Management

Development was tracked through GitHub issues, feature branches, commits, and pull requests. Team contributions and issue ownership are reflected in the repository history:

<https://github.com/Azrieli-College-of-Engineering/student-choice-project-k/issues>

## Version

- **Course project version:** `1.0`
- **Unity version:** `6000.0.40f1`
- **README draft created:** July 2026
- **Final evaluated build:** [ADD BEFORE SUBMISSION]
