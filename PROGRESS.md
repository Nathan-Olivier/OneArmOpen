# One Arm Open — Progress

Updated 29 December 2026

## Goal
A small playable multiplayer prototype for macOS and Windows, with host/join for two players.

## Current · Friends Alpha v0.12.0 · 29 December 2026

- [Both downloads](https://github.com/Nathan-Olivier/OneArmOpen/releases/tag/v0.12.0-friends-alpha) and the Unity project share the private OneArmOpen repository. Sign in with an account that has access. See [README.md](README.md) for controls and invites.
- Mac and Windows x64 builds succeeded. The 680 editor checks and two fight signatures passed on each target. The Mac release was launched. See [DEVELOPMENT_LOG.md](DEVELOPMENT_LOG.md) for build details and checksums.
- Windows execution and a two-computer game remain unverified. Run a first-to-nine match, swap host and guest, then try a rematch.

## Previous · Friends Alpha v0.12.0 · 28 December 2026

- A **release candidate**: faults from three reviews fixed, rounded menus, a guide for problems, a changelog and [HANDOVER.md](HANDOVER.md) for whoever takes over. No new features. Protocol 20, so older builds cannot join.
- 680 checks in 13 editor suites pass. Two scripted copies on one Mac agreed under ten simulated connections and played eight whole matches with rematches.
- An online invite worked between two copies on one Mac.
- About 0.6 ms a frame on this Mac.
- **The host advantage at high ping is still there.** What to do about it is the user's decision.
- **Gate A** was postponed and **Gate B** was skipped by the user. Neither was passed.
- Not tested: two computers, Windows, real people. Next are the two builds from one commit and the first match between two people.

## Historical · Quality Control v0.11.0 · 28 December 2026

- 19 faults fixed, throws made worthwhile, running punch and one card toned down. No new features. Protocol 19, so older builds cannot join.
- 671 checks in 13 editor suites pass. Two scripted copies on one Mac agreed under ten simulated connections, with and without cards.
- About 0.7 ms a frame on this Mac, the same as v0.10.0.
- **The host advantage at high ping is still there.** Scripted hosts won 39 of 50 rounds at 300 ms. What to do about it is the user's decision.
- **Gate A** was postponed and **Gate B** was skipped by the user. Neither was passed.
- Not tested: two computers, Windows, real people. Next is v0.12.0, Friends Alpha.

## Historical · Chaos Theory v0.10.0 · 28 December 2026

- Cards between rounds: 20 upgrades for hand, feet, guard and heart, each with a price. A big card screen, icons in the fight and visible changes on the fighters. Protocol 18, so older builds cannot join.
- Without cards the fight is the same as in v0.8.3.
- All twelve editor suites pass. Two scripted copies on one Mac agreed under ten simulated connections, with and without cards.
- Mana was left out on purpose. The reason is in [GDD.md](GDD.md), section 4.9.
- **The host advantage at high ping is still there.** What to do about it is the user's decision.
- **Gate A** was postponed and **Gate B** was skipped by the user. Neither was passed.
- Not tested: two computers, Windows, real people.

## Historical · Quick Feet v0.8.2 and v0.8.3 · 28 December 2026

- Sprint, quick step, shoulder ram, bodies that react to the place of the hit, faster response and a livelier practice opponent. Protocol 17, so older builds cannot join.
- v0.8.3 fixes the review: a knocked-down rival can no longer be pushed out of the ring by running into them, and eleven smaller things.
- All eleven editor suites pass. Two scripted copies on one Mac agreed under ten simulated connections.
- **Fight settings changed on purpose.** The old and new values are in [DEVELOPMENT_LOG.md](DEVELOPMENT_LOG.md).
- **The host advantage at high ping is still there.** Scripted hosts won 20 of 27 rounds at 150 ms and 25 of 29 at 300 ms. What to do about it is the user's decision.
- **Gate A** was postponed and **Gate B** was skipped by the user, together with v0.9.0. Neither was passed.
- Not tested: two computers, Windows, real people.

## Historical · Enter the Ring v0.8.0 and v0.8.1 · 28 December 2026

- A flight from the lobby into the fight, a start that waits for both computers, easy one-button punches, an options menu with field of view and keys, a faster fight and more drawn movement. Protocol 15, so older builds cannot join.
- 500 editor checks passed. Two scripted copies on one Mac agreed under ten simulated connections and through the online service. Frame time is the same as in v0.7.0.
- **Fight settings changed on purpose.** The old and new values are in [DEVELOPMENT_LOG.md](DEVELOPMENT_LOG.md).
- **The host advantage at high ping grew.** Scripted hosts won 56 of 63 rounds at 300 ms (45 of 57 before). What to do about it is the user's decision.
- **Gate A** was postponed by the user, not passed. The ten matches between two people still need to be played.
- Not tested: two computers, Windows, real people. v0.9.0 was planned next and then skipped.

## Historical · Identity v0.7.0 · 28 December 2026

- Four simple fighters (Blue, Red, Rapper, Alien), a sea arena with islands and sky, and drawn-only movement on top of the physics. No fight rule changed. Protocol 14, as before.
- 419 fight checks and 39 fighter checks passed. Two copies on one Mac showed the same skins in 23 moments. Frame time is the same as in v0.6.1.
- **Gate A** was postponed by the user, not passed. The ten matches between two people still need to be played.
- Not tested: two computers, Windows, real people. Results and limits are in [DEVELOPMENT_LOG.md](DEVELOPMENT_LOG.md).

## Historical · Impact v0.6.1 · 28 December 2026

- Fixes from the review of v0.6.0: the rival no longer lags after an uneven pause, the last hit shows the health it took, and games with different fight settings refuse to connect. Protocol 14, so older builds cannot join. No fight rule changed.
- 419 editor checks passed. Two scripted copies on one Mac agreed under ten simulated connections. A guest with other settings was turned away with a clear message.
- **The delay decides who wins.** Scripted hosts won 45 of 57 rounds at 300 ms. With the same delays for both it was 23 to 19. What to do about it is the user's decision.
- **Gate A** came next: ten matches between two people. The user postponed it. Results and limits are in [DEVELOPMENT_LOG.md](DEVELOPMENT_LOG.md).

## Historical · Impact v0.6.0 · 28 December 2026

- New match screen, readable hits, new stamina values and all fight numbers in one asset. Protocol 13, so older builds cannot join.
- 407 editor checks passed. Two scripted copies on one Mac agreed under ten simulated connections, and showed every hit with the same words.
- The host has an advantage that grows with ping. Scripted hosts won half of the rounds without delay, 50 of 70 at 150 ms and 56 of 63 at 300 ms (v0.8.0). Try a direct connection, or decide on hit compensation.
- Next is **Gate A**: ten matches between two people with upgrades off. v0.7.0 has not been started. Results and limits are in [DEVELOPMENT_LOG.md](DEVELOPMENT_LOG.md).

## Historical · Smooth Connection v0.5.1 · 28 December 2026

- The guest's own movement now shows in 50 ms at every tested ping up to 300 ms. It took 134 to 284 ms at up to 150 ms before. Protocol 12, so older builds cannot join.
- 349 editor checks passed. Two scripted copies on one Mac agreed under ten simulated connections. Independent reviews found bugs in the first versions. v0.5.1 fixes the last two: a lurch after punches that only just miss, and a delayed rival after a pause of the line.
- At about 300 ms the guest's punches miss about twice as often as the host's. Decide on hit compensation after a real match.
- Unity Relay has no region in Africa, so two players in South Africa still get a ping of about 300 ms. Next: try a direct connection between two homes.

## Historical · Down But Not Out v0.4.0 · 28 December 2026

- Knockdowns, stun, the recovery challenge, technical knockouts, wrestling and rope grabs are built. Protocol 10, so older builds cannot join.
- 293 editor checks passed. Two scripted copies on one Mac agreed on every way of losing a round.
- The planned Mac against Windows match was postponed before v0.5.0.

## Historical · Rubber Bones v0.2.0 · 28 December 2026

Local physics update based on Impact. Use matching Rubber Bones builds for the new movement. The older public Responsive and Impact downloads were left as they were. See [DEVELOPMENT_LOG.md](DEVELOPMENT_LOG.md) for the pre-change checkpoint, input and performance comparison, files, tuning, methodology and known issues.

- The host now drives live body joints, planted steps, weight shifts, turns, punch loading and recovery. Head and contact radius increased by 7.5%. Protocol 8 and the scoring and rematch rules remain in place.
- Passed 127 editor checks on each build target, including 24 new physics checks and five aggregate checks of 532 staged setups. Two scripted Mac development players used Relay on The Ring, observed the draw replay, nine ring-outs, rematch and disconnect. 31 host checks and 29 guest checks passed. Peak guest head offset from the latest received pose reached 12 cm during interpolation. Both players repeated the earlier four-allocation exit warning.
- Local macOS and Windows x64 release builds succeeded. Checked the 251-entry Windows ZIP. Mac native symbol submission returned a 403 warning. No Windows or two-computer runtime test. A human playtest is still needed for camera comfort, actual input feel and remote latency.
- Use /Users/nathanolivier/Documents/ChatGPT/One Arm Open/Builds/RubberBones-v0.2.0. The editor is back on macOS and Play Mode is stopped.

## Historical · Impact · 28 December 2026

Use Impact on both computers. Protocol 8 is incompatible with Duel and Sparring. The Mac app is at /Users/nathanolivier/Documents/ChatGPT/One Arm Open/Builds/Impact/macOS/One Arm Open.app. For Windows, extract the whole ZIP and run One Arm Open.exe. Host Match → Create Invite → Copy Code. The friend copies the code and uses Paste & Join. The host then selects Start Match.

- Mac build build_83ce2635832e succeeded and launched to the Impact menu on this Mac. Zero errors. One warning for a 403 uploading native debugging symbols. No credential or project service changes.
- Windows x64 build build_f17b489e23e4 succeeded with zero errors and zero warnings. Checked executable, UnityPlayer and Burst headers, 251 archive entries, CRCs and byte comparisons with the build, single game folder, play guide and absence of project sources and the development driver. Windows execution is unverified.
- Ran 52 Impact and 46 Duel simulation assertions in the Mac editor with each target selected. All passed. The two scripted development players on one Mac passed 31 host and 29 guest Relay checks before the final diagram and seed changes. Both reported four persistent allocations at exit. The test does not measure input responsiveness, frame rates, human balance or play across networks.
- Returned to the macOS target. Pipeline reported ready, Play Mode stopped, no dirty scene and zero current console errors or warnings. No private commit or push.
- Verification/ImpactCombinations.cs exercised 532 staged pairings across the four arenas. Each produced contact with finite and bounded pose, health, energy and injury values. This is a stability check only.
- Published the separate [Impact prerelease](https://github.com/Nathan-Olivier/OneArmOpen-Playtest/releases/tag/v0.4.0-impact). Its sole uploaded asset is [OneArmOpen-Impact-Windows-x64.zip](https://github.com/Nathan-Olivier/OneArmOpen-Playtest/releases/download/v0.4.0-impact/OneArmOpen-Impact-Windows-x64.zip). Anonymous HEAD returned HTTP 200. GitHub reported 45,720,566 bytes and SHA-256 f29ecd9092612eab6a50c9d7f0fff552994489fa7bae4ce74cebe8bfb34e5004, matching the verified local file. Prior releases remain listed. No Unity project files were published.
- Next test is a human Mac to Windows match over two internet connections. Try a knockdown, a rope save, a card choice and a rematch. Compare the comfort of camera motion and the accuracy of the hits against Classic. See DEVELOPMENT.md for approximations, open features and tests, and /Users/nathanolivier/Documents/ChatGPT/One Arm Open/Verification/Impact for the logs and game view examples.

## Historical · Duel · 27 December 2026

Use a matched pair of Duel builds with protocol 7. Earlier versions are incompatible. The existing GitHub v0.1.0 and v0.2.0 prereleases were both verified against the older Sparring ZIP by SHA-256. The second label is misleading. Those downloads require the older Sparring Mac app.

- Rechecked 16 baseline simulation assertions on the incoming 150 HP version. Reproduced a backward grab before the correction. See DEVELOPMENT.md for architecture, limitations and the ordered backlog.
- Passed 46 assertions in the expanded suite, including bounded spring contact over 300 impacts, torso recovery, simultaneous attacks, grips, edge saves, score and rematch. Run Verification/DuelChecks.cs with Pipeline. The suite stages inputs, including setting HP to zero in the score loop.
- Pipeline built a Mac development player with no errors or warnings. The scripted test harness was removed from Assets before the release builds.
- Two scripted Metal development players on one Mac used an actual Relay invite over DTLS. Both reported the 9–0 result, a fresh rematch and successful shutdown. The host saw the guest disconnect and returned to its lobby. The test first staged movement, guard, grab, release, punch, rail grab and a same-tick draw. Subsequent points came from automated guest inputs against an idle host. All nine were ring-outs. These tests bypass manual menu input.
- Both development players logged four persistent native allocations on exit. Cause unconfirmed. Verification/Duel/duel-host.log and duel-guest.log contain the results.
- Repeated the complete 9–0 Relay match, rematch and disconnect with stack traces enabled. Both runs recorded 31 host and 28 guest checks. All four shutdown traces per player point at Unity.NetCode GhostEntityMapping.Create lines 76–77, in the installed com.unity.netcode 7.2.0 dependency. This locates the allocation sites. It does not establish the cause or growth per round. No package internals changed.
- macOS build build_06f31e4cb58c reported Succeeded, 1 warning (native symbol upload returned HTTP 403) and 0 errors. See Verification/Duel/duel-macOS-build.json.
- Windows build build_a04fe009e33d reported Succeeded, 0 warnings and 0 errors. See Verification/Duel/duel-Windows-build.json.
- The full Windows archive passed CRC and byte comparisons. 251 verified archive entries and exact file bytes. SHA-256 ccf00e517253d5481ff53bc3caf1ab07b23097fd32bf6c7cf559e76f0570bb8d.
- Neither Windows execution nor a human match on different computers has been verified. Test code entry, movement, punching, pulling, edge saves, knockouts and a complete rematch across networks. Record input delay and jitter.
- Published [Duel for Windows x64](https://github.com/Nathan-Olivier/OneArmOpen-Playtest/releases/download/v0.3.0-duel/OneArmOpen-Duel-Windows-x64.zip) as the sole release attachment. Public GitHub metadata lists 45,707,033 bytes and the same SHA-256 as the local ZIP. The private source and older links were left alone. The corresponding Mac app launched from Builds/Duel/macOS.
- All 46 checks also passed in the Mac editor targeting Windows. Timing checks under fixed synthetic input measured 7.86 seconds to a ring-out against an idle player and 8.18 seconds to a knockout against a moving player. A human duel may play quite differently.
- During restoration to macOS, the editor reported Unity MCP connection failures and an interrupted Burst compiler connection after both builds succeeded. No changes to packages, credentials, or service configuration.

The editor returned to StandaloneOSX, ready, Play Mode stopped, scene clean and auto-tick still enabled. All 46 checks passed again from the saved suite. At 21:10:54 local time, groundTruth reported compilationFailed false with 14 console errors and 3 warnings retained. The separate Unity MCP plugin repeatedly failed to reconnect. The earlier Burst transport interruption and optional services problems remain documented. Do not infer a clean Console from successful builds. See Verification/Duel/public.txt and mac-editor-final.log for independent checks.


## Earlier First Person results

These results covered `Builds/First Person`. The older overhead and Online builds predate the menu input correction.

- [x] Unity 6000.7.1f1, CLI and Pipeline ready on the macOS target with Netcode for GameObjects 3.3.1 and Multiplayer Services 2.6.0.
- [x] First-person boxing with one glove, alternating steps, camera bob, grab and release, knockout ragdolls and ring-outs. Offline CPU practice tested in the Editor.
- [x] Live Unity Relay between two scripted macOS development players. Both agreed on a first-to-nine result and rematch.
- [x] Corrected Input System clicks created an invite and connected a guest through the code field in Editor Play Mode.
- [x] Final Apple silicon macOS and Windows x64 releases succeeded with zero errors or warnings. Verified the Windows ZIP and contents.
- [ ] Physical Windows execution and a Mac–Windows match across separate internet connections.
- [ ] Human check of mouse feel, copying and pasting an invite, latency and comfort during knockdowns.

## Historical playtest steps

1. Open the First Person Mac app. Use Practice vs CPU to try the controls. Send the matching First Person Windows x64 ZIP for the guest to extract in full.
2. Select Host Match, choose the points target and create an invite. The guest copies the code and presses Paste & Join. Start Match when both players arrive.
3. Try a complete match and rematch on different networks and record reconnect, input feel and any stutter. Keep the previous development-player allocation warning under observation.

## Update log (historical checkpoints)
- 2026-12-26: Tracker created while Codex is working. The prototype and cross-platform playtest are not yet verified.

## CLI implementation and verification

- Unity CLI 1.0.1 installed Pipeline 1.2.0 and the project-local `unity-pipeline` skill. The running Unity 6000.7.1f1 editor reported ready on port 7800.
- Unity CLI applied the arena, fighter visuals, HUD and direct host/join screens. The editor compiled the assembled prototype with zero errors. This confirms compilation only.
- Desktop release builds and the real two-computer playtest are tracked separately.

- First macOS development build succeeded (0 errors). Two local players connected, but the guest could not move. The first test exposed a packet validation bug: Netcode passes a reader whose position is already past the named-message header. Changed the check to validate the remaining payload length before the second run. The arena and lobby rendered in Editor Play Mode.

- The second macOS development build succeeded. A scripted host and guest in separate macOS processes passed UDP loopback join, guest movement, fighter and rope grabs/releases, knockout, ring-out, same-tick double death, round reset, first to nine, mutual rematch and guest disconnect. Test setup placed fighters and adjusted starting health to exercise edge cases; gameplay traffic used the regular Netcode handlers. Both players agreed on the result and rematch. Logs and an Editor lobby capture are in the workspace Verification folder.
- The macOS development processes reported four persistent allocations each on exit. Gameplay assertions passed. A repeated passing run with native allocation stack traces attributed all four allocations to Unity Netcode's GhostEntityMapping initialization. The package has been left as installed.

- macOS Apple silicon release build succeeded with zero build errors. The application is in the workspace Builds/macOS folder. The gameplay verification above used separate macOS development players built from the same gameplay source.

- The first Windows x64 attempt reported Succeeded overall, but contained two unsupported-target errors and produced no executable. The disk-installed Windows Mono module postdates the original editor launch. Retrying after a guarded graceful restart.

- Unity CLI confirmed there were no unsaved scenes and closed the Editor gracefully. Reopening stopped at the Unity Editor Software Terms dialog. At that point there was no usable Windows output. The next build used the official batch CLI.

- The fresh Windows x64 batch build loaded the installed Windows support module and exited with code 0. The CLI reported no editor errors or warnings. The executable and UnityPlayer.dll were identified as x86-64 Windows binaries. The ZIP passed the integrity check for all 223 entries, including the executable, engine library, game data and README. The batch log is in the workspace Verification folder.
- Windows execution, a separate-computer connection, and input feel and latency over a real connection remain unverified. After packaging, the graphical Editor still stopped at the Unity Editor Software Terms dialog. No terms were accepted and no editor was force-closed.

## Online invites

- Added Unity Multiplayer Services 2.6.0 and linked the OneArmOpen Unity Cloud project. The current invite flow uses Relay over secure WebSockets with automatic anonymous player authentication. The main menu offers Host Match, Copy Code, Paste & Join, and Local / LAN. Hosts pick first to 3, 5 or 9 and start when the guest arrives.
- Unity Editor generated a real Relay invite. Separate macOS test players used distinct anonymous profiles to host and join through Unity Relay, wait in the lobby, synchronize first-to-three, start the round, and verify authoritative guest movement. Both completed their checks and closed their sessions. Evidence is in the workspace Verification folder.
- Both online builds succeeded with zero errors and warnings. Verified both binaries, the shared cloud project and the Windows ZIP contents. The original overhead builds remain under Builds/Online.
- On 27 December the editor hosted a live first-to-three Relay lobby. A separate Mac test player joined and moved, disconnected, restarted and repeated the test with the same code. Both visits passed. See Verification/relay-rejoin-host.log and relay-rejoin-guest-1.log and -2.log. The test invoked the network handlers directly. The menu rendered in Play Mode but the input simulator did not activate the IMGUI button.
- Package Manager reported an authentication error searching the registry at startup. Compilation and the live Relay test worked. No changes to credentials or packages.

## First-person version

- First-person movement, camera and physical knockdowns are in development. New builds, a full match over Relay, a physical Windows run and a two-computer playtest are pending.
- Unity CLI compiled the first-person scripts. Play Mode rendered the host perspective, HUD and single glove. A downward camera check exposed torso occlusion. Camera and character visibility adjustments are being tested. These checks used a staged local pose and do not verify multiplayer gameplay.
- Corrected downward view occlusion. Staged host and guest views, visible legs and a knockout pose were captured. Practice vs CPU starts a local first-to-three. In Editor Play Mode Pipeline sent W, F and Escape. W moved blue from x -1.65 to -0.45 and changed the stride phase. F reduced coral to 75 health. The CPU also dealt damage. Escape released the locked cursor. See Verification/first-person-practice-try.png.
- Two separate macOS development players started the Relay test. The development build succeeded with one deprecation warning from a test-only conditional directive. Release packaging is pending.

### First-person Relay match

- Two scripted macOS development processes with Metal rendering and separate anonymous profiles connected through live Unity Relay. The host received guest facing, pitch, walking, a fighter grab and release and a punch. Both saw the resulting damage. The test staged the rope location and a simultaneous knockout at 25 HP each. The rope grab and release passed. Both saw the draw award zero points and fighters reset to 100 HP.
- After the draw the guest used ordinary movement and punch messages against an idle host. Nine ring-outs produced a 9–0 win, which both players confirmed. A single rematch vote waited. Two votes reset both scores and began a new first-to-nine match. After the guest disconnected, the host returned to the lobby. The guest's checks observed stride, camera movement and knockout ragdolls. Logs are Verification/first-person-host.log and first-person-guest.log.
- On shutdown both development tests again logged four persistent allocations each. The earlier direct-mode diagnostic traced that count to Netcode GhostEntityMapping. This run did not collect new allocation stack traces. No package was changed.
- Removed the development probe through Pipeline. The macOS Apple silicon release succeeded with zero build errors and warnings. The editor rendered the menu, but Unity's automated mouse event did not activate the IMGUI button. The automated Relay test called the connection and action handlers. Manual menu interaction and a two-computer match still need verification.

### Menu input correction

- The project's Input System package documentation confirmed that legacy OnGUI input is disabled in this configuration. The previous overhead build and intermediate Mac release should not be used for invites. Replaced button and text entry handling with the installed Input System and retained OnGUI for drawing. Gameplay and network simulation are unchanged.
- In Editor Play Mode, synthetic Input System clicks selected Host Match, changed the target from 9 to 3 and activated Create Invite. A real invite was issued. Leave closed it. Clicking the invite field and sending six text characters and backspace left five characters. Clicking Practice vs CPU entered combat with the cursor locked. Escape and clicking Leave returned to the menu. Console showed zero errors or warnings during that test. Rebuilding both releases to include this correction.

### Final first-person packages, 27 December 2026

- The final macOS arm64 and Windows x64 builds each reported Succeeded with zero errors and warnings. The two player assemblies include the menu input correction and practice mode. Both have the same cloud project and service configuration. No development checks ship in either player. Reports are in Verification/first-person-macOS-build.json and first-person-Windows-build.json.
- The 46,206,671-byte First Person Windows ZIP passed CRC validation for all 250 entries. Each packaged binary and data file was compared byte-for-byte to the build output. The ZIP includes How to play.txt and excludes Unity's backup folder. See Verification/first-person-Windows-archive.txt.
- Using the final project scripts, an automated Play Mode guest clicked the invite field, typed an actual code, clicked Join and connected over live Relay to a separate standalone development host on this Mac. The guest used simulated keyboard input to walk, grab and release a rival, punch and grab a rope. The system clipboard was left alone. No separate PC or Windows game was run.
- This second Relay match finished 9–0. The guest clicked Rematch and saw a fresh match, then pressed Escape and clicked Leave. The host returned to the lobby and shut down normally. Both logs are under Verification/first-person-menu-guest.log and first-person-menu-host.log. The Editor reported zero console errors and warnings after this run.
- Launched the final Mac app in a 1280 × 720 window. Metal initialized and the process stayed running. See Verification/first-person-macOS-launch.log. The full match checks used development players and Play Mode, not the packaged Windows executable. Physical mouse and clipboard interaction with a friend remain unverified.

- On 27 December the macOS release joined a running Play Mode host on the same Mac using an invite code typed in the guest window. Relay showed two connected players and the first-to-three match reached Fighting at 0–0. Both windows remained open for manual play. This was a same-Mac test.

## Low-poly sparring pass

- Measured the old rules directly at the 50 Hz simulation rate. One approach and punch against a stationary fighter ended the round after 1.34 s. A scripted moving defender lasted 1.98 s. See Verification/sparring-before.log.
- Made two original fighters using Blender MCP. Saved the editable scene under Fighters/Corners.blend and imported two Unity prefabs through Pipeline. The import verified 24 separate mesh parts and 6,008 triangles. Combat and build tests for this pass are pending.
 
Sparring verification — 16 simulation checks passed including guard direction, stamina recovery, 12/2/17 damage, double knockout, edge saves, fall scoring and reset. See Verification/sparring-defense.log. Release builds and distribution pending.
 
## Duel physics work

Updated RingMatch, RingGame, RingPresentation and RingPuppet. Directional grips, tension limits, speed and angle based shove, torso balance and spring ropes use the same host tick. Protocol 7 adds torso offset. The first 37 simulation assertions passed, including the backward grab regression and nine wins. Pending release and network checks.

## Impact development

Saved the incoming Duel code and docs before changes. First pass staged for host-driven body physics, region injuries, equipment, upgrades, arenas, camera options and a condition HUD. Compile, behavior and release checks pending.

## Impact · 27 December 2026 · development checks

- Added a smoothed first-person swing, local wind-up prediction, brief input buffering, movement and camera filtering, a 15-region body model and condition display, balance recovery and throws. Added three alternative arenas, 19 traits and six hand items. Match options select a map and allow Classic. Impact uses protocol 8.
- In the Mac editor, 46 Duel checks and 52 Impact checks passed. Two scripted development players on this Mac connected via Relay on Ice Rink. Confirmed guard, footsteps, grip/release, injury zone delivery, staged rope grab and draw, nine subsequent points against a passive host, card choices, 9–0 result, rematch, disconnect and return to lobby. Both logged four persistent allocations at exit. This does not establish fairness, Windows runtime behavior or performance across home networks.
- Game view captures on this Mac exposed misplaced diagram segments. Removed GUI rotations, recompiled and verified the corrected diagram, expanded values, lobby and card layout using staged states. The screenshot injuries are examples. No changes to player settings are needed.
- Next up are release compilation, archive inspection and cross-platform human playtesting. Evidence is under /Users/nathanolivier/Documents/ChatGPT/One Arm Open/Verification/Impact.

## Rubber Bones · baseline captured before edits · 28 December 2026

- Intended update is Rubber Bones v0.2.0 on the local Impact code. Last verified build is Impact v0.4.0, protocol 8. The old public v0.2.0-responsive link is unrelated.
- Local snapshot refs/checkpoints/onearmopen/pre-rubber-bones-20261228-084337 at 5e823207a56594bb84ef472e2dda9aaf0aff156e includes untracked gameplay, prefabs and settings. The rolling MCP log was excluded. HEAD, staging and working files were preserved.
- Mac editor 6000.7.1f1, clean scene, no current Console errors or warnings. Baseline passed 46 Duel and 52 Impact checks and all four map combination suites. Fixed 20 ms simulation, two fighters, warmed median of nine samples using a bound Tick delegate in the Mac editor. Idle 60.01 µs/tick, repeated turns 58.33 µs/tick. Zero managed bytes per tick measured on this thread. Excludes rendering and transport. No head delta over six seconds at idle, 2.66 degrees of shoulder rotation before impact, 0.457 m coast in 260 ms and 160 ms to change direction.
- Existing network limitations include unverified latency across home networks, no remote Windows test, no reconnection into an active round, differing local and host body poses, and persistent allocations reported when quitting prior test players. See Verification/RubberBones in the adjacent ChatGPT/One Arm Open workspace for raw results.

### Rubber Bones · editor pass

- Added joint limits, weight transfer, independent hip and torso response, inertia, traction, recovery steps, pose-driven limbs and configurable drives. Kept the 50 Hz host, protocol 8, the existing round rules and all three fighter prefabs. The head mesh and its contact radius are scaled together.
- Passed 24 host physics checks, 46 Duel and 52 Impact checks, and all 532 staged pairings in the macOS-targeted editor. Mac development build build_f3d2e03038bc succeeded with zero warnings and errors. The two development players reached a live Relay round on The Ring, observed damage and rope grips, then replayed a simultaneous KO with no point. Full match and release checks still pending at this checkpoint.

### Heavy Hands v0.3.0 · pre-change validation · 28 December 2026

Rubber Bones was the last verified local milestone. Verified the clean editor and 127 assertions before editing. The repeat benchmark showed zero idle root drift, 0.601 m of coast, 120 ms reversal and 25.45 degrees of shoulder travel. Measured median tick time was 97.16 µs idle and 100.78 µs moving with this editor load. Snapshot b03aeb555c18ecd392e7f8cc2a35546e5dd76258 contains the incoming tracked and untracked project work, excluding rolling log changes. Heavy Hands implementation and network tests pending.

### Heavy Hands · first compile

Heavy Hands compiled in Unity. The same 127 prior assertions passed. The first 31 combat assertions cover seven strikes, single resolution per swing, stamina, lift, side force and all three two-hit follow-ups against moving physics bodies. Network and release verification still pending.

### Heavy Hands · Relay test

All 103 new simulated assertions passed in the editor. The initial run registered a straight when the test guest arrived too close for a running strike. In the second run the guest clicked earlier and kept moving. The host and guest matched all seven forms and three follow-ups on damage, zone and swing identity. The scripted double KO, nine ring-outs, rematch, disconnect and both exits passed on the two local Mac players. The existing four-allocation warning recurred at exit. Another test is planned after glove smoothing, including a replayed action and a counter. Release builds pending.
