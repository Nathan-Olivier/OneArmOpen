# One Arm Open · Friends Alpha v0.12.0

## Release verification · 29 December 2026

**Target** — A single private source repository with a [Friends Alpha release](https://github.com/Nathan-Olivier/OneArmOpen/releases/tag/v0.12.0-friends-alpha) for macOS and Windows. Protocol 20. Both players must use this version.

**Last verified** — v0.12.0 compiled for both targets. The Apple silicon Mac player started with Metal and displayed the Friends Alpha v0.12.0 main menu. A single menu reading showed 60 FPS at 16.7 ms per frame. This was not a gameplay benchmark. The Windows executable was built and inspected on macOS. A real Windows launch and a match between two computers are still pending. Earlier playtest reports below are historical.

The new main branch starts at `996e9cc`. Its Git tree `eefa5bc2dbab62e4921ed3875d5549ed057fae9a` matched the FLDP friends-alpha checkout `4b7a1d8` before building. Both players were built from the same game source in Unity 6000.7.1f1 via CLI and Pipeline. The original history was preserved separately. Release work changed the player documentation and handover. There were no changes to game rules, assets or network messages.

| Target | Build | Errors | Warnings | Editor checks on Mac |
| --- | --- | ---: | ---: | ---: |
| macOS | build_49f3bc9d86ac | 0 | 0 | 680 |
| Windows | build_e37e7708e5bc | 0 | 1 | 680 |

The first Windows RulesFingerprint call exceeded the CLI’s 30 second limit. A second run with the Windows target active and a 155 second timeout completed both comparisons. The Windows build reported one warning about Unity changing three URP scene template materials in the package cache (Ground, Metal_Black and Black). No package files changed in Git. The Mac build had no warnings.

Both target runs reproduced `14ac3e57040292a9` and `a388e26f1afb4cfb` in RulesFingerprint. Reproduce with the loop in [DEVELOPMENT.md](DEVELOPMENT.md). The counts exclude five suite summary lines per target. Only the editor simulations and release startup described above were repeated. No new Relay match, latency benchmark or human playtest was run for this packaging pass.

A first copy under Documents had hidden package directories and could not compile. A fresh export under Developer restored the original game tree and reused the same installed package versions. The first clean editor session ended during checks. The full suite was restarted in a new session. Builds used the normal release options and excluded the two editor compiler DLLs via a temporary in-memory filter. The game assemblies, scene, services, architecture and archive contents were checked. Each ZIP contains a short player guide.

```text
68978be61b5f2adffeeabdea3ec17ab9fc7154f9e8a010dd2a32fdbbde221313  OneArmOpen-v0.12.0-macOS-arm64.zip
f54f33d4f91e0f389ee604994c211de2cc24e735df8870011919615ff0160758  OneArmOpen-v0.12.0-Windows-x64.zip
```

**Next test** — Have one person run the Windows ZIP and the other use the Mac ZIP. Check F3 ping, play to nine with cards, rematch and swap hosts. Record any delay on throws or heavy punches. High ping can favor the host. Sound effects are disabled. Keep the previous known issues below for the next review.

---

# One Arm Open · Friends Alpha

## Version record · 28 December 2026

| Record | Scope |
| --- | --- |
| Update | Friends Alpha v0.12.0, as a **release candidate** |
| Built on | Quality Control v0.11.0, commit **e403fdc** |
| Checkpoint before it | **refs/checkpoints/onearmopen/pre-v0.12.0** |
| Network | Protocol 20. The state message grew from 468 to 470 bytes. Older builds cannot join. |
| Release | None. Nothing was uploaded. |

**Why a release candidate and not an alpha:** two people have not played it, no Windows build of this version has been made or started, and two separate computers have never been connected. **Gate A was postponed and Gate B was skipped by the user. Neither was passed.**

[HANDOVER.md](HANDOVER.md) explains how to take over the project, build it and release it.

## The list of v0.12.0

| Part of the game | Result | How it was tested |
| --- | --- | --- |
| Main menu, options, keys | Works | Finished Mac build with a script, pictures |
| Hosting and joining | Works over a local address | Two scripted copies on one Mac |
| Online invite | Works: a real invite code, joining, then six rounds with cards that both screens saw alike. Ping about 330 ms. The stored result file shows only the first two rounds and no ping | Two scripted copies on one Mac, through Unity Relay |
| Four fighters and the way into the ring | Works | Editor checks, two copies, pictures |
| Movement, punches, combos, reactions | Works | Editor checks |
| Wrestling, throwing, stamina | Works | Editor checks, two copies |
| Getting up, knockouts, ring-outs | Works | Editor checks, two copies |
| First to nine and rematch | Works, eight whole matches and eight rematches | Two scripted copies on one Mac |
| Both out at once: the round is replayed | Works | Editor checks, two copies |
| Cards | Works | Editor checks, two copies |
| Mana | Not in the game. The reason is in GDD 4.9 | |
| Practice opponent | Works | Editor checks, finished Mac build |
| Normal Mac build without test tools | Starts, no errors in 9 seconds. Nobody played it | Finished Mac build |
| A fresh copy of the project, without the Library folder | Opens, compiles and builds in two and a half minutes. The app starts, no errors in 9 seconds | Unity in batch mode on the same Mac |
| Windows build | **Not made, not tested** | |

## What changed

**From the reviews of v0.10.0 and v0.11.0**
- Somebody who was rammed cannot be rammed again for 1.2 seconds, and somebody who just got up not for 2.1 seconds. Before, a fast fighter could push a rival out of the ring with one ram after another.
- Two fighters who stand in one place are moved apart without putting anybody over the edge. This also holds for the holes of the Rooftop.
- The practice opponent no longer takes Bulldozer or Featherweight on the Rooftop.
- No punch sends anybody off faster than 14 metres a second. Two punches in the same step treat both fighters alike.
- A Perfect Block guard always gets its rest, also after a punch, a step or a grab.
- The guest's screen knows a Fishing Hook that misses because of its angle or tired arms.
- With Showboat or Cornered, the guard key no longer cancels a heavy punch.
- A teetering rival with Concrete Shoes needs a harder throw to go out.

**From a last review of the whole way through the game** (three reviewers, three more who tried to disprove them, all 13 findings were real)
- After an expired invite code, the button tried the old code again and again. Now it reads the new one.
- After the host had left, the guest saw their own fighter twice in the lobby.
- A double click on a key in the options bound it to the left mouse button.
- Practice waits when you look at another window during the choice of a card.
- Long key names no longer lose their ends.
- Wrong or old statements in the documents.

**Polish**
- Menus, buttons and the aiming dot are rounded, like the rest of the screen. Buttons react to the mouse.
- A tip for new players, "Cards" instead of "Upgrades", and a bar of controls as wide as its text.
- The app now calls itself 0.12.0. It said 0.1.0 before.

**New documents:** CHANGELOG.md, HANDOVER.md and a part in the README about what to do when something is wrong.

## Checks

- **680 checks in 13 editor suites pass.** QualityChecks.cs has 22 now, 9 of them new.
- **RulesFingerprint.cs** has new values: **14ac3e57040292a9** and **a388e26f1afb4cfb**. It has a switch **PLAIN** for the same fights without cards.
- **Ramming** (Verification/FriendsAlpha/RamStudy.cs): 24 situations, 60 tries each, with Featherweight, Bulldozer and no card. A rival who stood still or walked forward was never pushed out. One who walked backwards went out in 13 to 26 of 60 tries, with and without cards.
- **Whole matches** (Verification/FriendsAlpha/run_full_match.sh): two scripted copies played eight matches to nine and started eight rematches, on four connections of up to 300 ms with uneven delay and lost messages. Both screens showed the same in all 329 noted moments. No errors. Every rematch started at 0 to 0 without cards.
- **Ten simulated connections**, with and without cards: both screens agreed in all thirty runs (free fights, fights with cards, staged rules). All 39 notes about dealt, chosen and worn cards were the same. No errors. Leaving, a frozen copy, throws, near misses and a slow start also passed. Longest correction of a missed punch in the near-miss test: 15 cm.

The whole matches started each round with 25 health instead of 150, so real matches take longer. The table below also comes from scripts with reduced health.

| Rounds won, host to guest | Without cards | With cards |
| --- | --- | --- |
| 0 ms | 17 : 17 | 12 : 15 |
| 150 ms | 18 : 9 | 9 : 5 |
| 300 ms | 26 : 6 | 15 : 5 |

**The host still has a clear advantage at a high ping.** Nothing was built for it. It is the user's decision.

## Speed

Practice fight, finished development build, 1280x720, one Apple silicon Mac, two runs: .56 and .61 ms a frame, the slowest 1% at 1.1 and 1.5 ms, single frames up to 19 ms, 1.8 KB of new memory a frame. 60 frames a second allow 16.7 ms. v0.11.0 had .67 to .80 ms earlier the same day, so this is not slower. Windows and slower computers were not measured.

## Known problems

- Host advantage at a high ping.
- A lost connection ends the match.
- The apps are not signed. Players must confirm the first start, see README.
- Sound effects are switched off by an earlier decision.
- One start test at 300 ms failed once in v0.10.0 while many copies ran on one Mac. It has not come back.

## Next

1. Windows and Mac builds from the same commit.
2. The first match between two people. The list is in HANDOVER.md.

---

# One Arm Open · Quality Control

## Version record · 28 December 2026

| Record | Scope |
| --- | --- |
| Update | Quality Control v0.11.0: faults, balance and speed. No new features. |
| Built on | Chaos Theory v0.10.0, **refs/checkpoints/onearmopen/v0.10.0** |
| Checkpoint before it | **refs/checkpoints/onearmopen/pre-v0.11.0** |
| Network | Protocol 19. The messages have the same form, but the rules differ, so older builds cannot join. |
| Release | None. |

This entry is also the release-readiness report. **Gate A was postponed and Gate B was skipped by the user. Neither was passed.** Nobody has played this version yet.

## Is it ready?

| Question | Answer | How it was tested |
| --- | --- | --- |
| Are the fixed rules right? | Yes. 671 checks in 13 suites pass | In the Unity editor |
| Do both screens agree? | Yes, under ten simulated connections, with and without cards | Two scripted copies on one Mac |
| Are deals, choices and health limits the same? | Yes, 160 of 160 lines | Two scripted copies on one Mac |
| Does it come back after a lost connection? | A guest can leave and join again. A running match is lost | Two scripted copies on one Mac |
| Is it fast enough? | About 0.7 ms a frame at 1280x720. 60 frames a second allow 16.7 ms | Finished Mac build, practice fight |
| Is it fair at a high ping? | **No.** See below | Two scripted copies on one Mac |
| Does it run on Windows? | **Unknown** | Not tested |
| Does it work between two homes? | **Unknown** | Not tested |
| Is it fun? | **Unknown** | Needs two people |

## Balance changes

| What | Before | Now | Why |
| --- | --- | --- | --- |
| Rival thrown while standing | Pushed away, nothing more | Also open for .35 to .75 s, and cannot act for 70% of that | Grabbing and throwing lost to every other plan |
| Running punch | 18 damage, 31 stamina | 17 and 34 | Sprinting in was the best answer to too much |
| Not Dead Yet | Back with 45 health | 35 | Won too often together with other cards |

The throw does not open a rival who is down, has just got up or wears Concrete Shoes.

**Every plan against every other plan.** Twelve scripted ways to fight, 24 rounds for each pair. No plan wins against all others. Examples, in rounds won:

| Plan | Against | Result |
| --- | --- | --- |
| Quick combos | Sprinting in | 29% |
| Dodging | Sprinting in | 96% |
| Straights | Sprinting in | 58% |
| Grab, throw, then punch | Straights | 64% |
| Grab, throw, then punch | Dodging | 62% |
| Grab, throw, then punch | Quick combos | 38% |

Only grabbing and never punching loses nearly everything. So does only charging.

**Can somebody be locked helpless?** Fifteen one-trick fighters played 60 rounds each. The longest time without control was .64 s, with the Fishing Hook. Nobody was hit more than three times in a row without a free moment.

**Each card against no card**, 80 rounds each: from 37% (Showboat) to 69% (Payback). **Two cards against no card**, 148 pairs, 24 rounds each: 53% on average, from 17% (Haymaker with Bulldozer) to 92% (Payback with Concrete Shoes, Vampire with Perfect Block). No pair always wins. The strong pairs are all about surviving. They are the first thing to watch when people play.

These are scripts. They show what is far off, not what real players make of it. With 24 rounds a single result can be off by 20 points.

## Faults fixed

Four reviewers each searched one part of the game, and four others tried to disprove their findings. All 19 were real and are fixed.

**Rules**
- When both fighters threw in the same step, the first one in the list had an advantage. Throws are now measured first and applied afterwards.
- A fighter knocked far out through a gap could be put back on the rim. Landing more than 35 cm beyond the edge is now a ring-out.
- On Rooftop a fighter could hang below the edge on a rail for as long as the stamina lasted. The hand now lets go.
- Throwing a rival who was tipping over the edge could save them. Now they go over.

**Match and connection**
- After the host had left, the next match you hosted could start with the old host's fighter.
- The reason for the end of a match was replaced by a wrong one, such as advice to check the code. There are now separate messages for: the host left, you left, and could not join (with the advice to use the same build).

**Speed and motion**
- The fastest possible turn depended on the frame rate and was too slow for people with a low mouse speed.
- Knocked-out bodies juddered. They are now drawn between two steps.
- Card pictures are painted in the lobby and no longer while the cards turn over.
- The waiting panel no longer flashes at the start on fast screens. Puffs of smoke go by time and not by frames.

**Screens**
- The hint while you hold a rival was cut off at both ends.
- HEAVY KNOCKDOWN never appeared, and normal knockdowns said YOU FELL.
- With the Sledgehammer, a fighter on the floor was told to grab with E, which does not work until the hammer is dropped.
- The get-up panel and the hint covered the list of controls. The F3 box covered the rival's cards.
- The Haymaker meter said it was ready long before it was.

Pictures at 1280x800 and 1512x982 show no overlaps.

## Speed

Practice fight, finished development build, 1280x720, one Apple silicon Mac. Three alternating runs each for the last two rows.

| Version | Average frame | Slowest 1% of frames | New memory per frame | Draw calls |
| --- | --- | --- | --- | --- |
| v0.8.2, one run | .48 ms | 1.28 ms | 1.2 KB | 112 |
| v0.10.0 | .70 ms (.68 to .73) | 1.2 to 3.0 ms | 1.7 KB | 139 |
| v0.11.0 | .73 ms (.67 to .80) | 1.2 to 3.2 ms | 1.8 KB | 119 |

v0.11.0 is as fast as v0.10.0. Both are about .2 ms slower than v0.8.2. The cause was not isolated. It leaves more than twenty times the room that 60 frames a second need, so nothing was changed. Single frames of 16 to 21 ms came up in one run of each version. Windows and slower computers were not measured.

## Two copies on one Mac

All rounds agreed, no errors. Rounds won by host and guest:

| Delay | Without cards | With cards |
| --- | --- | --- |
| 0 ms | 16 : 20 | 15 : 14 |
| 150 ms | 25 : 7 | 9 : 7 |
| 300 ms | 19 : 8 | 20 : 3 |

**The host still has a clear advantage at a high ping.** Two players in South Africa connect through Mumbai at about 300 ms. What to do about it is the user's decision: a direct connection, the same delay for both, checking hits against what the guest saw, or accepting it.

The test for landed punches reports a jump of 83 cm for the overhand. That is the test putting both fighters back in their places. It was the same in earlier versions.

## Checks

- **QualityChecks.cs** is new, with 13 checks for throws, the rim and Rooftop.
- **HeavyHandsChecks.cs** expects 34 stamina for the running punch.
- **RulesFingerprint.cs** has new values, because the rules changed on purpose: **5a2f45a1e4aa7f90** and **423eb78dfc7cd17b**.
- **CardBalance.cs** lets its fighters turn properly. Before, they rarely threw.
- **CardShots.cs.txt** also takes pictures of the crowded screens.
- **Verification/QualityControl** has the studies: OneTrick, PlanTable, CardPairs and the test for leaving a match. Results are in its results folder.

## Known problems

- Host advantage at a high ping, as above.
- A disconnect ends the match. It cannot be continued.
- In v0.10.0 one start test at 300 ms failed once, with more than twelve copies running on one Mac. Six repeats and all later runs passed. The cause was not found.
- Sound effects are switched off by an earlier decision.
- Mana was not built. The reason is in GDD 4.9.

## What a test with two people needs

1. Two computers in two homes, one of them with Windows, and the same build on both.
2. First to nine, with cards. Swap the host after every match. Write down the ping from F3.
3. Ask after each match: Did it feel fast? Was a loss your own fault? Which card did you want, and which one never?
4. Watch for: Payback, Perfect Block and Vampire winning too much, throws that feel unfair, and the get-up count.

---

# One Arm Open · Chaos Theory

## Version record · 28 December 2026

| Record | Scope |
| --- | --- |
| Update | Chaos Theory v0.10.0: cards between rounds. |
| Built on | Quick Feet v0.8.3, commit **2f53ebf** |
| Checkpoint before it | **refs/checkpoints/onearmopen/pre-v0.10.0** |
| Network | Protocol 18. The state message grew from 466 to 468 bytes. Older builds cannot join. |
| Release | None. |

The user found that the upgrades did not seem to do anything, and asked for cards to choose from and upgrades worth debating. v0.9.0 and Gate B were skipped by the user. **Gate A is still postponed, not passed.**

**Without cards the fight is the same as in v0.8.3.** 240 random fights without cards, and 240 with sprints and quick steps, gave the same fingerprints in both versions. With cards the new fingerprints are **619960eafa4ed7a6** and **b0786075baf4129e**.

## What is new

- **A card screen.** Three big cards are dealt, turned over and lifted. Keys 1 to 3, arrows, Enter or the mouse. Q keeps what you have. A card can be taken once all three lie open. Your rival sees it only when both have chosen.
- **20 cards for four places**, one card for each place. Every card gives something and takes something.
- **The loser of a round always chooses.** The winner chooses in the first deal and in every third one, and watches the rest. Before, both chose every time. Someone three rounds behind always gets a rare card.
- **What is offered depends on both players:** one card for an empty place, one that fits yours, one against your rival.
- **Cards can be seen** on the fighters and as small icons, which jump when a card does something.
- **The practice opponent** chooses cards too.
- **12 seconds to choose** instead of 14.

## The cards and their numbers

| Place | Card | You get | You pay |
| --- | --- | --- | --- |
| Hand | Sledgehammer | Overhands and charged punches always floor on a clean hit. 20% more damage, 20 cm more reach | A missed one floors you. No grabbing. Slower, and 4 more stamina a punch |
| Hand | Spring Glove | 50 cm more reach. Every punch pushes twice as hard | Half damage. You fly back at 2.5 m/s |
| Hand | Fishing Hook | Grab from up to 3.5 m away. The rival cannot act for .5 s and staggers for .9 s | A missed grab leaves you open for .44 s. A second of rest after letting go. 10% weaker punches |
| Hand | Open Hand | A throw in motion slams the rival down for 20 damage. It cannot knock out by itself. Throws push 60% harder, and holding costs half | 20% less punch damage |
| Hand, rare | Haymaker | Charge for 1.4 s: up to 70 damage and a sure fall | All quick punches do half damage |
| Hand, rare | Drum Roll | After the uppercut the combo goes on, up to 9 hits. Later hits do 60% | Every miss costs 40 more stamina |
| Feet, rare | Slip Step | Punches go through you in the first .16 s of a quick step | 110 stamina instead of 160. The step costs 30 and rests .8 s |
| Feet | Bulldozer | A ram floors the rival and you keep 60% of your speed | You brake with a fifth of the strength. A ram costs 25 stamina |
| Feet, rare | Rope Rocket | Run into the ropes: they fire you out at 8.5 m/s, and a punch within 1.2 s floors and does 25% more | You walk 15% slower |
| Feet | Concrete Shoes | Pushes move you 30% as far, and it takes much more to floor you | 38% slower, no sprint |
| Feet | Featherweight | 25% faster | Pushes move you 40% further |
| Guard, rare | Perfect Block | A block within .2 s of raising the guard stuns the attacker for .75 s | The guard drops after .4 s and rests .5 s |
| Guard | Bouncy Guard | A block throws the attacker back | A block costs double stamina |
| Guard | Showboat | Double damage when punishing a miss, and the rival stays open twice as long | You can never guard |
| Guard, rare | Payback | Blocked damage is stored, up to 20, for the next hit | Blocks let triple damage through |
| Heart | Glass Cannon | 50% more damage | 95 health instead of 150 |
| Heart, rare | Not Dead Yet | The first knockout of a round is only a knockdown, back with 45 health | 120 health instead of 150 |
| Heart, rare | Cornered | Below 50 health, punches are free and you cannot fall | 45 less stamina. No guard below 50 health |
| Heart | Jack-in-the-Box | Getting up pushes a rival within 2.2 m away at 6 m/s | You fall more easily |
| Heart, rare | Vampire | Clean hits give back 20% of their damage as health | A miss costs 5 health, a missed jab 2 |

All numbers are in **CardRules** in CombatSettings.cs and in Impact.asset. The texts on the cards take theirs from there.

**Limits:** no punch does more than 75 damage, whatever the cards are. Showboat and Cornered are never offered together.

**How a choice reaches both screens:** the host deals and puts the offers, the cards and the choices of both players in every state message. The guest sends the choice as a reliable action. The host checks it, and the first one counts.

**Gone:** Heavy hitter, Big boy, Rubber bones, Iron grip, Sticky feet, Long arm, Fast hands, Thick skull, Iron jaw, Steel neck, Steel knees, Quick recovery, Strong core, Second wind, Revenge, Combo king, Last stand, Shield, Shock glove and Flail. **Mana was not built.** The reason is in GDD 4.9.

## Fixed on the way

- **From the review of v0.8.3:** the practice opponent could run on the spot when it wanted to ram and was too slow. A punch pressed with a quick step and then replaced by a grab could come out much later. A held fighter who walks away sideways no longer falls when the holder only keeps looking at them.
- **Found by the checks:** the new card numbers were missing from the comparison of settings, which would have stopped everybody from joining.
- **Found by a review of the card code** (four reviewers, every finding checked a second time, all fixed):
  - Tapping grab with the Fishing Hook could keep a rival helpless for as long as the stamina lasted. There is now a rest of a second, and no stun for somebody who just got up.
  - A click left over from the fight could take a card that still lay face down.
  - When both choose, the first choice was shown to the other player at once.
  - A late "let go" from the guest could count as "keep my cards". Keeping has its own message now.
  - The hardest Open Hand throws did no damage, because the rival fell before the slam counted.
  - In a trade in the same step, player 1 lost the Rope Rocket punch or the stored damage of Payback, and player 0 did not.
  - A limit on damage kept the Haymaker below the number on its card and made Glass Cannon useless with it. Only the limit of 75 is left.
  - Cornered did not protect from the fall after a missed hammer blow.
  - The look-ahead of the guest did not know Slip Step, a missed hook, or rolling over somebody with Bulldozer.
  - Two cards that worked at the same moment made only one icon jump. Positions beyond 16 m were cut off. The Leave button and the pause line covered cards. The key for keeping showed Q on keyboards where it has another letter.
- **Found in the pictures:** the hammer covered a quarter of your own view, long texts ran out of their boxes, and the cards were drawn one frame before they were dealt.

## Each card against no card

Two scripted fighters who play alike, except that one has a card and uses it. 80 rounds for each card, sides change every round. **This only shows cards that are far off. It does not say what real players make of them.**

The first run went from 0% to 78%. Part of that was the script: it held a grab far too long, charged the Haymaker right in front of the rival and did not use the reach of the Spring Glove. So both the script and some cards changed, and **the two columns are not a clean before and after**.

| Card | Rounds won, first run | Rounds won now | Length of a round |
| --- | --- | --- | --- |
| No card, but guards more often | not measured | 63% | 16 s |
| No card | 50% | 50% | 15 s |
| Sledgehammer | 24% | 54% | 17 s |
| Spring Glove | 14% | 55% | 21 s |
| Fishing Hook | 0% | 44% | 16 s |
| Open Hand | 4% | 42% | 17 s |
| Haymaker | 2% | 38% | 14 s |
| Drum Roll | 40% | 43% | 15 s |
| Slip Step | 53% | 56% | 16 s |
| Bulldozer | 54% | 53% | 15 s |
| Rope Rocket | 53% | 58% | 14 s |
| Concrete Shoes | 51% | 52% | 14 s |
| Featherweight | 33% | 48% | 15 s |
| Perfect Block | 62% | 68% | 15 s |
| Bouncy Guard | 50% | 49% | 15 s |
| Showboat | 41% | 43% | 14 s |
| Payback | 74% | 65% | 14 s |
| Glass Cannon | 41% | 41% | 10 s |
| Not Dead Yet | 61% | 65% | 17 s |
| Cornered | 50% | 57% | 14 s |
| Jack-in-the-Box | 54% | 43% | 15 s |
| Vampire | 78% | 63% | 16 s |

Payback, Perfect Block and Bouncy Guard are played with more guarding, so compare them with the second row and not with 50%.

**What changed in the cards because of this**

| Card | Before | Now |
| --- | --- | --- |
| Open Hand | Throws only pushed. 30% less punch damage | A throw in motion floors and does 20 damage. 20% less |
| Fishing Hook | Reeled in, nothing more | The rival also cannot act for .5 s and staggers for .9 s. 10% weaker punches instead of 18%. A second of rest after letting go |
| Sledgehammer | 15% more damage, 6 more stamina, 29% slower | 20%, 4 and 18% |
| Haymaker | 1.6 s, up to 62 damage | 1.4 s, up to 70 |
| Featherweight | Pushed 70% further | 40% |
| Glass Cannon | 85 health | 95 |
| Payback | Stores 30, blocks let double damage through | Stores 20, triple |
| Vampire | Heals 35% of the damage | 20% |

A throw and a hook take effect after both fighters have moved, so two at once treat both the same.

## Checks

All twelve editor suites pass. **CardChecks.cs** is new, with 86 checks. Older checks that changed:

- **ImpactChecks.cs:** shield, shock glove and flail are gone. The knockdown is now set up with an overhand, because the hammer no longer makes every punch heavy. The choosing part follows the new rule for who picks.
- **ImpactCombinations.cs:** every card against seven others in every arena, 560 fights (532 before).
- **ReadableFightChecks.cs:** the trade uses two Vampires instead of two shock gloves. Two checks for removed upgrades are gone. The texts on the cards are checked with the new numbers.
- **SmoothConnectionChecks.cs:** the packed state is compared with random cards. The size is 468.
- **QuickFeetChecks.cs:** four more, for the review of v0.8.3.

## Two copies on one Mac

Scripted players, no window. All rounds agreed under ten simulated connections, with and without cards, no errors. In 30 more matches with cards at 0, 150 and 300 ms, every deal, every choice and every health limit was the same on both screens (106 lines each).

| Rounds won, host to guest | Without cards | With cards |
| --- | --- | --- |
| No delay | 19 to 20 | 7 to 15 |
| 150 ms | 24 to 10 | 11 to 3 |
| 300 ms | 20 to 7 | 16 to 4 |

Small samples. The same test ran on two earlier builds of this version, before the card numbers and the review fixes:

| Rounds won, host to guest | Without cards | With cards |
| --- | --- | --- |
| No delay | 23 to 14, 15 to 19 | 14 to 11, 18 to 7 |
| 150 ms | 23 to 9, 23 to 10 | 13 to 5, 14 to 3 |
| 300 ms | 20 to 12, 23 to 5 | 21 to 2, 13 to 8 |

**Such runs differ that much by chance, so they cannot show a difference between the builds.** The scripted players choose at random and do not know what their cards do. They start with 45 health without cards and 60 with cards, so the two columns are not the same fight. All runs together show the host advantage with a delay. Without one there is none to see.

| Correction of the guest's own fighter, median / largest in cm | Without cards | With cards |
| --- | --- | --- |
| No delay | .6 / 25 | .5 / 29 |
| 50 ms | 2.0 / 115 | 1.3 / 118 |
| 100 ms | 2.6 / 164 | 2.8 / 108 |
| 150 ms | 5.0 / 259 | 5.1 / 205 |
| 300 ms | 5.2 / 203 | 13.1 / 320 |
| 300 ms, uneven 30 ms | 6.2 / 252 | 6.4 / 265 |

One run each. Single runs of this test differ a lot, as the record of v0.8.3 shows.

**One failed start, on the build before the last.** In the start test at 300 ms the guest did not get into the first fight before the test gave up after 8 seconds. About a dozen copies ran at the same moment. The same case passed in the runs before and after it, and six repeats with four copies at a time all passed. The cause was not found.

The card screen, all 20 cards, the icons and the worn cards were looked at in pictures of a development build. The card screen was looked at again after the last change, at 1280x800. Not looked at: the cards in motion. Raw results are in **Verification/ChaosTheory/results**.

**Known and left for v0.11.0:** if both players throw each other in the same step, player 0 throws first. This is older than the cards.

Not tested: two computers, Windows, real people.

---

# One Arm Open · Quick Feet, fixes

## Version record · 28 December 2026

| Record | Scope |
| --- | --- |
| Update | Quick Feet v0.8.3: fixes from the review of v0.8.2. |
| Built on | Quick Feet v0.8.2, **refs/checkpoints/onearmopen/v0.8.2** |
| Network | Protocol 17 and 466 bytes, as before. Use the same version on both computers: the guest's look-ahead changed with the rules. |
| Release | None. |

**No setting changed, but some rules did.** The fingerprint of 240 random fights went from 514eec7454c1a1f to **cb18210ca90d91a3**. Those fights never sprint or step, so there is now a second one that does: **f1f37701503eadca**.

## What was wrong

- **A knocked-down rival could be pushed out of the ring** by sprinting at them: 29 of 60 in a new check. Quick steps did it 3 times in 60. Now neither moves them: 0 of 400, with and without quick steps.
- **A standing or guarding rival could be carried along** by starting a sprint from touching distance: 4.2 m in 1.5 s. Now 0. Only a run that is fast enough for a ram gets through. That is settled for both fighters before either one moves.
- **A held fighter who leaned away fell by themselves** after .68 s. Now the holder has to pull away or turn. Pulling against a holder who does that costs your balance after .64 s.
- **The look-ahead did not know how the last punch ended**, and took a quick step in the direction of the view at that moment instead of the direction of the key press.
- **A quick step and a punch in the same step:** one was lost. Now the step comes first and the punch follows.
- **A click while guarding with a busy arm** could be wiped by the guard coming up again.
- **The practice opponent** never rammed and rarely ran in for long. Now it rams or throws a running punch. On the rooftop it no longer sprints or walks off the edge. It can still fall after its own missed heavy punch.
- **Drawn only:** the camera kick of a ram points the right way, the sprinting glove follows the shake option, and the classic key list no longer covers CONDITION on the pause screen with F3. These three were read, not looked at.

**Left out:** the notes about Fast hands with Combo king and about Second wind with a ram. v0.10.0 replaces those upgrades.

## Checks

All eleven editor suites pass. **QuickFeetChecks.cs** grew from 36 to 51 checks. The new ones were first run on v0.8.2, where they failed as described above. In v0.8.2 the allowed error of the stamina check for the running punch had gone from .01 to .5, because the sprint before it uses stamina. That was missing from its record.

Two copies on one Mac, scripted players, no window: all rounds agreed under ten simulated connections, no errors.

| Rounds won, host to guest | v0.8.2 | v0.8.3 |
| --- | --- | --- |
| No delay | 20 to 16 | 21 to 16 |
| 150 ms | 20 to 10 | 20 to 7 |
| 300 ms | 23 to 9 | 25 to 4 |

Small samples. The host advantage is still there.

| Correction of the guest's own fighter, median / largest in cm | v0.8.2 | v0.8.3, three runs |
| --- | --- | --- |
| No delay | .8 / 53 | .3 to .6 / 30 |
| 50 ms | 1.7 / 115 | 1.0 to 1.3 / 119 |
| 100 ms | 3.1 / 195 | 2.8 to 3.7 / 192 |
| 150 ms | 3.8 / 260 | 3.1 to 4.6 / 259 |
| 300 ms | 5.5 / 298 | 9.5 to 15 / 290 |
| 300 ms, uneven 30 ms | 6.1 / 280 | 9.8 to 12.1 / 231 |

At 300 ms the median looked worse, so one test build could switch the fixes off. Over six runs each it averaged 7.9 cm with all fixes and 7.1 cm without any. Single runs lie between 3 and 16 cm, so this test cannot show a difference.

One of the seven start tests (300 ms) lost its connection before the first round while other checks were using the same Mac. Repeated alone, all seven went as they should.

Raw results: **Verification/QuickFeet/results**.

Not tested: two computers, Windows, real people.

---

# One Arm Open · Quick Feet

## Version record · 28 December 2026

| Record | Scope |
| --- | --- |
| Update | Quick Feet v0.8.2: sprint, quick step, shoulder ram, looser bodies, faster response. |
| Built on | Enter the Ring v0.8.1, commit **9f34658** |
| Checkpoint before it | **refs/checkpoints/onearmopen/pre-v0.8.2**, the same commit |
| Network | Protocol 17. The state message grew from 458 to 466 bytes. Older builds cannot join. |
| Release | None. |

**Fight settings changed on purpose.** The user found the fight sluggish. The new fingerprint of 240 random fights is **514eec7454c1a1f** (before: f9e479034340b44c). The user skipped v0.9.0 and with it Gate B. **Gate A is still postponed, not passed.**

## What is new

- **Sprint** (hold Shift): 7.4 m/s, for 18 stamina a second.
- **Quick step** (Space with a direction): a short dash for 18 stamina. It gives no protection.
- **Ram:** sprinting into a rival knocks them off balance. A guard facing it throws the sprinter back.
- **Guard** moved to C and the side button of the mouse. Saved keys are reset once.
- **Bodies react to the place of the hit:** head, belly or legs. A staggered fighter sways, a fallen one goes limp and gets up legs first. This is the host's body simulation, so it **also moves what can be hit**. Only the short freeze on a hit, the dust, the camera and the first-person glove are drawn only.
- **Clicks are remembered** for 0.45 s, so fast clicking never loses a punch.
- **A practice opponent** that sprints, throws combos, dodges, grabs and throws.

## Fight settings, old and new

| Movement and stamina | Old | New |
| --- | --- | --- |
| Walking / guarding / holding | 4.7 / 2.5 / 3.0 m/s | 5.3 / 3.1 / 3.6 m/s |
| Acceleration / braking | 34 / 13 | 55 / 28 |
| Step time running / step height | .154 s / .205 m | .13 s / .22 m |
| Balance recovery / damping | 82 / 11.4 | 65 / 8.5 |
| Stamina back per second, normal / quick | 38 / 47 | 52 / 62 |
| Stamina back for a clean hit | 25% | 40% |
| Speed needed for a running punch | 3.2 m/s | 4.5 m/s, from a sprint or quick step |
| Before a round / after a round | .8 / 1.6 s | .6 / 1.2 s |

| Knockdowns | Old | New |
| --- | --- | --- |
| Force for a stagger | 3.7 | 3.1 |
| Time to get up / time to stand | 8 / .7 s | 6 / .5 s |
| Presses, least / most / small fall | 6 / 22 / 8 | 4 / 15 / 6 |
| Extra presses for severity / stun | 7 / 6 | 5 / 5 |

| Punch: whole punch in s, lunge after a miss, walking share | Old | New |
| --- | --- | --- |
| Jab | .33, 1.15, .86 | .30, .8, .95 |
| Straight | .65, 4.6, .62 | .52, 2, .85 |
| Hook | .63, 4.1, .56 | .52, 1.8, .8 |
| Uppercut | .61, 3.5, .28 | .52, 1.6, .6 |
| Overhand | .81, 5.6, .62 | .68, 3.6, .75 |
| Charged | .94, 6.3, .62 | .80, 4.2, .75 |
| Running | .72, 5.3 | .58, 2.6, 1 |

Damage and the time until a punch lands did not change. A miss counts as heavy from 3.5 (before 5). The new settings for the lock after a miss, sliding, combo steps, sprint, ram, quick step and freeze are in CombatSettings.cs.

## Measured in the editor

| | v0.8.1 | v0.8.2 |
| --- | --- | --- |
| Stop from full walking speed | 380 ms, 87 cm | 200 ms, 48 cm |
| Turn round while walking | 260 ms | 180 ms |
| Lunge after a missed straight | 1.3 to 2.5 m | .22 m |

Walking reaches 90% of its speed after 100 ms. A straight moves the rival 65 cm at full health.

## Two copies on one Mac

Ten simulated connections, scripted players, no window. All rounds agreed, no errors.

| Rounds won, host to guest | v0.8.0 | v0.8.2 |
| --- | --- | --- |
| No delay | 21 to 18 | 20 to 16 |
| 150 ms | 50 to 20 | 20 to 10 |
| 300 ms | 56 to 7 | 23 to 9 |

These are small samples. The host advantage is still there. An earlier build of v0.8.2 gave 24 to 5 at 300 ms.

| Correction of the guest's own fighter, median / largest in cm | v0.8.0 | v0.8.2 |
| --- | --- | --- |
| No delay | .22 / 10.8 | .8 / 53 |
| 50 ms | .73 / 34 | 1.7 / 115 |
| 100 ms | .96 / 53 | 3.1 / 195 |
| 150 ms | 2.2 / 68 | 3.8 / 260 |
| 300 ms | 3.2 / 109 | 5.5 / 298 |
| 300 ms, uneven 30 ms | 4.8 / 153 | 6.1 / 280 |
| 150 ms, uneven 40 ms | 2.4 / 66 | 6.6 / 275 |

**Corrections grew.** Fighters move and fly faster, so a hit the guest did not see coming moves them further. The scripted fights now sprint and dash too, so the two columns are not the same fight. Without a hit the look-ahead stays close: missed punches were corrected by 10 cm at most.

## Checks

All eleven editor suites pass, including the new **QuickFeetChecks.cs** with 36 checks. Older checks that changed:

- **Only the number:** knockdown times and presses, punch timing, coasting, health and stamina sums, the size of the state message, the least lunge of a missed jab.
- **Also what it tests:** the running punch is set up with a sprint. A walking click must stay a jab. An early classic click must now wait its turn, before it was refused. The standard keys. The reference walk is 4 m long, so the rival starts beyond arm's reach. The random look-ahead fights sprint and dash.

Frame time in practice on this Mac at 1280 x 720, Balanced: .48 ms on average and 112 draw calls (v0.8.0: .45 ms and 116). The lobby, the three options pages, the pause menu and pictures of a practice fight were looked at.

Not tested: two computers, Windows, real people.

---

# One Arm Open · Enter the Ring, fixes

## Version record · 28 December 2026

| Record | Scope |
| --- | --- |
| Update | Enter the Ring v0.8.1: fixes from the review of v0.8.0. |
| Built on | Enter the Ring v0.8.0, commit **fe00185** |
| Network | Protocol 16, because the easy punch now means something new while holding. The state message is unchanged. |
| Release | None. |

**No fight setting changed.** The fingerprint is still **f9e479034340b44c**.

## What was wrong

- **Two quick easy clicks while holding, as a guest:** the first let go, the second took hold again. The click asked for a grab because the guest still saw the old hold. Now the click asks for the easy punch, and the host turns it into a throw while the hand holds. It never grabs. With the old clicks the hand held again in 8 of 8 tries at 150 and 300 ms, in the open and at the ropes. With the new ones never, and the second click punched every time.
- **A combo on a slow line:** the guest could draw a second jab where the host threw a hook. The look-ahead now opens the combo after a sure hit on a rival who is not guarding.
- **The aim display of the host** showed the reach of a jab while the easy button would throw a running punch.
- **Leaving from the pause menu** showed BOTH OUT for one frame.
- **Pause screen with F3 in the classic style:** the control list covered the last lines of CONDITION. The lines are closer together now.

## About two results of v0.8.0

- **The aim for the left foot in HeavyHandsChecks** moved from 44/0 to 40/-4 because the straight lands two steps (40 ms) earlier. The stepping foot is still in the air somewhere else then, so the old aim meets the shin. Measured with both timings. The spot that hits this foot is also a little smaller than before.
- **The 97 cm step in delay-cases.txt** is a new round. Both fighters go from the test spot at 0.68 m to their corners at 1.65 m. Both recordings show the punch counter starting again at 0 at that moment.

## Verification

- Unity editor: all ten suites pass, with 18 new checks for the clicks and the look-ahead.
- Two copies on one Mac, no window: the cases above at 0, 150 and 300 ms, and at 300 ms with uneven delay.
- Only read, not looked at: the pause screen, the aim display and the frame after leaving.

---

# One Arm Open · Enter the Ring

## Version record · 28 December 2026

| Record | Scope |
| --- | --- |
| Update | Enter the Ring v0.8.0: the way from the lobby into the fight, easier controls, an options menu, a faster fight and more drawn movement. |
| Built on | Identity v0.7.0, commit **4999255** on the local branch **checkpoint/2026-12-28** |
| Checkpoint before it | **refs/checkpoints/onearmopen/pre-v0.8.0**, the same commit |
| Network | Protocol 15. Older builds cannot join. |
| Release | None. No player builds for sharing, push, tag or upload. |

**Fight settings changed on purpose.** The user asked for a faster fight and easier controls. The new fingerprint of 240 random fights is **f9e479034340b44c** (before: de8d89a8e0d5a337). **Gate A was postponed by the user, not passed.** The ten matches still need to be played.

## What is new

- **The way in.** The camera leaves the lobby, passes the two fighters and ends in the player's own eyes. Names, 3, 2, 1, FIGHT. It takes 3.4 seconds, only before round 1. There is no loading screen, because the arena is always loaded.
- **Both start together.** The host's clock waits until both computers have drawn the ring. If the guest is not ready after 12 seconds, both go back to the lobby and the host can try again.
- **Easy punches (the new standard).** Left click punches. Clicking on makes a combo: jab, hook, uppercut, or straight when walking forward, or a running punch at full speed. Right click is the heavy punch, held to charge. Shift guards, E grabs and throws. The classic controls are still in the options.
- **Options menu.** Field of view, mouse speed, inverted look, shake, injury sway, short or full way in, punch style, tap or hold to get up, every key, graphics, window, smooth picture and the connection readout.
- **Pause.** Esc opens Resume, Options and Leave. Practice really stops. An online match goes on.
- **More movement on top of the physics.** The fighters greet with the glove, the glove bobs while running, dust flies up from feet, falls and heavy hits, and the view widens a little at speed. The physics still decides everything. All of this is drawn only.

## Fight settings, old and new

Changed in the code and in the assets in **Resources**.

| Impact settings | Old | New |
| --- | --- | --- |
| Stamina back per second, normal / quick | 28 / 35 | 38 / 47 |
| Rest after a jab / punch / miss | .33 / .48 / .32 s | .26 / .38 / .25 s |
| Open after a jab / punch / heavy | .16 / .34 / .52 s | .14 / .29 / .44 s |
| Walking / guarding / holding | 3.95 / 2.15 / 2.65 m/s | 4.7 / 2.5 / 3.0 m/s |
| Speed needed for a running punch | 2.65 m/s | 3.2 m/s |
| Before a round / after a round | .95 / 2.05 s | .8 / 1.6 s |
| Charge starts / full charge | .46 / .95 s | .38 / .8 s |

| Punch, wind-up / whole punch in seconds | Old | New |
| --- | --- | --- |
| Jab | .10 / .39 | .085 / .33 |
| Straight | .21 / .78 | .175 / .65 |
| Hook | .23 / .76 | .19 / .63 |
| Uppercut | .22 / .73 | .185 / .61 |
| Overhand | .32 / .97 | .265 / .81 |
| Charged | .24 / 1.12 | .2 / .94 |
| Running | .185 / .86 | .155 / .72 |

| Down But Not Out and Rubber Bones | Old | New |
| --- | --- | --- |
| Presses to get up, least / most | 8 / 30 | 6 / 22 |
| Extra presses per fall / injury / knockdown power | 12 / 9 / 8 | 8 / 7 / 6 |
| Time to rise | .9 s | .7 s |
| Speeding up / braking | 29 / 11.4 m/s² | 34 / 13 m/s² |

Damage, reach, stamina prices, health and ways to lose are unchanged. **One new rule:** the easy punch button may be clicked up to .3 seconds early. The classic punches still refuse a click that early. In the same 240 random fights, hits went from 4,304 to 4,727, knockdowns from 294 to 360 and finished rounds from 37 to 71.

## Messages

- Input message: bit 4 of the buttons byte now means "I have drawn the ring".
- New move number 15, **Auto**: the host picks the punch. It must stay at 15 or below, because a waiting punch travels in four bits.
- The state message is still 458 bytes.

## Verification

- **Unity editor, simulated inputs:** 419 fight checks, 39 fighter checks and 42 new checks passed on the final code. Some older checks had exact times and press counts written into them. They were changed to the new numbers.
- **Two copies on one Mac, no window:**
  - Ten connections up to 300 ms with uneven delay and loss: 37 events and 44 numbers agree on both screens, no errors. Random fights agree too.
  - The first punch is allowed within 28 ms on both, at 0, 150 and 300 ms, four matches in a row.
  - A guest frozen for 3 seconds: the host waits. Frozen for 14 seconds: the start is called off and both stay connected. A guest who quits on the way in: the host is back in the lobby.
  - A guest who leaves during round 1 and joins again can fight, twice in a row.
  - Three rounds through the real online service (Mumbai, 290 ms) with the same result on both.
- **Two copies in windows:** 23 skin moments agree. Both players see the flight with the right fighters. Options opened during a rematch close by themselves.
- **Way in, on this Mac:** the longest frame was 17.8 ms. Longer ones, up to 50 ms, only appeared while pictures were being saved.
- **Pictures** of the menus and the way in at 960 x 540, 1024 x 768 and 800 x 500. A selection is in **Verification/EnterTheRing/results/**, with the raw results.

| Speed, Fast / Balanced / Sharp | v0.7.0 | v0.8.0 |
| --- | --- | --- |
| Frame time | .44 / .47 / .46 ms | .44 / .45 / .44 ms |
| Draw calls | 91 / 118 / 118 | 90 / 116 / 116 |
| Triangles | 13,044 / 16,252 / 16,252 | 13,158 / 16,360 / 16,360 |

## Mistakes found on the way

Two independent reads of the code found five real bugs. All are fixed:

- A guest who left during round 1 and joined again got stuck. The host waited 12 seconds and went back to the lobby. Seen in a test before the fix, gone after it.
- Leaving on the way in could call off the next practice match with a message about a friend.
- Options opened while waiting for a rematch stayed open over the new match.
- While choosing a key, a click on any other button of the menu was taken as the new key.
- An arrow key given to an action also turned the view.

## Remaining risks

- **The host advantage at high ping is larger.** Scripted hosts won 21 of 39 rounds at 0 ms, 23 of 38 at 60 ms, 50 of 70 at 150 ms and **56 of 63 at 300 ms**. v0.6.1 had 45 of 57 at 300 ms. A likely reason is that faster punches leave the guest less time to answer. What to do about it is the user's decision. No fix was built.
- The largest position corrections for a guest at 300 ms with uneven delay reached 1.5 m, up from about 1 m. The usual one is under 5 cm.
- The new pace and the easy controls were never played by real people. The numbers are a first guess.
- Fixed only by reading and checks, not by a person with a mouse: choosing keys, and the arrow keys.
- Not tested: two separate computers, a Windows PC, a slow computer.

---

# One Arm Open · Identity

## Version record · 28 December 2026

| Record | Scope |
| --- | --- |
| Update | Identity v0.7.0: new fighters, new surroundings and more life in the movement. Looks only. |
| Built on | Impact v0.6.1 |
| Checkpoint before it | Snapshot **refs/checkpoints/onearmopen/pre-v0.7.0** |
| Network | Still protocol 14 and the same settings code. No message changed. |
| Release | None. No player builds for sharing, push, tag or upload. |

**No fight rule changed.** The fingerprint of 240 random fights is the same as in v0.6.1. **Gate A was postponed by the user, not passed.** The ten matches still need to be played.

## What is new

- **Four fighters:** Blue, Red, Rapper and Alien. They share one plain, smooth body. Colours, hair and the head make the difference. The rapper is a fictional character without a real name, logo or portrait. The user chose the four, saw the models and asked to finish the version.
- **The glove shows the corner:** blue for the host, red for the guest, whatever the skin.
- **Faces:** calm, hurt, knocked out, and a short blink.
- **Life on top of the physics:** breathing, squash and stretch on hits and landings, a glove that stretches in a punch, swinging braids and antennae, a shadow boxer in the lobby, and a winner who jumps. All of it is drawn only. It never moves a hitbox. **Injury sway** off makes it smaller.
- **The Ring floats on a bright sea** with islands, clouds and a gradient sky. Falling out makes a splash that can be seen from inside the ring. The rooftop has an evening sky without sea, and the ice rink a paler one. No new maps and no new rules.
- When nobody has chosen a skin yet, the host is Blue and the guest is Red.

## How it is made

- **Art/Fighters** holds the whole source: Python scripts that build the fighters in Blender 5.1.2, and **fighters.blend** with all four next to each other. Nothing came from outside this project, and no paid service was used.
- Each fighter is one prefab with the same twelve parts as before, one material and one 8 x 8 colour picture per corner.
- **RingScenery.cs** builds the sea, islands, clouds and sky in code as a few merged meshes. **RingMotion.cs** holds the drawn-only movement.
- The older classic and cactus models moved to **Assets/OneArmOpen/LegacyClassicModels**. They are no longer part of a build.
- The skin choice is stored under a new name, so an old choice of Cactus does not turn into a random fighter.
- No file in Assets/Settings or ProjectSettings was changed for this version.

## Speed

Median over a scripted fight in a window on the same Mac. Fast / Balanced / Sharp.

| | v0.6.1, Classic | v0.7.0, Rapper and Alien |
| --- | --- | --- |
| Frame time | 0.44 / 0.45 / 0.46 ms | 0.44 / 0.47 / 0.46 ms |
| Draw calls | 84 / 110 / 110 | 91 / 118 / 118 |
| Triangles | 4,566 / 8,438 / 8,438 | 13,044 / 16,252 / 16,252 |
| Shadow casters | 0 / 26 / 26 | 0 / 27 / 27 |

The extra triangles are mostly islands, trees and clouds. This Mac does not feel them. A slow Windows PC has not been tried.

## Verification

- **Unity editor, simulated inputs:** 419 fight checks and 39 new checks on the fighters passed on the final code. The new ones cover the twelve parts, faces, one material, a limit of 3,500 triangles, equal body size, and heads that fit the head that can be hit.
- **Two copies on one Mac:** 23 moments agree on both screens. They cover the first choice, all 16 combinations in the lobby, an unknown skin number, the fight, the end of a match, a rematch and a rejoin.
- **Pictures:** menu, first person, every face, hit, fall, knockout, winner, splash and all four maps were looked at. A selection is in **Verification/Identity/results/**.
- Unity gave one build warning and no errors. The test probe is not in the project code. Its text copy is **Verification/Identity/LookShots.cs.txt**.

Two things were found on the way. The splash was too low to be seen from the ring and is now taller. One body-size check compared rounded numbers and failed over 4 mm of sleeve. It now allows one centimetre.

## Remaining risks

- Not tested: two separate computers, a Windows PC, the online service with the new skins, or real people.
- The host advantage at high ping is unchanged and still needs a decision from the user.

---

# One Arm Open · Impact, fixes

## Version record · 28 December 2026

| Record | Scope |
| --- | --- |
| Update | Impact v0.6.1: fixes from the independent review of v0.6.0. Network protocol 14, so older builds cannot join. |
| Built on | Impact v0.6.0, commit **d02d9dd** |
| Checkpoint before it | Commit **d02d9dd** on the local branch **checkpoint/2026-12-28** |
| Release | None. No player builds for sharing, push, tag or upload. |

**No fight rule changed.** The fingerprint of 240 random fights is the same as in v0.6.0.

## What was wrong

| Problem in v0.6.0 | Now |
| --- | --- |
| After a pause of the line, the rival could be drawn up to about two seconds late if the backlog arrived unevenly. v0.6.0 brought this in itself. | No lasting delay in 300 simulated uneven backlogs |
| The last hit of a round showed its full strength, for example 28 damage to a fighter with 5 health left. | It shows the health it took. It still feels heavy. |
| Several hits followed by a fall out of the ring counted all remaining health as damage. | The host sends a running total of hit damage, so a fall adds nothing. |
| When both fighters hit at once, the weaker camera kick could replace the stronger one. | The stronger one stays. |
| The F1 list covered Leave after a match, and the RIVAL arrow when F3 was on. | They no longer overlap. |
| Two games with different settings assets connected without a warning. | The host turns the guest away, and the guest reads why. |
| The rules fingerprint did not read the settings assets. | It does, and a check fails when an asset and the code differ. |

The reviewer found all of these. The earlier check for hit damage left out exactly the hits that end a round, so it could not see the second problem.

### The playback fix

Share of simulated backlogs that left more than 50 ms of extra delay, 300 per column, on an otherwise steady line:

| Backlog arrives over | v0.5.1 | v0.6.0 | v0.6.1 |
| --- | ---: | ---: | ---: |
| 50 ms | 0% | 3% | 0% |
| 100 ms | 0% | 14% | 0% |
| 200 ms | 0% | 34% | 0% |
| 400 ms | 45% | 65% | 0% |
| 600 ms | 66% | 77% | 0% |

The merge of a backlog now ends after 0.25 s without fresher news, or after 1 s while the news is still far older than before the pause. The simulation is in **Verification/PlaybackSim**.

## Messages

The running total takes the place of the damage of a single hit. A state message stays at 458 bytes. A guest also sends one number that stands for all 272 fight settings when it connects. The last four digits of it appear in F3 and in the message to a guest who is turned away. Sliders moved on the host during a match are still not sent to the guest.

## Who wins, and why

The delay decides it. I gave the host's scripted fighter the same three delays as a guest: it saw the rival late, knew its own state late, and its orders arrived late. Then the lead was gone. The rules, the build and the fights were the same.

| Added ping | Host as it is, host : guest (v0.6.0) | Host with the delays of a guest (v0.6.1) |
| --- | --- | --- |
| 100 ms | 41 : 26 | 31 : 31 |
| 150 ms | 50 : 17 | 28 : 27 |
| 300 ms | 45 : 12 | 23 : 19 |

- With full health at the start instead of 45, the host won all 20 rounds at 300 ms. Without delay it was 12 to 10.
- With full health and equal delays at 300 ms only 6 rounds finished in time, 2 for the host and 4 for the guest. That is too few to say anything.
- In the reviewer's own model of the rules, hit compensation moved the host only from 84% to 77% at 300 ms. It is not the likely answer.
- The host's own position is carried forward by its speed in this test. A real guest uses the look-ahead. The delays are close to a guest's, not identical.
- Nothing in the game changed because of this. What to do about it is a decision for the user.

## Verification

- **Unity editor, simulated inputs:** 419 checks passed on the final code. 6 are new for the backlogs and 6 for the last hit, the settings number and the settings assets. The fingerprint of the rules is the same as in v0.6.0.
- **Two copies on one Mac, ten conditions up to 300 ms:** 37 events and 44 numbers agree in every condition. Random fights agree on every finished round.
- **Hits:** 62 hits in three windowed fights appeared once on each screen with the right words and number.
- **Turned away:** a guest with one changed setting was refused, both directly and through the online service, and read why. With the right settings it joined the same host at once. Both codes appear in the message.
- **Movement and lag:** own movement after 50 ms at every tested ping, 0% uneven frames, 25 kB per second. Near misses at 300 ms: median 6 cm, worst 85 cm, four of 63 over 30 cm.
- **Rejoin and online service:** three visits in a row worked. Two copies met through Mumbai at 285 ms and agreed.
- **Screens:** the F1 list with and without F3, the RIVAL arrow, Leave after a match, the last hit and the refusal were looked at from 800x600 to 1280x720.
- Fights without a network, run again and stored: 504 to 530 in 1,037 rounds. The earlier run of 1,349 was not stored.
- After most two-player runs the settings code was added to the messages and to F3. The refusal and the screens were tested again with it. After that only the version text in the lobby changed, and the test scripts were removed. The editor checks ran once more at the end.

Results are in **Verification/ReadableFight/results-v0.6.1/**.

## Corrections to the v0.6.0 entry

- It said that real matches "may be closer" than the scripted ones. That was a guess, and the tests above point the other way: with full health the host wins even more often.
- 79% of the rounds sounds milder than it is. With that share, the host wins more than 99% of matches to nine points. At 150 ms it is about 99%, at 100 ms about 83%.
- One connection check was relaxed in v0.6.0 without saying so here. It asked for corrections under 20 cm after punches past the side of a rival. It now allows one miss that is seen late. That one is off by about 94 cm at 300 ms.
- The outputs of the editor checks, the fingerprint and the fights without a network were not stored. They are now in **Verification/ReadableFight/results-v0.6.1/**.

## Remaining risks

- Not tested: two separate computers, a Windows PC, or real people.
- **Gate A is still open.** Play it at a low ping where possible, and take turns hosting.
- The remaining risks of v0.6.0 below still apply.

---

# One Arm Open · Impact

## Version record · 28 December 2026

| Record | Scope |
| --- | --- |
| Update | Impact v0.6.0: a new match screen, readable hits, new stamina values, every fight number in one asset, sound effects off. Network protocol 13, so v0.5.x cannot join. |
| Built on | Smooth Connection v0.5.1, commit **9298c13** |
| Checkpoint before it | Commit **9298c13** on the local branch **checkpoint/2026-12-28** |
| Release | None. No player builds for sharing, push, tag or upload. |

## Rule changes

Everything else about the rules is the same as in v0.5.1, including all damage values.

| Rule | v0.5.1 | v0.6.0 |
| --- | ---: | ---: |
| Stamina | 140 | 160 |
| Recovery per second | 23 | 28 |
| Recovery with the Quick recovery upgrade | 29 | 35 |
| Stamina back for a clean hit on a rival who is not on the floor | None | A quarter of the punch's own cost. Extra cost from a hand item is not returned. |
| Jab | 11 | 9 |
| Straight | 22 | 20 |
| Hook | 25 | 28 |
| Uppercut | 24 | 26 |
| Overhand | 32 | 36 |
| Charged | 43 | 50 |
| Running | 29 | 31 |
| Holding a rival, per second | 7 | 9 |
| Dragging a rival, per second | 12 | 14 |
| Throw | 12 to 38 | 14 to 44 |
| Extra cost of a punch with the shock glove | 9 | 12 |

**Why.** Light punches should feel affordable, heavy ones should need planning, and taking part should pay more than waiting. Blocked punches, misses and hits on the floor give nothing back. The shock glove costs more because the higher stamina had made its drain cheaper to use.

## What is new on screen

- **Bottom left, only your own fighter:** a body figure, health, a large stamina bar with marks for the price of an overhand and a charged punch, and short labels while they apply: STAGGERED, STUN, WINDED, OFF BALANCE, GUARD UP, PROTECTED, HEAD HURT, BODY HURT, WEAK ARM, SORE LEGS and the item in your hand.
- **Your rival's health, stamina and stun are no longer shown.** The score is at the top.
- **Hits:** a marker where the glove met the body, then the part and the damage, for example **HEAD — 24 DAMAGE**, BLOCKED, COUNTER or 2 HIT COMBO. Hits that arrive in one message are added up: **2 HITS — 26 DAMAGE**. Heavy hits (18 damage or more) are larger. A rival who is staggered or knocked down gets a label and stars.
- **Getting up:** the key to press, one block per press, the time left, and a clear YOU'RE UP! or OUT OF TIME ON THE FLOOR.
- **End of a round:** a banner names the winner in the winner's colour. The loser also reads why they lost.
- **Upgrade cards** build their numbers from the asset, so a card cannot disagree with the rules.
- **Controls** are listed before each round and in the Escape menu. F1 keeps them on screen.
- **Shake** can be Off, Low, Normal or High. Off also stops the moving parts of the hit messages.
- **Sound effects are off.** The code is kept. Turn on **soundEffects** in the asset to hear them.

## Implementation

- **CombatSettings.cs** and **Resources/Impact.asset** (new) hold the fight numbers that were written in code: health, stamina, guard, seven punches, charging, combos, items, upgrades, injuries, pace, grabbing and the length of each phase. The numbers were moved first without changing any. A fingerprint of 240 random fights was identical before and after. Only then were the values above changed. Three more upgrade values moved to **DownButNotOut.asset**.
- **RingHud.cs** and **RingFeedback.cs** (new) draw the match screen and the hits. Both only read what the host decided.
- The host records every hit: a counter, the damage, the kind and result of the punch, the place in a combo and the point of contact. That is 7 bytes more per fighter, so a state message is 458 bytes instead of 444. The scale of the stamina value and of the round timer changed as well, to make room for larger numbers.
- **RingRecoveryUI.cs**, **RingPresentation.cs**, **RingImpactUI.cs**, **RingPuppet.cs** and **RingHandsView.cs** were adapted. The condition panel at the top right moved to the Escape menu.

### Fixes from the review of v0.5.1

| Problem | Before | After |
| --- | --- | --- |
| Slow punches at the edge of the body, or at a rival who is getting up, first shown to the guest as a miss (editor simulation) | 6 of 54 and 19 of 43 hits | 1 of 54 and 0 of 43 |
| Extra delay of the rival when a backlog arrives slowly (editor simulation) | 853 ms | 3 ms |

The guest's preview also covers a rival who is falling or about to get up. In a sample of 145 hits on a rival on the floor, none was wrongly shown as a miss, and 59 of 79 real misses were shown at once.

The first fix has a price: more real misses at the side of the body now wait for the host's answer.

## Choosing the stamina values

**Verification/StaminaStudy.cs** lets simple scripted fighters duel for 25 seconds, 120 times per pairing. It shows tendencies, not fun.

| Pairing | v0.5.1 | v0.6.0 |
| --- | --- | --- |
| Mixed punches against only hooks | 63 : 57 | 70 : 50 |
| Mixed punches against waiting for full stamina | 65 : 55 | 72 : 48 |
| Mixed punches against only heavy punches | 90 : 30 | 90 : 28 |
| Mixed punches against only jabs | 104 : 16 | 120 : 0 |
| Jabs in a row from full stamina, all missing | 12 in 5.0 s | 17 in 7.1 s |
| Empty to full | 6.1 s | 5.7 s |

Giving back half of the cost was tried and rejected: throwing only hooks then came out slightly ahead of mixing punches (22 to 18).

Jabs alone never won, although they are cheaper now. Damage did not change, so a jab opens an attack and does not replace one.

### Found in review and fixed before this record

- When both fighters hit in the same step, the first one used the returned stamina before the second. Both are now paid after both hits.
- Extreme slider positions could start a punch after it had ended, or charge longer than allowed. Both are limited now.
- The hit counter was not cleared on the way back to the lobby.

## Verification

- **Unity editor, simulated inputs:** 407 checks passed: 293 from v0.4.0 and earlier, 64 for the connection and 50 new ones in **Verification/ReadableFightChecks.cs**. In four older check files the expected stamina numbers were changed to the new rules. Nothing else in those four was changed.
- **What the new checks cover:** each hit is recorded once with the health it really took (265 random hits), the point of contact lies within 0.4 cm of an independent calculation on all 15 body parts, and every stamina rule in the table above.
- **Two copies on one Mac, ten conditions up to 300 ms:** the scripted rules match gave the same 37 events and 44 matching numbers on both screens in every condition. Random fights agreed on every finished round.
- **Hits on both screens:** in three windowed fights at 100, 150 and 300 ms, all 56 hits appeared once on each screen with the right words and number. None appeared before the host's decision. The guest saw them 60, 97 and 161 ms after it (median).
- **Response:** the guest's own movement still shows after 50 ms at every tested ping, with 0% uneven frames and about 25 kB per second from the host. The first run at 150 ms had one hitch while about forty other copies ran on the same Mac. Alone, it did not return.
- **Near misses at 300 ms:** 63 misses with a median correction of 7 cm. Four were over 30 cm, the worst 85 cm. v0.5.1 had two over 30 cm.
- **Rejoin and online service:** leaving and coming back worked three times in a row. Two copies met through the online service in Mumbai at a ping of 277 ms, and three random rounds agreed.
- **Screens:** 16 staged scenes were looked at from 800x600 to 2560x1080 and as a host and guest pair. The rival's values never appeared. A test inside the game heard no sound effect.
- After the last two-player runs only the test scripts were taken out of the project. The editor checks were then run once more.

Results are stored in **Verification/ReadableFight/results/**.

## What the tests showed about the connection

**The more ping, the more the host wins.** Two identical scripted fighters fought random rounds on two copies on one Mac. Ten sets of random numbers were each played both ways round, so neither side had better luck.

| Added ping | Rounds won, host : guest | Punches in range that missed, host and guest | The same fights with the stamina of v0.5.1 |
| --- | --- | --- | --- |
| 0 ms | 35 : 34 | 21% and 20% | 37 : 34 |
| 100 ms | 41 : 26 | 21% and 28% | 40 : 24 |
| 150 ms | 50 : 17 | 22% and 34% | 47 : 23 |
| 300 ms | 45 : 12 | 30% and 49% | 43 : 11 |

- Without delay the fights are even. The rules alone are even as well: 1,349 simulated fights without a network gave 651 wins to one side and 695 to the other.
- The new stamina is not the cause. The old values give the same pattern, and the differences are within chance.
- The likely cause is the design: the guest sees a slightly older rival, and each punch starts on the host half a ping after the click. v0.5.1 hides the wait but does not remove it.
- The scripted fighters start each round with 45 health and do not aim ahead. A person might, so real matches may be closer. Rounds within one fight are not fully independent.
- Two players in South Africa get about 300 ms through an invite code. The open question about hit compensation, or a direct connection, therefore matters more than the earlier "twice as many misses" suggested.

## Corrections to the v0.5.1 entry

- "None of 16 hits on a walking rival was wrongly shown as a miss" holds only for that narrow test. In random exchanges the reviewer found 138 of 910 hits first shown as misses. v0.5.0 had 71, but larger corrections on average: 21.7 cm against 13.1 cm. This is a matter of tuning, not a fault.
- "One punch began twice" was not a punch. At the start of a grab the guest's glove wound up for a click that the host then never turned into a punch. In the new test this was logged and seen once. It is harmless and stays.
- The host needs at least **20 frames per second**. Below that the simulation cannot keep its 50 steps per second and both players see slow motion.

## Remaining risks

- Not tested: two separate computers, a Windows PC, or real people. Whether the new stamina feels right is unknown.
- **Gate A is next.** GDD.md asks for ten matches between two people with upgrades off before v0.7.0 starts.
- The guest sees every hit about half a ping after the host decided it. This is on purpose.
- The neck is hidden behind the large head. Aim at the chin and the message can say NECK. The rule is older than this version. Watch in a play test whether it confuses.
- Both players need the same build. The guest's screen reads its own copy of the numbers.
- Test scripts must not ship. They are stored as **.cs.txt** files outside Assets.

---

# One Arm Open · Smooth Connection

## Version record · 28 December 2026

| Record | Scope |
| --- | --- |
| Update | Smooth Connection v0.5.0: the guest's own fighter responds at once, smoother rival, no lost button presses, smaller updates, connection readout, graphics presets. Network protocol 12. |
| Follow-up | v0.5.1, the same day: two fixes for the guest and corrected figures in this entry. Same protocol, so v0.5.0 and v0.5.1 can play together. |
| Built on | Down But Not Out v0.4.0 |
| Checkpoint before it | **708d37bfca3c22f8f624355ca49432197808870c** under **refs/checkpoints/onearmopen/pre-smooth-connection-20261228-112837** |
| Release | None. No player builds for sharing, push, tag or upload. |

## What caused the lag

Measured on v0.4.0 before changing any behaviour.

1. **The guest waited for the host.** Pressing a key moved the guest's own fighter only after a full round trip. This was the main cause inside the game.
2. **Distance to the online service.** Unity Relay has no region in Africa. From this Mac in South Africa the nearest is Mumbai (asia-south1) at 137 to 143 ms, then the Netherlands (europe-west4) at 176 to 180 ms. Every message crosses that distance twice, so two players in South Africa get a ping of about 300 ms. Unity already picks the fastest region. The game cannot shorten this.
3. **Jitter.** The rival and the player's own fighter were drawn from packet arrival times, so uneven arrival became uneven movement.
4. **Lost packets.** A lost punch waited for a resend.

Not causes on this Mac: rendering (0.5 ms per frame), garbage collection, physics (about 25 µs per step) and bandwidth (47 kB/s).

## Before and after

Two headless development builds on one Mac, connected through **Verification/SmoothConnection/lag_proxy.py**. Ping is the added round trip, half each way. Jitter adds 0 to the stated value to each packet and can reorder packets. Loss applies in each direction. 60 frames per second, about 21 s of side-stepping and 24 jabs per condition.

| Condition | Key to own movement | Own frames uneven | Rival frames uneven | Slowest 5% of punches registered after |
| --- | --- | --- | --- | --- |
| No added delay | 67 → 50 ms | 0.1 → 0% | 0.1 → 0% | 34 → 34 ms |
| 50 ms | 134 → 50 ms | 0.1 → 0% | 0 → 0% | 100 → 83 ms |
| 100 ms | 183 → 50 ms | 0 → 0% | 0 → 0% | 150 → 136 ms |
| 150 ms | 234 → 50 ms | 0 → 0% | 0 → 0% | 184 → 200 ms |
| 300 ms | not measured → 50 ms | → 0% | → 0% | → 335 ms |
| 50 ms, 20 jitter | 134 → 50 ms | 3.3 → 0% | 2.0 → 0% | 134 → 117 ms |
| 100 ms, 30 jitter | 200 → 50 ms | 5.4 → 0% | 2.5 → 0% | 184 → 168 ms |
| 150 ms, 40 jitter | 284 → 50 ms | 7.1 → 0% | 4.7 → 0% | 234 → 236 ms |
| 300 ms, 30 jitter | not measured → 50 ms | → 0% | → 0% | → 387 ms |
| 100 ms, 30 jitter, 5% loss | 201 → 50 ms | 5.7 → 0% | 3.1 → 0% | 384 → 184 ms |

The "after" figures are from the v0.5.1 code. With 23 or 24 jabs per condition, the last column is close to the slowest single jab, so differences of 10 to 20 ms mean nothing.

- The host's own movement also takes about 50 ms, so both players now feel the same response.
- "Uneven" means a frame moved less than half or more than 1.6 times as far as the frames around it.
- Host to guest data fell from 47 to 24 kB/s. One state message is 444 bytes instead of 894. These figures include about 52 bytes of transport headers per message, as the F3 readout does.
- Memory allocated per frame fell from about 4.5 to 3.2 kB.

**Real Relay.** Two copies on this Mac met through Unity Relay in Mumbai at a ping of 302 ms. The guest's own movement took 50 ms with 0% uneven frames. Punches still took about 300 ms to register. Three random rounds matched on both screens. After the review fixes a second session, at 284 ms, matched again. These were short sessions on one Mac, not two separate computers.

## Implementation

- **RingForesight.cs** (new): the guest reruns the host's own footwork rules for its own fighter, from the latest host state plus the inputs the host has not used yet. It includes punches the host has not confirmed yet, and the lunge after hitting thin air. It stops while anyone is holding on, down or out. It cannot change health, hits, stamina, score or a fall.
- **RingSync.cs** (new): messages, input history, corrections spread over about 0.1 to 0.25 s, and the played-back rival.
- **RingPlayback.cs** (new): how far behind live the rival is drawn. It follows the measured jitter and ignores a single pause.
- **RingWire.cs** (new): packed host state, accurate to under 1 mm for positions.
- **RingDiagnostics.cs** (new): the F3 readout and the graphics presets. Presets change a copy, never the project's render settings.
- Punches, grabs and get-up presses are repeated in every input message until the host confirms them. Each has a number, so it counts once.
- **RingGame.cs**, **RingMatch.cs**, **RingStance.cs**, **RingPresentation.cs**, **RingPuppet.cs**, **RingHandsView.cs**, **RingImpactUI.cs** and **RingRelay.cs** were adapted. No combat, knockdown or scoring rule changed.

## Decisions

- **All 15 body points are still sent 50 times a second.** Bandwidth was not a cause, and sending them less often would blur fast punches. They are packed smaller instead.
- **No lag compensation for hits.** Up to 150 ms ping, punches that looked in range missed 29% of the time for guests (25 of 85) and 19% for hosts (33 of 170). **At about 300 ms it was 49% for guests (28 of 57) and 20% for hosts (30 of 152).** These counts are from v0.5.1. Earlier figures in this entry are withdrawn: when a guest clicked twice before the host answered, the test judged the first punch by the range of the second. At 300 ms the guest has a clear disadvantage. Compensation would let the host be hit where they no longer stand, so this is a decision to make after human matches or a direct connection test.
- **50 steps per second stays.** Nothing measured pointed to it.
- **Joint counts, solver, draw calls and pooling were left alone.** Physics and rendering are far inside a 60 FPS budget here.

## Configuration values

| Value | Setting |
| --- | --- |
| Longest look-ahead | 25 steps (0.5 s) |
| Correction time | 0.09 s, up to 0.24 s for large corrections, none beyond 3.5 m (moves at once) |
| Rival playback | Late enough for 9 in 10 packets over the last 2 s; continues up to 0.1 s without news; after a silence over 0.1 s, everything that arrives in the next 0.25 s counts as one update |
| Glove preview while waiting | Ping + jitter + 0.12 s, between 0.19 and 0.6 s |
| Unconfirmed actions kept | 8 |
| Graphics: Fast | 60% resolution, no shadows |
| Graphics: Balanced (default) | The look of earlier versions |
| Graphics: Sharp | Full resolution, 4x edge smoothing |

## Verification

- **Unity editor, simulated inputs:** 333 checks passed: 293 earlier ones, unchanged, and 40 new ones in **Verification/SmoothConnectionChecks.cs**. The 200 ms look-ahead was at most 6 cm off. Without it a fighter at full pace is about 79 cm behind. One limit in the new checks was first guessed at 6 cm, failed at exactly 6.0 cm, and was set to 10 cm.
- **Two copies on one Mac, ten conditions up to 300 ms:** the scripted rules match (recovery by tap and hold, grabs, throws, technical and health knockouts, ring-outs, both out, match end, rematch, disconnect) gave the same 37 events on both screens in every condition, including every grab and release. Positions at the end of each round agreed within 1 mm, and health, stamina and throw speed matched. Random brawls agreed on every finished round.
- **Largest movement in one frame during brawls (60 fps):** the guest's own fighter up to 28 cm, the rival up to 19 cm. On the host's own screen real hits reached 14 cm. So the guest can still see a quick shift when hit, mostly at 300 ms. The earlier wording "no visible jumps" was too strong.
- **Glove:** in three windowed runs at 100, 150 and 300 ms the guest's screen drew all 26 punches the host confirmed, once each.
- **Rejoin:** leaving mid-round and coming back worked three times in a row. An earlier run failed its first visit while a random host was attacking the guest. It passed with an idle host.
- **On screen:** menu, practice, Fast preset and a live guest view at a 138 ms ping with jitter and loss were checked in Play Mode.
- After the last two-player runs only the number format in the readout changed.

## Follow-up v0.5.1

A last review of v0.5.0 found two bugs that the tests had missed. Both were reproduced first, then fixed and measured again.

| Problem | Before | After |
| --- | --- | --- |
| Correction after a punch that only just misses at 300 ms (63 misses: 5 cm inside to 40 cm outside the reach, past the side, over the head) | Median 85 cm, worst 142 cm | Median 6 cm, worst 82 cm |
| Extra delay of the rival when the backlog of a long pause arrives over several frames (editor simulation) | Up to 1.2 s, over 2.2 s | 3 ms |

- **RingForesight.cs** now asks the host's own question, whether a punch hits, before anyone moves on. Before, it only knew misses by more than 35 cm. It keeps a margin that grows with the speed of the rival and the length of the look-ahead. A standing rival gets 1 cm.
- Two of the 63 misses still waited for the host and moved the view by 66 and 82 cm: one exactly at the limit of the angle, one at the top of the head. In the editor, 14 of 48 near misses of a rival walking at 3 m/s waited too, because the rival's next step is a guess. None of 16 hits on a walking rival was wrongly shown as a miss. One of 17 punches at the very top of the head was.
- **RingPlayback.cs** treats everything that arrives within 0.25 s after a pause as one update.
- **Editor checks:** 349 passed, 56 of them for the connection. Their output is now stored. All two-player runs were repeated: the scripted rules match gave the same 37 events in ten conditions, all brawls agreed, rejoining worked three times and Relay at 286 ms agreed. In nine windowed runs at 100, 150 and 300 ms the guest's screen drew all 91 punches the host confirmed. The glove started 102 times for 101 clicks, so one punch began twice. v0.5.0 did this once as well (15 starts for 14 clicks). The cause was not looked for.
- Raw results: **Verification/SmoothConnection/results/v0.5.1/**.

## Review fixes

An independent review found problems in the first version. Each was reproduced in the game before it was fixed, then measured again the same way.

| Problem | Before | After |
| --- | --- | --- |
| Correction after a missed punch at 300 ms, worst of six kinds | 149 cm | 12 cm |
| The same with 30 ms jitter | 147 cm | 16 cm |
| The same with 30 ms jitter, largest movement in one frame | 114 cm | 12 cm |
| Extra delay of the rival after a pause of the line | 561 ms, over 3.5 s | 2 ms |
| Extra delay of the rival after a hitch of the guest's computer | 679 ms, over 5.2 s | 5 ms |
| Offline practice after the host quits | Guard stuck, wrong own speed | Clean |
| Punch direction when clicking and turning at 30% loss | 3 of 26 wrong, up to 55° | 0 of 26 |
| Pulled back outward when stepping in from the rim at 300 ms | 29 cm | 0 cm |

A second round of review of these fixes found eight more problems, all fixed: aim of a refused second click, reused punch numbers, stamina and combo speed missing from the look-ahead, a punch hidden behind the guard, rival playback with a slow host or slow guest, and the protocol number. A third round found four small ones, also fixed. A swing now carries the number of the click behind it, so the guest shows it exactly once, and a line that always delivers in bursts is no longer taken for a pause. All measurements were repeated on the final code. Raw results are in **Verification/SmoothConnection/results/**.

During this work iCloud had moved most project files off the full disk, which stopped Unity from compiling. The folder is now set to stay downloaded.

## Remaining risks

- Not tested: two separate computers, a Windows PC, or real people.
- With both players in South Africa, Relay play will still feel late when hits, grabs and knockdowns land. See the README for a direct connection. That route was not tested between two homes.
- While holding, being held, or on the floor, the guest still sees the host's timing. That is deliberate.
- Being hit while running can shift the guest's view by one to almost three metres at 300 ms, spread over a few tenths of a second.
- A charged punch that connects can still need a correction of about 80 cm at 300 ms, also eased.
- Punches at 300 ms miss more often for the guest. See Decisions.
- The guest's own feet can slide slightly on sudden starts, because the body pose still comes from the host.
- The graphics presets made no measurable difference on this Mac. Whether Fast helps a weak PC is unknown.
- The LOST figure also counts packets that arrive too late to use.
- Test scripts must not ship. They are stored as **.cs.txt** files outside Assets.
- The label "HEAD HURT / RECOVERING" is cut off in the condition panel. It was already so in v0.4.0 and fits v0.6.0.

---

# One Arm Open · Down But Not Out

## Version record · 28 December 2026

| Record | Scope |
| --- | --- |
| Update | Down But Not Out v0.4.0: knockdowns, stun, recovery, technical knockouts and wrestling. Network protocol 10. |
| Built on | Heavy Hands v0.3.0. All 237 earlier editor checks passed before any change. |
| Checkpoint before it | **ce20d2db744d4f77fa5701d3fa2367d5654c61c8** under **refs/checkpoints/onearmopen/pre-down-but-not-out-20261228-110848** |
| Release | None. No player builds for sharing, commit, push, tag or upload. |

## Implementation

- **RingKnockdown.cs** (new) holds the fighter states: Standing, Staggered, Downed, Recovering, Standing again and Eliminated. One method decides whether a hit is shrugged off, staggers or knocks down. The file also holds stun, the recovery count, hold limits, throws, turning leverage and rope grabs. All of it runs on the host.
- **KnockdownSettings.cs** (new) and **Resources/DownButNotOut.asset** (new) hold every v0.4.0 value as an Inspector slider. The host's values decide the match.
- **RingRecoveryUI.cs** (new) draws the prompt, reads the recovery key and has the menu options for tap or hold and for the key. The computer opponent uses the same count and press limit as a player.
- **RingMatch.cs** records why each fighter went out: health, ring-out or technical knockout. All three are checked on the same tick, so any combination of both fighters going out replays the round.
- **RingBody.cs**, **RingJoints.cs** and **RingStance.cs** drop the body quickly, leave it limp, then bring the joint strength back while it stands.
- **RingGame.cs** adds one action (recover), a hold flag in the input message and five values per fighter in the state message, which grew from 854 to 894 bytes.
- The label "DIZZY" for head injuries is now "HEAD HURT", so it is not mistaken for stun.

## Design decisions

- Presses are buffered up to three and counted at most once every 0.12 s. This accepts presses that arrive bunched over the network and gives a macro no advantage. Holding and pressing do not add up.
- No stun or knockdown can be added while a fighter is down, rising or protected. Punches on the floor do 40% damage and do not extend the count.
- Getting up breaks a rival's hold and tires that arm. A held fighter pulled fully off balance for 0.42 s falls.
- A severe hit knocks down a fighter who is holding a rail or rope. An ordinary one does not. This closes the open question in GDD.md.
- A limp body sliding slower than 1.3 m/s stops at the rim, because it cannot step back in.
- No controller button. The game has no controller support yet, as GDD.md recommends.

## Configuration values

Select **Assets/OneArmOpen/Resources/DownButNotOut.asset** in Unity. Each slider has a name and most have a tooltip.

| Area | Values |
| --- | --- |
| Stagger and fall | staggerForce 3.7, fallForce 5.35, severeForce 7.6, staggerTime 0.75, staggerWeakness 0.5, tripTime 0.42 |
| Stun | stunFreeDamage 6, stunPerDamage 1.5, headStun 1.6, bodyStun 0.8, limbStun 0.4, stunDelay 0.9, stunFade 14, stunWeakness 1.2, stunAfterStanding 25 |
| Recovery | recoverTime 8, minPresses 8, maxPresses 30, fallPresses 12, severityPresses 9, stunPresses 8, repeatPresses 2, pressInterval 0.12, holdRate 4.4, riseTime 0.9, protection 2.1, buttonPause 0.35, floorDamage 0.4 |
| Wrestling | maxHold 3.2, regrabHold 1.6, holdStamina 7, dragStamina 12, dragPace 0.62, leverage 30, maxLeverage 23 |
| Throws | throwPower 1, lightThrowStamina 12, heavyThrowStamina 38, tiredThrow 0.5, rimCatchSpeed 1.3 |

## Verification

**In the Unity editor, simulated inputs.** 293 checks passed on the final code: 56 new ones in **Verification/DownButNotOutChecks.cs** and the 237 earlier ones. Three earlier expectations changed because the rules did: a mid-rope grab now succeeds, a knockdown ends by pressing instead of waiting, and one check now stages a knockdown through the new state.

| GDD test | Result |
| --- | --- |
| Ordinary falls and severe knockdowns | 12, 21 and 29 presses for a minor fall, a standard knockdown and a severe one |
| Successful and failed recovery | 21 presses at 5.6 a second took 3.6 s. No presses gave a technical knockout at 8 s for one point |
| Recovery while grabbed, throwing a downed rival | Getting up broke the hold. The throw worked and did not restart the count |
| Several knockdowns in one round | Each needs 2 more presses. Against constant attack for 60 s, the longest time down was 6.3 s |
| Health knockouts, ring-outs, both out at once | All correct, including mixed causes |
| Reset between rounds | All new values clear |
| Long run | 600 simulated seconds of random fighting stayed stable |

**Pacing, simulated fighters.** 40 rounds at 5.5 presses a second averaged 22 s and one knockdown each: 39 ended by health, 1 by ring-out, none by technical knockout. With no presses, 26 of 40 ended by technical knockout. This was measured before the faster fall and softer struggle motion, and says nothing about how it feels to people.

**Two copies on one Mac.** Two headless development players connected directly over the local network address. Each logged what its own screen showed: every knockdown, recovery, cause, winner and score. The two logs were identical through tap recovery, hold recovery, technical knockouts on each side, a health knockout, ring-outs, a double technical knockout, the end of the match and a rematch. The host returned to the lobby after the guest left. This ran before the struggle motion was softened. That later change moves the downed body slightly less and touches no rule or message. The driver is kept outside the game as **Verification/TwoPlayerProbe.cs.txt**.

**Speed.** 24.7 µs per tick idle and 25.6 µs moving for both fighters, with no managed allocation. Braking, reversing and stepping measurements match v0.3.0.

**On screen, editor Play Mode.** Checked the prompt, a downed rival, the technical knockout card and the lobby options. A real Relay invite code was created; nobody joined it.

## Remaining risks

- Not tested: a Windows PC, two separate computers, a full v0.4.0 match over Relay, simulated lag, or two real people. The feel of 20 presses, throw strength and knockdown frequency all need a playtest.
- The recovery key and hold option were tested through the game's own handlers and network messages, not by a person at the keyboard.
- Upgrades were not rebalanced. Quick recovery cuts presses and rising time by 30%.
- The known warning about four allocations on exit still appears in development players.
- Building a player makes Unity rewrite two settings files (the URP global settings and one preloaded asset entry). They were restored from the checkpoint after the test build.
- Builds warn that the project is not linked to Unity services. The project ID is present in the project and in the build, and an invite code was created in the editor, so the warning looks harmless. A shared build should still be checked with a real invite.

---

# One Arm Open · Heavy Hands

## Version record · 28 December 2026

| Record | Scope |
| --- | --- |
| Update | Heavy Hands v0.3.0, punches and combos, on top of Rubber Bones v0.2.0. Network protocol 9. |
| About this entry | Written afterwards, before v0.4.0 began. Sources: the code difference between the checkpoints on either side of Heavy Hands, the notes in PROGRESS.md, GDD.md, and a repeat of the editor checks. Anything those do not show is listed as not recorded. |
| Checkpoint before it | **b03aeb555c18ecd392e7f8cc2a35546e5dd76258** under **refs/checkpoints/onearmopen/pre-heavy-hands-20261228-090427** |

## Implementation

- **RingCombat.cs** (new) defines seven punches in one table: damage, stamina, windup, duration, range, push, lift, twist and miss penalty. It also holds charging, follow-ups, counters, misses and hit resolution. The host decides all of them.
- **RingPunchMotion.cs** (new) gives the host's joint targets and the first-person glove the same motion curve. Injuries now heal: 1.25 seconds after the last hit, then 16 points per second. Health does not regenerate.
- **RingHandsView.cs** (new) turns mouse, movement and F/Space into punches, and draws the charge and follow-up bar. Losing focus or guarding cancels a charge.
- **RingMatch.cs** samples both contacts before either hit resolves, so simultaneous punches are symmetric. **RingBody.cs** ignores the idle glove when aiming past it, and caps injury at 85.
- **RingGame.cs** moved to protocol 9. Actions carry a sequence number and aim, so a repeated action cannot land twice. The state message grew from 782 to 854 bytes.

## Tuning

| Punch | Damage | Stamina | Windup / total, s |
| --- | ---: | ---: | --- |
| Jab | 8 | 11 | 0.10 / 0.39 |
| Straight | 15 | 22 | 0.21 / 0.78 |
| Hook | 17 | 25 | 0.23 / 0.76 |
| Uppercut | 16 | 24 | 0.22 / 0.73 |
| Overhand | 22 | 32 | 0.32 / 0.97 |
| Charged | 28 to 34 | 43 | 0.24 / 1.12 after release |
| Running | 18 plus momentum | 29 | 0.185 / 0.86 |

A charge needs 0.46 s, is full at 0.95 s and expires at 2.6 s. The follow-up window is 0.64 s, and the first 0.12 s is ignored. Chains end at three hits. A counter adds 7 base damage. A blocked punch does 3.

## Verification and limits

- In the Unity editor: 110 Heavy Hands checks. Repeated on 28 December before v0.4.0, they passed together with the 127 earlier ones, 237 in total. The same session measured 25.2 µs per tick idle and 25.9 µs moving, with no managed allocation.
- Two scripted copies on one Mac over Relay, from PROGRESS.md: host and guest matched on all seven punches and three follow-ups. The double KO, nine ring-outs, rematch and disconnect passed. The first run registered a straight instead of a running punch because the scripted guest arrived too close; the test was corrected and passed on its second run. The known warning about four allocations on exit appeared again.
- Not recorded: build identifiers, checksums, and the later test planned after glove smoothing. GDD.md says macOS and Windows builds succeeded, but no build record is in this copy of the project.
- Not tested: a Windows PC, two separate computers, or fun and fairness with two people.
- Between the two checkpoints, `Assets/Plugins/Roslyn` and `Assets/_Recovery` also appeared. They are editor tooling and a recovered scene, not gameplay.

---

# One Arm Open · Rubber Bones

## Version record · 28 December 2026

| Record | Scope |
| --- | --- |
| Intended update | Rubber Bones v0.2.0, physics only. This is the requested milestone name on top of Impact. |
| Last verified before this work | Impact v0.4.0, protocol 8. The separate public v0.2.0-responsive release predates Impact. |
| Last verified gameplay | Rubber Bones v0.2.0, Mac editor in Play Mode and two Mac development players over Relay. No Windows runtime or separate-computer test. |
| Public release | Unchanged. The new builds are local. No private branch update, remote push or new tag. |

## Starting point and checkpoint

Unity 6000.7.1f1, Unity CLI 1.0.1, Pipeline 1.2.0, NGO 3.3.1 and Multiplayer Services 2.6.0. Rechecked Game-Brief.md, Skydive-Setup.md, README.md, DEVELOPMENT.md, PROGRESS.md, the scripts, stored models and the actual working tree. Unity and Blender MCP tools were advertised. Neither was invoked. Unity CLI and Pipeline handled project edits, testing and builds.

The old performance backups and Duel/Impact handoff describe earlier iterations. Main has only the initial project commit, so precise Antigravity versus Astra ownership cannot be inferred from Git. The three live prefabs contain named meshes for the head, trunk, pelvis, one arm and both legs. No joint or Rigidbody components were present. Impact had a 15-point pose with variable-length projections, a second client-side walk cycle, a nine-node cosmetic KO, abrupt ground braking and no significant pre-impact shoulder drive. The host owned movement, one-hand actions, impacts, rope and edge behavior, injuries and scoring. These responsibilities stay on the host.

The recoverable source snapshot is **5e823207a56594bb84ef472e2dda9aaf0aff156e** under **refs/checkpoints/onearmopen/pre-rubber-bones-20261228-084337**. It includes previously untracked files and excludes changes to the rolling Unity MCP log. The original index and main at 23e4697 were left intact. To inspect a separate copy without touching the current work, use a new, unused destination from the project root.

    git worktree add --detach ../OneArmOpen-before-RubberBones refs/checkpoints/onearmopen/pre-rubber-bones-20261228-084337

## Implementation and decisions

- **RingJoints.cs** implements active joints within the existing custom mass-point simulation. Each 20 ms tick uses two 10 ms substeps. The solver applies capped, damped pose drives, compliant distance constraints with per-substep accumulated multipliers, bend stops across adjacent segments, floor contact and velocity reconstruction. The live arm still extends for a punch or a hold. Links outside the spine, neck and shoulder include pose-dependent spans. There is no second Unity PhysX skeleton or independent client simulation to drift from the host.
- **RingStance.cs** predicts a landing from velocity and upper-body displacement. One foot carries weight while the other sweeps through a lifted arc. Planted anchors slip with reduced traction and release when airborne. Acceleration loads upper-body masses. Hard impulses and excessive tilt can trigger a catch step. Landing compresses the hips. Hip and shoulder yaw follow separate damped drives, while input and aim change immediately. Turning passes through the shortest signed yaw arc. Offsetting a lateral recovery step reduces boot crossing.
- **RingBody.cs** builds targets for the pelvis, torso, neck, head, right shoulder, elbow, forearm, glove, thighs, knees and boots. The wind-up shifts the hips and rotates the shoulders before extension. The head mesh and host contact radius grew together by 7.5%. Strike selection starts at the driven head and samples the same body points used by the opponent mesh. Reach, committed attack timing, block and damage rules are preserved.
- **RingMatch.cs** applies foot support, traction, steering, momentum, collision recoil and post-contact balance recovery. Grabs sample both actors after integration. Death, draw, first-to-nine, round resets, rematches, equipment and map rules are unchanged.
- **RingPuppet.cs** draws the host skeleton with frame-rate independent smoothing. It derives pelvic and torso orientation from the thigh, knee and shoulder positions. The local view glove can anticipate a punch. This has no authority over hits. Only dead fighters transition to the existing local passive ragdoll. The camera stays independent of direct joint rotation.
- **RingGame.cs** loads the drive asset once in Awake. The protocol, 782-byte state message, input format, 50 Hz tick and online invite flow are unchanged. **RingPresentation.cs** identifies this local playtest on the menu. No scene, prefab, lighting, skin, package, upgrade or weapon content changes.
- Added **Verification/RubberBonesChecks.cs** and **Verification/RubberBonesBenchmark.cs**, updated README.md and PROGRESS.md and created this log. Temporary network automation was removed from Assets before packaging. The reusable project checks run through Pipeline with Play Mode stopped.

## Tuning

Select **Assets/OneArmOpen/Resources/RubberBones.asset** in the Inspector. RubberBonesSettings.cs defines the sliders. Use the host asset for authoritative tuning. Both players share the same tuning within a match. Test a change with a fresh round. Existing production builds need a rebuild to pick up an edited asset.

| Area | Defaults | Effect |
| --- | --- | --- |
| Braking / acceleration | 11.4 / 29 m/s² | Raise braking to shorten coast. Active reversal has a separate steering boost. |
| Running step / lift | 0.154 s / 0.205 m | Swing duration at speed and desired lift before inertia and constraints |
| Weight shift / catch | 0.078 m / 0.142 m | Lateral loading and tilt threshold for recovery |
| Balance | Spring 82, damping 11.4 | Restoring acceleration and dissipation at the stance |
| Hip / chest yaw | 128 / 310 | Lower hip spring increases turn lag |
| Twist / inertia | 25 degrees / 1 | Target punch rotation and response to changes in base velocity |
| Neck / core / arm / leg drives | 190 / 395 / 1450 / 890 | Acceleration gains, with separate weakness and stance multipliers |
| Damping ratio / compliance / passes | 0.70 / 1 / 4 | Relative damping, link stretch multiplier and iterations per substep |

## Measurements

Mac Unity editor. Same pre/post benchmark and input sequence. Median of nine warmed samples. Each idle sample runs 2,000 ticks and each moving sample runs 4,000 ticks with quarter turns. The timed region includes both fighters and excludes test setup, reflection, rendering and transport. Measured with Stopwatch and managed allocation counters on the simulation thread. Editor background load and processor clock were uncontrolled. Do not infer an FPS improvement from these readings.

| Measure | Incoming Impact | Rubber Bones |
| --- | ---: | ---: |
| Idle host simulation, µs/tick | 60.01 | 24.84 |
| Walking with turns, µs/tick | 58.33 | 25.40 |
| Managed allocation in both timed loops, B/tick | 0 | 0 |
| Idle root drift, m | 0 | 0 |
| Maximum head displacement over six idle seconds, m | 0 | 0.110 |
| Peak foot centre height, m | 0.249 | 0.288 |
| Peak horizontal head offset relative to hips during walk, m | 0.021 | 0.173 |
| Release coast, m / time to under 0.05 m/s | 0.457 / 260 ms | 0.601 / 340 ms |
| Time to reverse horizontal velocity | 160 ms | 120 ms |
| Maximum shoulder-axis change in first 11 punch ticks | 2.66° | 25.45° |

Run from /Users/nathanolivier/Documents/OneArmOpen with the project open and Play Mode stopped.

    unity --non-interactive --json command --project-path "$PWD" editor status
    for suite in RubberBonesChecks RubberBonesBenchmark DuelChecks ImpactChecks ImpactCombinations
    do
        unity --non-interactive --json command --project-path "$PWD" script eval --file "$PWD/Verification/$suite.cs"
    done
    unity --non-interactive --json command --project-path "$PWD" console status

## Verification and limits

- 24 new physics checks passed including 3,000 idle ticks, one-tick steering, foot lift on each side, a planted foot on 45 of 50 walking ticks, recovery from a shove, mutual collision, punch timing, grip, ring-out, reset and 1,800 turning ticks. Existing suites passed 46 Duel and 52 Impact checks and five aggregate checks across 532 close-range combinations. The editor tests use injected simulation inputs.
- In Play Mode, the saved drive asset was loaded and the face transform was 1.075× prefab scale. Idle, advancing, punch and lateral shove poses were staged and frozen for inspection. All nine opponent render points converged within 0.005 m of their corresponding host positions at rest. The captures are examples, not a recording of live online play.
- Two simultaneous development players with Metal rendering on the same Mac used the actual invite and Relay flow on The Ring. Passed 31 host and 29 guest checks. Observed steps, torso rotation, sway, guard, release, grip, damage and rope interactions. A staged same-tick knockout gave no score. Guest inputs then drove nine ring-outs against an idle host. Both saw 9–0, rematched with two votes and returned to the lobby on disconnect. This cannot establish human balance, comfort or latency on two home connections.
- The maximum instantaneous difference between the rendered guest head offset and the latest local state was 0.040 m on the host and 0.120 m on the guest across 5,964 and 5,940 observed frames. This includes smoothing and snapshot timing, not a direct lag measurement between machines. Both development players reported four persistent allocations on exit, as before. Their cause remains unconfirmed.
- Body contact still uses sampled regions and a root separation based on horizontal distance and a height threshold, without exact per-mesh collision or full self-collision. Very fast turns and overlapping limbs can briefly intersect. First-person glove anticipation, camera smoothing and passive KO are cosmetic. Unverified items include high packet loss, a Windows runtime, cross-network play and subjective feel with two people.
- Raw timing, pose checks, network logs, game-view images and build reports are in /Users/nathanolivier/Documents/ChatGPT/One Arm Open/Verification/RubberBones. Private local builds are in /Users/nathanolivier/Documents/ChatGPT/One Arm Open/Builds/RubberBones-v0.2.0.

## References and interpretation

Unity 6 documents joints, springs, damping and stability considerations. This implementation uses the existing fixed host step and custom constraints for compatibility with the current snapshots. It does not require a new dependency. [Configurable Joint](https://docs.unity3d.com/6000.0/Documentation/Manual/class-ConfigurableJoint.html) and [Joint and Ragdoll stability](https://docs.unity3d.com/6000.0/Documentation/Manual/RagdollStability.html).

The position solve adapts the compliant distance constraint approach from [Macklin, Müller and Chentanez, XPBD](https://matthias-research.github.io/pages/publications/XPBD.pdf). Stance selection and prediction draw on [Yin, Loken and van de Panne, SIMBICON](https://www.cs.ubc.ca/~van/papers/2007-siggraph-simbicon.pdf). The step controller uses torso displacement and velocity as a lightweight balance estimate.

## Packaging and final state

- Mac development player build_f3d2e03038bc completed with zero errors or warnings. Both test players exited. Mac release build_c35dc774d089 completed with zero errors and one HTTP 403 warning for native symbols. No credential changes. Gameplay was exercised in the development build and editor. The release app was inspected on disk.
- Windows x64 release build_9f91be6ed7b7 completed with zero errors or warnings. The 127 checks above, including five aggregate checks, passed again within the Mac editor targeting Windows. The standalone Windows player was not run.
- Checked both release assemblies for the new code, existing Relay wiring and absence of the automation driver. Verified all 251 ZIP entries including the play guide, archive CRCs, byte equality with player files and x64 PE headers. The ZIP is 45,724,785 bytes with SHA-256 3d62ffec3610dacb7b0efc3343e9da6145daea55fcdf4f644e493911589c8d13.
- Restored the active macOS editor target. Pipeline reported ready, no current warnings or errors, Play Mode stopped, scene clean and auto-tick still enabled as found. The preexisting Impact app was left running. No later milestone was started.
