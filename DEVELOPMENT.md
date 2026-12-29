# One Arm Open · Impact handoff

## Run all checks

1. Install the Unity CLI (this project used version 1.0.1), so that the command **unity** works in a terminal. The Pipeline package it needs is already in the project.
2. Open the project in Unity 6000.7.1f1. Play Mode must be off.
3. On a Mac, run this in the project folder:

        for t in CardChecks SmoothConnectionChecks QuickFeetChecks ReadableFightChecks ImpactChecks DuelChecks EnterTheRingChecks HeavyHandsChecks IdentityChecks DownButNotOutChecks RubberBonesChecks ImpactCombinations QualityChecks RulesFingerprint; do
          echo "== $t"; unity --non-interactive --json command --project-path "$PWD" script eval --file "$PWD/Verification/$t.cs"
        done

Expected for v0.12.0: 680 lines with PASS, none with FAILED, and SAME RULES with 14ac3e57040292a9 and a388e26f1afb4cfb. Compare with Verification/FriendsAlpha/results/editor-suites.txt. The older parts of this document name only some of these checks.

## Network architecture since v0.5.0

Protocol 20. RingSync.cs owns the messages, guest look-ahead and playback. RingWire.cs owns the packed state (470 bytes). RingPlayback.cs times the rival. RingForesight.cs reruns footwork and own swings only. The notes below predate it. To measure a connection, copy three test scripts into Assets/OneArmOpen without the .txt ending: Verification/SmoothConnection/LagProbe.cs.txt, Verification/SmoothConnection/LagCases.cs.txt and Verification/TwoPlayerProbe.cs.txt. Make a development build outside the project, then remove all three scripts and their .meta files. In Verification/SmoothConnection use run_lag.sh with analyse_lag.py (movement), run_match.sh (rules or brawl), run_cases.sh (reported bugs) and run_more.sh (rejoin, real Relay, glove). Each takes one to two minutes.

## Fight numbers and match screen since v0.6.0

- **Resources/Impact.asset** (CombatSettings.cs) holds the fight numbers, how hits look and the sound switch. **DownButNotOut.asset** holds knockdowns, recovery, holds and throws. **RubberBones.asset** holds footwork and balance. Change a slider in Play Mode to feel it at once. The host's values decide the match. The host turns away a guest whose settings differ, so give both players the same build. After moving a slider for good, copy the value into the code: a check fails while the two differ.
- RingCombat.cs records each hit on the struck fighter (HitCount, the running HitTotal and the fields beside them). RingFeedback.cs turns that record into messages. RingHud.cs draws the local fighter's bars, labels and score. Neither changes the match.
- **Verification/RulesFingerprint.cs** plays 240 random fights twice, without and with sprints and quick steps, and reports SAME RULES or RULES CHANGED. Run it before and after moving code. **Verification/StaminaStudy.cs** compares stamina settings with simple scripted fighters.
- To capture every screen, copy **Verification/ReadableFight/HudShots.cs.txt** into Assets/OneArmOpen without the .txt ending and make a development build outside the project. Remove it afterwards. The options are listed in the file.

## Throws and studies since v0.11.0

- **Throws happen in two steps.** Throw measures (Thrust, Effort). Land in RingKnockdown.cs applies it after both fighters have moved, so two throws at once favour nobody. Raise the protocol number when rules or the look-ahead change, even if the messages do not.
- **RimReach** in RingMatch.cs decides between catching on the rim and a ring-out.
- **Verification/QualityChecks.cs** checks throws and the rim. The studies in **Verification/QualityControl** do not pass or fail: OneTrick.cs (can one move lock a rival), PlanTable.cs (every plan against every other), CardPairs.cs (two cards against none, HALF 0 and 1). They use six threads and take about 20 s to 90 s. Run them after every change of a fight number.
- **run_leave.sh** with LeaveProbe.cs.txt tests what both players read when a match ends early.

## Cards since v0.10.0

- **RingLoadout.cs** has the 20 cards: place, texts, what they fit and what they beat. It also deals them. All numbers are in **CardRules** in CombatSettings.cs and in Resources/Impact.asset. The texts on the cards take their numbers from there. Words such as "double", "triple" and "half" are written out, so change them by hand with the setting.
- A card is a bit in Fighter.Cards. Ask with Has(Perk.X). The rules stand where they belong: RingCombat.cs, RingFeet.cs, RingKnockdown.cs, RingMatch.cs. What the guest looks ahead must ask the same questions, so put movement rules where both run them.
- Things that both fighters can do in the same step are collected first and paid afterwards (Healed, Fumbled, Slung, Snagged), so a trade favours nobody.
- **How a choice reaches both screens:** the host deals from its seed and sends offers, Cards and Choice of both players in every state message. The guest sends First, Second, Third or Keep as a reliable action. The host checks it, the first one counts. Cards change only when both have chosen (TakeChoice). Worked holds a small counter for each place. It makes the icon jump on both screens.
- **RingCards.cs** draws the card screen and the icons. **RingCardArt.cs** draws the pictures in code. **RingEquipment.cs** puts the cards on the fighters.
- A new class of settings must be named in SettingsPrint.Add (CombatSettings.cs), or hosting, joining and the F3 readout throw. Online this shows as "Online service unavailable". ReadableFightChecks.cs checks this.
- **Verification/CardChecks.cs** checks every card. **Verification/ChaosTheory/CardShots.cs.txt** takes the pictures. The test players choose cards with -lagCards.

## Sprint, quick step and looser bodies since v0.8.2

- **RingFeet.cs** owns sprint, quick step (Move.Dash) and the shoulder ram. Ram measures both fighters before it changes either, so the order of the fighters never matters. Do the same in any new contact rule: Strike does. Charges says whether a sprint may go through a rival; Drive stops everything else at arm's length.
- Timers that the guest repeats must count whole steps (**Less** in RingFeet.cs). Leftover fractions once made a quick step one step longer on the host.
- **RingSpar.cs** plays the practice opponent.
- **RingKnockdown.cs** (Fall), **RingJoints.cs** and **RingBody.cs** make the body react to the place of the hit. The 15 points are what can be hit, so this is part of the match. The short freeze on a hit, the dust and the camera are drawn only.
- The buttons byte: 1 guard, 2 get up, 4 ring drawn, 8 sprint. The waiting punch now travels in a whole byte.
- **Verification/QuickFeetChecks.cs** checks all of this. **Verification/QuickFeet/FeelShots.cs.txt** takes pictures of a practice fight.
- A changed default in the code must also go into the three assets in Resources, or a check fails.

## The way in, controls and options since v0.8.0

- **RingIntro.cs** owns the flight from the lobby, the countdown and the start. The host sets RingMatch.Hold until its own ring has been drawn three times and the guest has said the same (bit 4 of the buttons byte in the input message). RingMatch.Opening is the length of the first round's countdown. It is 0 in the editor checks, so a match on its own starts like any other round. StartOnTime lets the guest begin when the bell rings on the host.
- **RingControls.cs** holds the keys: two styles, two places per action, stored under **controls.style**, **controls.easy** and **controls.classic**. Ask Held(Act) or Pressed(Act), never a key itself. ListControls builds every text that names a key.
- **RingOptions.cs** draws the options and pause menus. Its values are stored under **view.wide**, **mouse.speed**, **mouse.invert**, **intro.short** and **screen.sync**, beside the older **impact.shake**, **impact.sway**, **hud.controls**, **recover.hold**, **graphics.preset** and **net.meters**.
- **Move.Auto** is the one-button punch. RingMatch.Fighter.Choose picks the real punch when the arm is free, on the host and in the guest's look-ahead.
- **Verification/EnterTheRingChecks.cs** checks all of this in the editor. **Verification/EnterTheRing/IntroShots.cs.txt** takes the pictures and tests the start with two copies: slow guest, frozen guest, guest that leaves. Its options are in the file.

## Fighters and scenery since v0.7.0

- **Art/Fighters** builds the four fighters. Run make.py in Blender in the background (the command is in the file), then import.cs.txt in the Unity editor. Each fighter becomes Resources/Skin...Fighter.prefab with one mesh asset. All share the materials FighterBlue and FighterCoral.
- RingPuppet.cs poses the twelve parts and swaps faces and corner colours. RingMotion.cs adds drawn-only movement after the pose. RingScenery.cs builds sea, islands, clouds and sky, and switches them per map.
- **Verification/IdentityChecks.cs** checks the prefabs. **Verification/Identity/LookShots.cs.txt** takes the pictures, measures speed and compares two copies. Its options are in the file.
- The skin choice is stored under the preference **oao.fighter**.

## Architecture before v0.5.0 · 27 December 2026

The Duel inspection below is the historical baseline. Preserve the first-person controls, authored Blender skins, rope anchors, host simulation, practice bot, LAN and Relay flows. No private source commit. Project edits and builds ran through Unity CLI and Pipeline.

- RingGame.cs keeps protocol 8 separate from Duel. The host runs the 50 Hz simulation. The guest sends movement and aim plus reliable actions. State carries world-oriented body offsets, injuries, equipment, card offers, selection, recovery, map and score. The fixed 782-byte payload for both players excludes transport overhead. Changing field order, zone IDs or perk IDs requires coordination on both builds.
- RingMatch.cs owns aim, counter windows, movement, grip loads, turning releases, scoring and draft transitions. A punch request near the end of a swing can survive for 170 ms. Hits depend on angle, speed, closing momentum, movement into contact, stamina, equipment, active traits and current injuries. A knockdown gives a recovery window and short immunity. Only a KO or a fall below the arena scores.
- RingBody.cs models 15 points with springs, mass-weighted link limits, floor constraints and separate angular head recoil. Two substeps and four constraint passes per substep. Aim and distance to the simulated body select a region at impact. This approximation can disagree with the rendered glove. Full rigidbody joints, exact limb collisions, self-collision and free weapon chains remain open.
- RingPuppet.cs and RingPresentation.cs combine planted feet, the host pose, eased extension and return, local swing anticipation and interpolation. Rendering anticipates the swing only. Aim is independent of local camera filtering, shake and injury sway.
- RingImpactUI.cs displays a rear-view diagram with the weakest value in each group, last region hit and an expanded list on Escape. The live simulation continues with the cursor free. Camera options are saved locally.
- RingLoadout.cs separates immutable definitions from player flags and one replaceable item. Both players choose independently after a scored round. Two traits and one item are offered, with a 14-second timeout and eight choices per player per match. This is a provisional balance choice. Drafting stops on victory and skips draws. Classic disables it. RingEquipment.cs draws the kit and alternate maps.

## Scope and open questions (before v0.5.0)

Nineteen traits interact through bounded stats and triggers. This first set leaves other proposed upgrades, alternate draft schedules and a full balance comparison open. Shock drains stamina, and shield modifies guard and close-range attacks. A dedicated timed grip interruption, shield charge and free-swinging flail are still design work. The three alternative maps are prototypes. The Ring remains the default. No claim of equivalent fun, fairness, competitive latency or frame-rate improvement.

## Reproduction

From the project root with Pipeline connected and Play Mode stopped, run the following checks. These scripts stage scenarios in isolated instances of RingMatch. They never require a live Relay allocation.

    unity --non-interactive --json command --project-path "$PWD" script eval --file Verification/ImpactChecks.cs
    unity --non-interactive --json command --project-path "$PWD" script eval --file Verification/DuelChecks.cs
    unity --non-interactive --json command --project-path "$PWD" script eval --file Verification/ImpactCombinations.cs

The third script plays each of the 20 cards against seven others on all four maps, 560 setups. It checks for contact, finite body positions, bounded pose, stamina, HP and injury. It cannot establish balance, correct timing of every card, or every possible combination.

The scripted Relay run used a development-only driver, removed before packaging. Its two logs, staged example HUD images, editor assertion output and build reports are local under /Users/nathanolivier/Documents/ChatGPT/One Arm Open/Verification/Impact. For a live repeat, follow README.md. Try one scored round and one rematch with a human guest, then verify both players see the same score, equipment and outcome after a fall. Disconnect and use a fresh invite.

## Next tests (before v0.5.0)

1. Run the extracted Windows player against the Impact Mac player on separate home networks. Measure frame time, latency and correction during grapples and rapid follow-ups. Test loss of focus, failure to join and disconnection.
2. Review contact visibility and head motion with both skins, all items and reduced motion. Compare the two-player draft schedule against Classic, then measure average time to KO and frequency of falls.
3. Trace the persistent allocations reported on development-player exit. Profile the body solver and snapshot traffic. Test with induced latency and packet loss in an isolated test environment before tuning.
4. Refine joints and contact geometry, and evaluate additional upgrade concepts and environmental interactions after the basic human duel.

---

# One Arm Open · Duel handoff

## Baseline on 27 December 2026

The checkout at /Users/nathanolivier/Documents/OneArmOpen is on main, tracking origin/main at 23e4697 (Initial Unity project). No staged changes. All gameplay code, prefabs and documentation were untracked. Twelve tracked files already differed, including URP assets, settings, package files and the Unity MCP log. Neither Git history nor a project-local Antigravity changelog establishes individual authorship. The observations below refer to the code on disk, compared with the earlier Sparring source and the project's PerformanceBackups. No reset, stash, push or source commit was used. A local pre-edit snapshot of the gameplay, scene, configuration and docs is in /private/tmp/OAO-duel.8bi1q8rU/before.tar.gz with HEAD and status beside it. Temporary storage can be purged by macOS.

Unity 6000.7.1f1 (d6f3d73be958). Installed versions include NGO 3.3.1, Transport 6.7.0, Multiplayer Services 2.6.0, Authentication 3.9.1, Input System 6.7.0, URP 17.7.0 and Pipeline 1.2.0. Unity MCP v10.0.0 is declared and tools are advertised. No Unity MCP invocation or connectivity test. Pipeline connected to the open editor. The initial console had zero current errors and one warning. Buffered events included an earlier package search authentication failure, MCP socket closure and repeated import timestamp warnings for the live MCP log. No package changes needed.

## What is actually present

| Area | State at handoff | Evidence and interpretation |
| --- | --- | --- |
| World and renderer | Implemented | SampleScene is the sole enabled scene. Camera, light and global volume are saved. RingGame boots at runtime. RingPresentation creates the platform, striped gaps, rails and 16 anchors. Static geometry was combined by material and shadow role. PC URP asset uses 0.85 render scale and 1x MSAA. No controlled FPS comparison. |
| Models | Verified structure, partial behavior | Resources contains two classic fighters and a cactus. Each prefab has 12 mesh parts, all named transforms present, no Rigidbody or Joint. Head mesh bounds measured about 0.67–0.75 units high in prefab space. Alternate block models, legacy prefabs, optimized mesh assets and palettes remain intact. Skin selection uses local preferences and snapshot replication. All skin combinations remain untested. |
| Input and presentation | Implemented | RingMenuInput polls the Input System for IMGUI hit tests and text entry. RingGame handles movement, yaw, pitch, Shift guard, one glove, practice bot and pointer lock. RingPuppet plants feet, bends elbows, springs the torso and solves a local nine-point ragdoll on death. RingSky synthesizes effects. First person supersedes the early shared camera proposal. |
| Simulation | Verified in isolated checks | RingMatch runs every 20 ms, with a 13.2-unit square, gaps 2.5 units wide, spawn positions ±1.65, 150 HP, 140 energy, 15/3/22 damage, guard, committed swings, same-tick draws and a death plane at −2.3. Nine is the default. Short online options and first-to-three practice are preserved. |
| Defects and partial systems | Reproduced and addressed in Duel | The old no-anchor condition let players grab a rival behind them. Grip forces had no break limit. Rails reflected velocity instantly. Upper-body lean affected appearance only. The previous README listed outdated health, damage and transport. |
| Missing | Future work | Independent live head/neck inertia, region contacts and injuries, recoverable full knockdowns, true joint drives, motion settings, throw-specific constraints, upgrades and weapons. No extra arenas. |
| Technical debt | Needs follow-up | RingGame is a large partial class. Network layout is manual. Camera still inherits head motion and lacks a shake slider. A disconnect returns to the lobby without restoring a match. No automated game tests were found under Assets. |

## Decisions

Preserve the existing host simulation and one usable glove. Unity project gravity is −9.81 with 6/1 solver iterations, but gameplay uses its own −17.5 vertical acceleration. No PhysX body also solves these impacts. Host inputs and remote intentions enter the same 50 Hz tick. Relay uses anonymous sign-in and DTLS over UDP. Direct LAN mode uses UDP. The guest sends 28-byte movement snapshots and 12-byte reliable action payloads with a round number. State travels unreliably in sequence. Host display interpolates positions, guests smooth with up to 60 ms extrapolation. Health and score come exclusively from the host.

Duel uses protocol 7. A three-float torso offset per fighter brings the snapshot from 236 to 260 bytes, about 13 kB/s before headers at 50 Hz. Tilt and its rate form a bounded damped spring driven by foot acceleration, hits, misses and pulls. Traction declines continuously with displacement, with a 60% minimum. Anchoring helps recovery. Only the displacement crosses the network. Visual reactions and camera motion never change aim. RingMatch constants set the limits. Closing speed and aim angle scale shove, leaving health damage readable. Grips resolve from the same pre-pull state and break under load. The spring boundary has limited travel and a visual bend computed from displayed positions, preserving the static arena batching elsewhere.

An articulated active ragdoll would need host-only physical bodies, collision filtering, continuous detection on the glove and explicit authority for contact and reset. Start with an isolated driven head on a torso. Measure drift, angular limits, recovery and pose bandwidth before replacing any existing controls. Keep the camera on a bounded independent target. Never apply a second artificial impulse on top of an equivalent solver contact.

## Reproduce the checks

Run from the project root in an idle editor with Pipeline connected.

    unity --non-interactive --json command --project-path "$PWD" editor status
    unity --non-interactive --json command --project-path "$PWD" script eval --file Verification/DuelChecks.cs
    unity --non-interactive --json command --project-path "$PWD" console status

The isolated checks instantiate the real RingMatch without modifying the open scene. They stage initial conditions. They do not measure real input latency or replace a two-player test. See README.md for play instructions. Build evidence and development-player logs are local in /Users/nathanolivier/Documents/ChatGPT/One Arm Open/Verification/Duel.

## Backlog

1. Run a human Mac–Windows match on separate networks. Check joining, remote grips, falls, damage, nine points, rematch, disconnect and a fresh invite. Measure latency and frame time on both machines.
2. Check side-by-side presentation of both skins and improve camera comfort. Add independent shake and reduced-motion options. Profile any remaining allocations before more rendering changes.
3. Test head and neck drives, recoverable knockdowns and rotational grip release in isolation. Evaluate jitter and stability under repeated impulses before enabling them in a duel.
4. Add capped region damage and visual impairment only once contact locations are credible. Leave upgrade recipients, cadence, weapons and additional arenas undecided.
