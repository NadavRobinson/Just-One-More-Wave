# README Finalization and Submission Verification

> Temporary audit file. Do not replace `README.md` or delete `README_template.md` until every blocking item below is verified.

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
- [ ] Insert the final 5–10 minute narrated YouTube video.
- [ ] Insert final screenshots with valid repository-relative image links.

## Facts Requiring Team Confirmation

- [ ] Confirm the official team name.
- [ ] Confirm the full name to display for KoKaTiM1.
- [ ] Confirm the final spelling and preferred display name for every participant.
- [ ] Approve the contribution summary for each participant.
- [ ] Confirm Windows is the submission build target and list any additional supported targets.
- [ ] Confirm the final release version number.
- [ ] Confirm whether Mystic defender cards must be discovered before their Shop unlock becomes available.
- [ ] Confirm the F1 cheat menu is unavailable in normal non-development builds.
- [ ] Confirm whether the Shop reset/refund control should be documented for players or only testers.

## Asset and License Audit

For every external asset, record the asset name, creator/publisher, source URL, license, and the files/folders where it is used.

- [x] Digital Ruby / Jeff Johnson Bow and Arrow Asset has a bundled readme and copyright notice.
- [x] CraftPix package includes stored license/source references.
- [x] Sofija font source is stored with the background package.
- [x] TextMesh Pro, EmojiOne, and Roboto bundled attribution files were identified.
- [ ] Verify the exact Jovial Games package title, source URL, and license.
- [ ] Verify the exact Brackeys package title, source URL, and license.
- [ ] Audit `Assets/Hero Knight - Pixel Art`.
- [ ] Audit `Assets/Phoenix3D`.
- [ ] Audit `Assets/SceletonAnimated2D`.
- [ ] Audit every file under `Assets/Audio` and `Assets/Music`.
- [ ] Identify the source/license for all enemy, castle, background, card, and UI artwork.
- [ ] Label AI-generated/project-generated images appropriately if required by the course.
- [ ] Remove unused third-party packages or document why each retained dependency is necessary.

## Repository and Clean-Clone Verification

- [ ] Merge all approved feature branches into `main`.
- [ ] Confirm the final evaluated commit is on `main`.
- [ ] Confirm `git status` is clean except for deliberately ignored local files.
- [ ] Confirm no relevant untracked assets or `.meta` files are missing.
- [ ] Run `git lfs status` and confirm large binary assets are tracked correctly.
- [ ] Clone the repository into a fresh directory or a second machine.
- [ ] Run `git lfs pull` in the fresh clone.
- [ ] Open the fresh clone with Unity `6000.0.40f1`.
- [ ] Confirm there are no compile errors, missing scripts, missing prefabs, missing materials, or broken serialized references.
- [ ] Confirm unused optional packages are not required to open or build the project.

## Scene and Build Verification

- [x] `Assets/Scenes/MainMenu.unity` is enabled first in the build settings.
- [x] `Assets/Scenes/SampleScene.unity` is enabled as the gameplay scene.
- [ ] Change `ProjectSettings` product name from `My project (1)` to `Just One More Wave`.
- [ ] Create a Windows release build from the final `main` commit.
- [ ] Launch and play the release build.
- [ ] Verify Play loads gameplay from Main Menu.
- [ ] Verify Main Menu, Settings, Shop, Credits, and How to Play.
- [ ] Verify pause, resume, restart, Main Menu, and quit flows.
- [ ] Verify Exit quits the built application.
- [ ] Verify the complete game loop from run start through castle defeat.
- [ ] Record final build size and minimum/recommended machine specifications.

## Gameplay Regression Checklist

- [ ] Starting-defender selection works for every defender.
- [ ] Archer remains present and player-controlled with every starting defender.
- [ ] Archer arrows display and damage enemies.
- [ ] Soldier egg projectiles display and damage enemies.
- [ ] Warrior sword/shield projectiles display and damage enemies.
- [ ] Wizard purple magic and rare fish projectiles display and damage enemies.
- [ ] Bomber bombs display and create an impact explosion.
- [ ] Fixed defender positions and attack ranges work at all castle heights.
- [ ] Freeze unlock, cooldown, visuals, and damage upgrades work.
- [ ] Candy Shower unlock, falling candy, damage, cooldown, and final-enemy transition work.
- [ ] Emotional Damage unlock, targeting, cancellation, rainbow text, stun/damage, cooldown, and double-speed sound work.
- [ ] Ability cooldowns stop while paused.
- [ ] Abilities cannot be used from Main Menu or pause overlays.
- [ ] Upgrade selection blocks gameplay and resumes the next wave correctly.
- [ ] Common, Rare, Epic, Legendary, and Mystic card behavior works.
- [ ] Temporary defender recruitment lasts only for the current run.
- [ ] Permanent defender Shop unlocks persist across runs.
- [ ] Shop purchases, prerequisites, currency display, reset, and refunds work.
- [ ] Cheat-menu currency, Shop unlock, defender unlock, ability, wave, castle, and speed controls work.
- [ ] Castle health, defeat presentation, rewards, restart, and Main Menu return work.

## Resolution and UI Verification

Test at minimum:

- [ ] 1920×1080
- [ ] 1600×900
- [ ] 1366×768
- [ ] Another supported aspect ratio chosen by the team

At each resolution verify:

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
- [ ] Capture screenshots from the final release build.
- [ ] Store screenshots in a clearly named documentation/media directory.
- [ ] Use descriptive image alt text in the final README.
- [ ] Verify every image and video link from GitHub after pushing.

## Final README Promotion

Only after every blocking item above is complete:

1. Copy the approved contents of `README_DRAFT.md` into `README.md`.
2. Remove all temporary warnings and placeholder markers.
3. Remove `README_DRAFT.md` and `README_VERIFICATION_CHECKLIST.md`.
4. Decide whether to remove `README_template.md`.
5. Commit the final documentation and verify the rendered README on GitHub.

