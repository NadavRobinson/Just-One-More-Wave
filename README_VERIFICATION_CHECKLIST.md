# README Finalization and Submission Verification

> Temporary audit file. Do not replace `README.md` or delete `README_template.md` until every blocking item below is verified.

Items derived directly from `instructions.md`, the starter `README.md`, or `README_template.md` are submission requirements. The gameplay regression and UI-layout sections are project-specific quality checks that support the rubric; they are not separate submission documents.

## Files and Replacement Plan

- [x] Keep the current starter `README.md` unchanged during drafting.
- [x] Keep the supplied `README_template.md` unchanged for requirement comparison.
- [x] Build the proposed final content in `README_DRAFT.md`.
- [ ] Review `README_DRAFT.md` with every team member.
- [ ] Resolve every `[VERIFY ...]`, `[ADD ...]`, `[MEASURE ...]`, and `[COMPLETE ...]` marker.
- [ ] Replace `README.md` with the approved draft only after final verification.
- [ ] Remove `README_DRAFT.md` and this checklist after the approved content becomes `README.md`.
- [ ] Decide whether the supplied `README_template.md` should be removed at final submission or retained as course reference.

## Required README Template Sections

- [x] Team and participant section exists in the draft.
- [x] Game overview includes genre, engine, platform, objective, and setting.
- [x] How to Play contains a complete run flow.
- [x] Controls document mouse, abilities, pause, targeting cancellation, and development cheats.
- [x] Objectives and endless survival goal are explained.
- [x] At least five gameplay mechanics are described.
- [x] System Requirements section exists.
- [x] Known Issues and Troubleshooting section exists.
- [x] Credits and external asset acknowledgements section exists.
- [x] Media section exists.
- [x] Version and Unity version are documented.
- [ ] Add the final update date and an appropriate team contact method, as requested by the supplied template.
- [ ] Insert the final 5–10 minute narrated YouTube video.
- [ ] Insert final screenshots with valid repository-relative image links.

## Facts Requiring Team Confirmation

- [x] Confirm the official team name: Group K, as assigned by the instructor.
- [x] Confirm the full name to display for KoKaTiM1: Daniel Cohen.
- [x] Add Yarden Ben-Tal as the fifth team participant.
- [ ] Confirm the final spelling and preferred display name for every participant.
- [ ] Approve the contribution summary for each participant.
- [x] Add Yarden Ben-Tal's responsibility: UI updates, layout improvements, and final interface polish.
- [x] Confirm Windows as the primary submission build target.
- [x] Use `1.0` as the course project version, matching Unity's current bundle version.
- [x] Windows is the submission target. A WebGL build is not planned unless the instructor explicitly requests one.
- [x] Confirm Mystic defender discovery flow: finding a defender's Mystic card makes that defender available in the Shop.
- [x] Confirm instructor permission to submit with Unity `6000.0.40f1`; the team has received approval to use Unity 6.
- [x] Restrict the Cheat Manager with `#if UNITY_EDITOR || DEVELOPMENT_BUILD`, so F1 testing controls compile only in the Unity Editor and Development Builds.
- [x] Document Shop reset/refund as a normal player-facing control, not a tester-only cheat.

## Asset and License Audit

For every external asset, record the asset name, creator/publisher, source URL, license, and the files/folders where it is used.

- [x] Digital Ruby / Jeff Johnson Bow and Arrow Asset has a bundled readme and copyright notice.
- [x] CraftPix package includes a stored license URL and its used castle file was traced to `Assets/Background/2D_packge_art/png/Asset 21.png`.
- [x] Re-scan all 136 CraftPix package GUIDs outside the package: only `png/Asset 21.png` is referenced, by `MainMenu.unity` and `SampleScene.unity`; the AI, EPS, other PNG, and Sofija font files are unused by the current project.
- [x] Sofija font source and usage restriction were verified: free for personal use, with a separate commercial license required.
- [x] TextMesh Pro, EmojiOne, and Roboto bundled attribution files were identified.
- [x] Verify Jovial Games package metadata: `2D Simple Cute Characters Pack` 1.0.0, product ID 371120, and document its current official pack page.
- [x] Verify Brackeys package metadata and official source: `Free 2D Mega Pack` 1.0, product ID 177430.
- [x] Audit `Assets/Hero Knight - Pixel Art`: version 1.2, product ID 165188, with current scene/prefab usage documented.
- [x] Remove the unused `Assets/Phoenix3D` package after confirming none of its 180 Unity GUIDs were referenced outside the package.
- [x] Audit `Assets/SceletonAnimated2D`: `Animated Sceleton Warrior` 1.0, product ID 262058, used by `SkeletonEnemy.prefab`.
- [ ] Audit every file under `Assets/Audio` and `Assets/Music`.
- [x] Verify the castle source and license: CraftPix `Free Castle 2D Game Assets`, under the CraftPix Freebie License.
- [x] Audit current enemy, card, and UI artwork: existing third-party enemy sources are covered, ability/card art is project-created and AI-assisted, and additional enemy/boss credits are pending with that in-progress content.
- [x] Label Daniel Cohen's AI-assisted project artwork with exact paths: Freeze, Candy Shower/candies, Emotional Damage, and the Bomber character/bomb projectile were generated with OpenAI image tools and integrated by Daniel.
- [x] Trace the Emotional Damage MP3 to its Myinstants download page and uploader; document the team's reliance on educational fair use under Section 19 of Israel's Copyright Act for the restricted, noncommercial course submission.
- [x] Confirm the current submission is restricted to the private GitHub Classroom repository and noncommercial course evaluation. If the repository or build is distributed publicly later, replace `Assets/Resources/emotional-damage.mp3` with original/licensed audio or obtain documented permission.
- [x] Remove unused third-party packages or document why each retained dependency is necessary. Phoenix3D was removed; every retained package and its current project usage are documented in `README_DRAFT.md`.
- [ ] Remove unused CraftPix AI/EPS/PNG source files before final submission, retaining only the castle PNG assets actually required by the game and their attribution/license notes.

## Repository and Clean-Clone Verification

- [x] Merge all approved feature branches into `main`. The remaining unmerged remote `feature/pause-menu-issue-4` branch has no PR and is not an approved submission change; its pause functionality is already present through merged work.
- [ ] Confirm the final evaluated commit is on `main`.
- [ ] Confirm `git status` is clean except for deliberately ignored local files.
- [x] Confirm no relevant untracked assets or `.meta` files are missing.
- [x] Run `git lfs status` and confirm large binary assets are tracked correctly. Preliminary verification on current `main` found no LFS objects waiting to be committed or pushed; repeat after the final boss/UI merges.
- [x] Clone the repository into a fresh directory or a second machine. A team member completed a preliminary clean clone of the current project; repeat for the final evaluated commit.
- [x] Run `git lfs pull` in the fresh clone. Completed during the preliminary team clean-clone test.
- [x] Open the fresh clone with Unity `6000.0.40f1`. The preliminary clean clone opened successfully.
- [x] Confirm there are no compile errors, missing scripts, missing prefabs, missing materials, or broken serialized references. None were reported in the preliminary clean-clone verification.
- [x] Confirm unused optional packages are not required to open or build the project. The clean clone worked after removal of the unused Phoenix3D package.
- [x] Confirm no build output, `Library`, `Temp`, or other generated folders are committed.

## Scene and Build Verification

- [x] `Assets/Scenes/MainMenu.unity` is enabled first in the build settings.
- [x] `Assets/Scenes/SampleScene.unity` is enabled as the gameplay scene.
- [x] Confirm the project has the required minimum of two distinct scenes: Main Menu and gameplay.
- [x] Change the Unity product name to `Just One More Wave`.
- [x] Confirm the Unity bundle version matches the documented course project version (`1.0`).
- [ ] After the bosses and final UI are complete, create a Windows non-development build from the final `main` commit using **File → Build Profiles → Windows → Build and Run**, with **Development Build** disabled.
- [x] Use Windows as the final build target; WebGL is not required unless the instructor explicitly requests it.
- [ ] Launch and play the Windows built version.
- [ ] Confirm the game works in both the Unity Editor and the Windows build.
- [ ] Verify Play loads gameplay from Main Menu.
- [ ] Verify Main Menu, Settings, Shop, Credits, and How to Play.
- [ ] Verify pause, resume, restart, Settings, and exit-to-Main-Menu flows.
- [ ] Verify Exit quits the built application.
- [ ] Verify Exit safely stops Play Mode when tested in the Unity Editor.
- [ ] Verify the complete game loop from run start through castle defeat.
- [ ] Confirm a normal demonstrated run fits the expected 5–15 minute course-project duration, or document the endless-game interpretation.
- [ ] Record final build size and minimum/recommended machine specifications.

## Gameplay Regression Checklist

- [x] Starting-defender selection works for every defender.
- [ ] Verify an unowned Archer does not automatically join when another starting defender is chosen; after the Archer Shop purchase, it joins future runs at its fixed tower position.
- [ ] Verify the Archer Mystic card recruits Sawsan for the current run and reveals the Archer purchase in the Shop.
- [x] Archer arrows display and damage enemies.
- [x] Soldier egg projectiles display and damage enemies.
- [x] Warrior sword/shield projectiles display and damage enemies.
- [x] Wizard purple magic and rare fish projectiles display and damage enemies.
- [x] Bomber bombs display and create an impact explosion.
- [x] Fixed defender positions and attack ranges work at all castle heights.
- [x] Freeze unlock, cooldown, visuals, and damage upgrades work.
- [x] Candy Shower unlock, falling candy, damage, cooldown, and final-enemy transition work.
- [x] Emotional Damage unlock, targeting, cancellation, rainbow text, stun/damage, cooldown, and double-speed sound work.
- [x] Ability cooldowns stop while paused.
- [x] Abilities cannot be used from Main Menu or pause overlays.
- [x] Upgrade selection blocks gameplay and resumes the next wave correctly.
- [x] Common, Rare, Epic, Legendary, and Mystic card behavior works.
- [x] Temporary defender recruitment lasts only for the current run.
- [x] Permanent defender Shop unlocks persist across runs.
- [x] Shop purchases, prerequisites, currency display, reset, and refunds were verified by the team.
- [x] Persistent gold, Shop upgrades, and unlocked defenders survive returning to Main Menu and restarting the application.
- [x] Reset Shop clears permanent upgrades and refunds the expected gold after restarting the application.
- [x] Cheat-menu currency, Shop unlock, defender unlock, ability, wave, castle, and speed controls work.
- [x] Castle health, defeat presentation, rewards, restart, and Main Menu return work.
- [x] Confirm at least two objects or characters use Unity animation systems as required.
- [x] Confirm at least three interaction types are demonstrable: mouse/keyboard player input, 2D collision/trigger detection, and event-driven UI, animation, enemy-death, and wave-progression callbacks are implemented.
- [x] Confirm at least ten distinct visual/audio assets are present and correctly referenced. The current gameplay scenes and prefabs directly reference more than 26 package assets, before counting project-created ability, defender, UI, and dynamically loaded Resource assets.
- [x] Disable the legacy `Background Music` AudioSource in `SampleScene`; gameplay music now comes only from `MusicPlayer` through `AudioManager` and `MainMixer`.
- [x] Verify Master, Music, and SFX sliders update audio immediately from both Main Menu Settings and in-game Settings, then persist across scene changes and restart. Verified by the team in both Settings screens.
- [x] Play long enough to check for repeated console errors, warning spam, major performance problems, uncontrolled spawning, memory leaks, or accumulating unused GameObjects. The completed Windows playthrough and recent Player log showed no repeated runtime errors or obvious accumulation problems; repeat after final boss/UI integration.
- [x] Repeat scene transitions and restarts to confirm persistent managers are not duplicated and game state resets correctly. Team testing found no duplicate persistent managers; repeat once on the final evaluated build.

## UI Layout Verification

In the Windows built version, verify:

- [ ] Main Menu buttons and Credits button remain on-screen.
- [ ] Settings controls remain within the panel.
- [ ] Shop upgrade tree, defender row, Back, and Reset buttons remain visible.
- [ ] Credits content scrolls and the Back button remains accessible.
- [ ] Starting-defender selection fits.
- [ ] Gameplay HUD, ability slots, pause menu, card selection, and defeat screen fit.
- [ ] No button, label, tooltip, or panel overlaps another required control.

## Final Media Verification

- [ ] Record a narrated gameplay/project video between 5 and 10 minutes.
- [ ] Upload the final video to YouTube with an accessible link.
- [ ] Capture screenshots from the final Windows built version.
- [ ] Store screenshots in a clearly named documentation/media directory.
- [ ] Use descriptive image alt text in the final README.
- [ ] Verify every image and video link from GitHub after pushing.

## Official Submission Verification

- [x] Confirm this is the official team repository created by GitHub Classroom; do not fork, import, rename, delete, change visibility, detach it, or delete `main`.
- [x] Confirm every approved change is merged into `main`; only `main` or `master` is evaluated. The unapproved `feature/pause-menu-issue-4` branch has no PR and is excluded from the evaluated changes.
- [x] Confirm all team members are assigned to the correct Moodle group.
- [ ] Agree which single group member will submit so another submission does not overwrite it.
- [ ] Submit the official GitHub Classroom repository URL in Moodle.
- [ ] Verify the repository deadline and final commit timestamp before submission.
- [ ] Open the final `README.md` on GitHub and verify its formatting, screenshots, video link, controls, setup instructions, credits, and debug-feature documentation.

## Final README Promotion

Only after every blocking item above is complete:

1. Copy the approved contents of `README_DRAFT.md` into `README.md`.
2. Remove all temporary warnings and placeholder markers.
3. Remove `README_DRAFT.md` and `README_VERIFICATION_CHECKLIST.md`.
4. Decide whether to remove `README_template.md`.
5. Commit the final documentation and verify the rendered README on GitHub.
