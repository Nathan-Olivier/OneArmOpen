# One Arm Open: Game Design Document

| | |
| --- | --- |
| Current version | Friends Alpha v0.12.0, release candidate (network protocol 20) |
| Next step | A match between two people on two computers. Then the first public build. The user skipped v0.9.0. **Gate A** was postponed and **Gate B** was skipped by the user. Neither was passed. |
| Target | v0.12.0, Friends Alpha |
| Last updated | 28 December 2026 |

**How to use this document.** It says what the game should be and in what order to build it. [DEVELOPMENT_LOG.md](DEVELOPMENT_LOG.md) records what was built, measured and tested. [README.md](README.md) explains how to play. [DEVELOPMENT.md](DEVELOPMENT.md) and [PROGRESS.md](PROGRESS.md) hold technical notes and history.

**Labels**

- **Now**: in the game today, checked against the v0.12.0 code.
- **Planned**: agreed for a named version, not built yet.
- **Experimental**: to be tried, and kept only if it improves the game.
- **Recommendation**: a suggestion added while writing this document, not part of the original roadmap.

All planned numbers are starting values for testing, not final balance.

## Contents

1. [The game in brief](#1-the-game-in-brief)
2. [What exists today](#2-what-exists-today)
3. [Match rules](#3-match-rules)
4. [Gameplay systems](#4-gameplay-systems)
5. [Presentation](#5-presentation)
6. [Networking and performance](#6-networking-and-performance)
7. [Controls](#7-controls)
8. [Roadmap](#8-roadmap)
9. [Rules for every version](#9-rules-for-every-version)
10. [Alpha, beta and release](#10-alpha-beta-and-release)
11. [Open questions](#11-open-questions)
12. [Tuning values](#12-tuning-values)
13. [Glossary](#13-glossary)

## 1. The game in brief

One Arm Open is a goofy 1v1 boxing game in first person. Each fighter has one usable arm. That single hand has to punch, block, grab, hang on to the ropes and hold weapons, so every action means giving up another.

| | |
| --- | --- |
| Players | 2 online or on a local network, or 1 against the computer |
| Platforms | macOS (Apple silicon) and Windows x64 |
| Engine | Unity 6000.7.1f1 |
| Main arena | The Ring |
| Match | First to nine round wins |

**The full loop, by v0.12.0**

1. Host or join a friend.
2. Select a character.
3. Enter The Ring without a jarring loading screen.
4. Fight, punch, grab and throw.
5. Recover from knockdowns.
6. Win the round by health knockout, ring-out or technical knockout.
7. Choose an upgrade between rounds.
8. Continue until someone has nine round wins.
9. Rematch.

**Design pillars**

1. **Fun over realism.** Goofy, physical and expressive comes before accurate.
2. **Physics with a purpose.** Falling over, losing balance and being stunned should decide fights, not just look funny.
3. **Simple on purpose.** The game should look intentionally simple, never unfinished.
4. **Fair.** The host's copy of the game decides every result. No permanent stuns, endless grabs or unbeatable leads.
5. **Original.** Gang Beasts, Party Animals, Human: Fall Flat, Muck and Crab Game are inspiration. Their systems, characters and assets are not to be copied.

**The fun test.** Movement and punching must be genuinely fun before significant time goes into weapons, mana, skins or cinematic transitions. The test: can two friends enjoy ten matches using nothing but fists and the physics? To run it today, choose **The Ring** and set **Cards** to **Off** in the lobby. Use the connection with the lowest ping you can get, take turns hosting, and write down the host, the ping (F3) and the score of every match.

## 2. What exists today

v0.12.0 is a complete, playable duel:

- First-person movement with a sprint, a quick step and a shoulder ram, seven punch types, short combos, counters and guarding.
- A physics-driven body with 15 regions that can each be injured.
- Grabbing, dragging, swinging and throwing, with springy ropes and handles to hold.
- Stun, staggers and knockdowns, with a recovery challenge to get back up.
- Online play by invite code, local network play, and practice against a basic computer opponent.
- Cards between rounds: 20 upgrades for hand, feet, guard and heart, each with a price.
- Four arenas: The Ring, Ice Rink, Trap Gym and Rooftop. The Ring is the default; the others are prototypes.
- Four skins: Blue, Red, Rapper and Alien.
- A match screen that shows only your own condition, with hit markers, damage numbers and a clear prompt to get up.
- A flight from the lobby into the fighter's eyes, with a countdown that ends on both screens together.
- One-button combos, keys that can be changed, and an options menu with field of view and mouse speed.
- A connection readout (F3) and three graphics presets.

**What has been tested**

- The scripted checks for combat, physics, rules and the match screen passed in the Unity editor.
- Two scripted v0.8.3 copies on one Mac agreed on every way of losing, a rematch and a disconnect, under ten simulated connections up to 300 ms with jitter and packet loss.
- Two v0.8.3 copies on one Mac started within 28 ms of each other. v0.8.0 copies also played three short rounds through the online service.
- In v0.3.0, two scripted copies on one Mac also played a full match through the online service, and macOS and Windows builds were produced. Neither has been repeated since.

**What has not been tested**

- The Windows build running on a real Windows PC.
- Two separate computers over the internet.
- Whether the game is fun and fair for two people. Automated checks cannot answer that. One warning: the host has an advantage that grows with ping. Scripted v0.8.3 hosts won 20 of 27 rounds at 150 ms and 25 of 29 at 300 ms (v0.8.0: 50 of 70 and 56 of 63).

**Where v0.2.0 and v0.3.0 come from.** The roadmap behind this document starts at v0.4.0. Rubber Bones v0.2.0 (movement and body physics) and Heavy Hands v0.3.0 (punches and combos) are described here from the project itself. The fun test still applies before v0.7.0.

## 3. Match rules

### Rounds and scoring

- **Now:** a round win is worth one point. First to nine wins the match. An online host can also choose three or five. Local network games always run to nine, and practice runs to three.
- **Now:** both players must accept a rematch. It resets the score and all upgrades.
- First to nine stays the standard for every version in this roadmap.

### Ways to lose a round

| Condition | Status |
| --- | --- |
| Health reaches zero | Now |
| Falling below the arena | Now |
| Failing to recover before the knockdown timer ends (technical knockout) | Now |

Each gives the opponent **one round point**, never an immediate match win.

### Both fighters out at once

If both are eliminated on the same step of the host's simulation, the round is replayed and nobody scores. This covers health, falls and technical knockouts, in any combination.

### Reset between rounds

- **Now:** position, velocity, health, stamina, stun, injuries, grabs, recovery progress and knockdown timers all reset. Cards stay for the match, and a dropped hand item comes back.

## 4. Gameplay systems

### 4.1 Movement and balance

**Now.** Players walk, sidestep and turn while the body leans, steps and catches itself. Hits, pulls and sudden stops push the upper body off balance, and poor balance reduces grip on the floor. Walking pace is 5.3 metres per second since v0.8.2, 4.7 in v0.8.0 and 3.95 before. A fighter reaches it in a tenth of a second and stops within half a metre. Near an open edge, a fighter teeters for up to 0.88 seconds and can step back or grab a handle. Body movement is tuned in `Assets/OneArmOpen/Resources/RubberBones.asset`.

**Sprint, quick step and ram, now.**

- **Sprint:** 7.4 metres per second. It costs 18 stamina a second, needs 12 to start and steers less to the side. A punch from a sprint is the running punch.
- **Quick step:** a short dash in the walking direction, for 18 stamina, about twice a second at most.
- **Ram:** sprinting into a rival knocks them back and off balance. It does 5 damage and costs 15 stamina. A raised guard facing it throws the sprinter back instead. A slower run, a walk or a quick step stops at the rival. Nobody can push a fallen rival out of the ring with their feet. Somebody who was rammed cannot be rammed again for 1.2 seconds, and somebody who just got up not for 2.1 seconds.

**Being hit, now.** The body reacts to where the punch lands. A hit to the head snaps the head back, a hit to the belly folds the body and a hit to the legs takes them away. A staggered fighter sways and flails the arm. A fighter on the floor goes limp and stands up legs first. All of this happens in the host's body simulation, so it also moves what can be hit.

**Planned.** Keep this foundation. Later versions build on it and must not make the controls feel slower.

### 4.2 Punches and combos

**Now.** There are two punch styles. Both throw the same punches, at the same price, with the same damage.

- **Easy**, the default: one button for every light punch. The first click is a jab, or a running punch from a sprint or quick step. After a hit, the next click becomes the right combo punch: hook, then uppercut, or a straight when pressing forward. A second button throws the overhand, held for a charged punch. The host chooses the punch at the moment the arm is free, so ping does not spoil a combo.
- **Classic**: movement direction chooses the punch, as before v0.8.0.

| Punch | Damage | Stamina | Notes |
| --- | ---: | ---: | --- |
| Jab | 8 | 9 | Fastest |
| Straight | 15 | 20 | Step forward |
| Hook | 17 | 28 | Step sideways, pushes sideways |
| Uppercut | 16 | 26 | Step back, lifts |
| Overhand | 22 | 36 | Slow and heavy |
| Charged | 28 to 34 | 50 | Hold, then release |
| Running | 17, plus momentum | 34 | From a sprint or quick step |

- Aim, speed, injuries, upgrades and items change the final damage.
- A blocked punch does 3 damage. A counter adds 7 base damage.
- Combos are jab into straight or hook, and hook into uppercut, up to three hits.
- A missed heavy punch leaves the attacker off balance.
- A clean hit gives back 40% of the punch's stamina, unless the rival is on the floor.
- A click during a punch is remembered for 0.45 seconds, so fast clicking never loses a punch.

**Planned.** No new punch types are on the roadmap. v0.11.0 reviewed the balance.

### 4.3 Health, stamina and stun

| Resource | Purpose | Status |
| --- | --- | --- |
| Health (150) | Reaching zero loses the round. Does not recover during a round. | Now |
| Stamina (160) | Spent on punches, sprinting, quick steps, guarding, holding and throws. Recovers at 52 per second when not attacking, guarding or grabbing. | Now |
| Body injuries | Weaken the injured part, then heal. Head and neck injuries affect balance. | Now |
| Stun (0 to 100) | Measures how dazed a fighter is. Separate from health and stamina. | Now |
| Mana | Powers special abilities. | Left out of v0.10.0 |

**Stun, now**

- Hits above 6 damage add stun. Head hits add twice as much as body hits and four times as much as limb hits.
- It waits 0.9 seconds after a hit, then fades by 14 per second.
- Stun weakens balance and makes a fall more likely. At 100 the fighter is knocked down.
- More stun means more presses to get up.
- No stun can be added while a fighter is down, getting up or protected, and at most 25 remains after standing. This prevents stun-locking.
- Only your own stun is shown.

**Stamina, now**

- Light punches are affordable: 17 jabs in a row from full, even if all miss. Heavy punches, holding and throws need planning: 4 overhands or 3 charged punches.
- Landing punches pays a little back. Blocked punches, misses and hits on the floor do not. This rewards taking part over waiting.
- From empty to full takes 3.1 seconds without punching, guarding or holding.

These values come from simulated fights. Adjust them after real matches.

### 4.4 Fighter states and knockdowns

**Now.** One clear set of states, decided by the host:

| State | How it starts | What the player can do | How it ends |
| --- | --- | --- | --- |
| Standing | Default | Everything | A hit or lost balance |
| Staggered | A small stumble or moderate hit | Keep fighting with weaker balance. No recovery prompt. | Balance returns, or it gets worse and they fall |
| Downed | A significant fall or impact, or too much stun | Press to recover. The body stays loose, physical and grabbable. | Recovery fills up, or time runs out |
| Recovering | Recovery succeeded | The body physically tries to stand up | Back on their feet |
| Standing again | Got up | Everything | Becomes Standing |
| Eliminated | Health at zero, fell out, or failed to recover | Nothing until the next round | Next round |

- Minor stumbles, ordinary falls and severe knockdowns must be clearly different.
- Only significant falls and impacts start the recovery challenge.
- A downed fighter's body temporarily loses enough strength that it cannot stand.
- "Standing again" protects against another knockdown for 2.1 seconds.
- Holding a rail or rope prevents an ordinary knockdown, but not a severe one. A fighter teetering on the edge cannot be knocked down, but can be pushed out.
- Punches do 40% damage to a fighter on the floor and never extend the count.

### 4.5 Getting back up

**Now.** A downed player sees a prompt and repeatedly presses a button to recover.

| Setting | Value |
| --- | --- |
| Time to recover | 6 seconds |
| Valid presses, standard knockdown | About 10 |
| Minor falls | 6 |
| Severe hits or high stun | Up to 10 more |
| Each earlier knockdown in the round | 2 more |
| Limits | At least 4, at most 15 |
| Fastest press that counts | One every 0.12 seconds |
| Hold to recover | 4.4 presses a second. The hardest count takes 3.4 seconds. |

- **Success:** the fighter physically attempts to stand.
- **Failure:** technical knockout, and the opponent gets one round point.
- The prompt appears only on the downed player's screen and shows progress and time left.
- The button is Space and can be changed in the options. There is no controller button yet.
- **Hold to recover** is a menu option for players who cannot or do not want to press quickly. Holding and pressing do not add up.
- The host decides downed state, progress, deadlines, results and how often a press may count. Macros and impossibly fast pressing must give no advantage.
- The overhand button is ignored for 0.35 seconds after standing, so a last press does not start a punch.

### 4.6 Grabbing, wrestling and throwing

**Now**

- One hand can hold the opponent or a rail handle. Too much tension breaks the grip.
- Holding costs 9 stamina a second, or 14 when dragging a downed opponent, and lasts 3.2 seconds at most. The arm then needs about 2 seconds of rest.
- Turning swings the opponent around the holder. Being pulled off balance for 0.42 seconds, by a holder who backs away or turns, causes a minor fall.
- Turning or running and letting go throws the opponent. Turning speed, run-up, footing, hand injuries and stamina decide the strength. A throw costs 14 to 44 stamina.
- A thrown opponent who keeps their feet is open for 0.35 to 0.75 seconds, depending on the strength of the throw, and starts punching again a little sooner than that. This does not apply to a downed opponent, one who has just got up, or one with Concrete Shoes.
- When both fighters throw in the same step, both throws count. Neither goes first.
- An opponent who is teetering on the edge and is thrown outward goes over.
- A downed opponent can be grabbed, dragged at 62% speed and thrown. Getting up breaks the hold.
- Landing more than 35 cm beyond the edge is a ring-out. Closer than that, the fighter catches on the rim.
- A limp body sliding slowly stops at the rim. A shove, pull or throw can still carry it out.

**Rules for later changes**

- Prevent endless grabs, unstable joints, permanent pinning and effortless ring-outs.
- Fighters must not be attached so rigidly that wrestling looks or feels unnatural.

### 4.7 Ropes and anchors

**Now.** The ropes spring fighters back. Each side of The Ring has an open gap in the middle, marked with stripes, where fighters can fall out. There are 16 yellow handles to grab, and the ropes between them can be grabbed too, even from the floor.

### 4.8 Upgrades

**Now, since v0.10.0.** Between rounds the players choose from three big cards. There are 20 cards for four places: **Hand, Feet, Guard and Heart**. Each place holds one card, so a new one pushes the old one out. Every card gives something that changes how you fight, and takes something away.

- **Who chooses:** the loser of a round always. The winner in the first deal and then in every third one. The winner watches otherwise, and sees what is coming. A draw gives no cards.
- **What is offered:** three cards for three different places. The first is for an empty place if there is one. The second fits a card you have. The third works against a card of your rival. The card says so: FITS, BEATS or REPLACES.
- **Rare** cards are stranger, not stronger. There are none in the first deal. Someone three or more rounds behind always gets one.
- **Time:** 12 seconds. Then a card for an empty place is taken, or everything stays. Q keeps all cards. A card can be taken once all three lie open, after 1.1 seconds. Your rival sees your card only when both have chosen. Then both see the choices for 1.1 seconds.
- **On the fighters:** every card can be seen on the body, for example sunglasses for Showboat. Small icons show the cards of both players during the fight. An icon jumps when its card does something.
- **Not together:** Showboat and Cornered. Both take the guard away, so the second price would be free.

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
| Heart, rare | Not Dead Yet | The first knockout of a round is only a knockdown, back with 35 health | 120 health instead of 150 |
| Heart, rare | Cornered | Below 50 health, punches are free and you cannot fall | 45 less stamina. No guard below 50 health |
| Heart | Jack-in-the-Box | Getting up pushes a rival within 2.2 m away at 6 m/s | You fall more easily |
| Heart, rare | Vampire | Clean hits give back 20% of their damage as health | A miss costs 5 health, a missed jab 2 |

**Gone with v0.10.0:** Heavy hitter, Big boy, Rubber bones, Iron grip, Sticky feet, Long arm, Fast hands, Thick skull, Iron jaw, Steel neck, Steel knees, Quick recovery, Strong core, Second wind, Revenge, Combo king, Last stand, Shield, Shock glove and Flail. Most of them only moved a number that nobody could feel. Featherweight, Glass Cannon, Sledgehammer, Spring Glove and the hook stayed in a new form.

### 4.9 Mana

**Left out of v0.10.0 on purpose.** A second bar next to stamina would have made the fight harder to read, and several ideas for it became cards that cost something else: the quick step through punches, the ram that floors, the shockwave when getting up. It can still come later if real players miss it.

The old plan was an optional resource for Shockwave Punch, Temporary Super Strength, Burst Dash, Temporary Impact Resistance, Emergency Balance Recovery and Enhanced Knockback, with a clear cost, a limit and an answer for the opponent.

### 4.10 Weapons

**Now.** Weapons are the cards for the hand: Sledgehammer, Spring Glove and Fishing Hook. The hammer blocks grabbing. **Q** drops a weapon until the next round. No random weapon drops during a round.

**Later, if real players want more:** frying pan, rubber chicken, foam sword or baseball bat. Each would need its own reach, weight and stamina cost.

### 4.11 Upgrade balance

- Every upgrade should be an interesting choice.
- Winning early rounds must not make a player unbeatable.
- The host decides upgrades, mana, weapon ownership and ability results.
- The game must not become an overcomplicated RPG.

### 4.12 Computer opponent

**Now.** A livelier practice partner since v0.8.2. It sprints in, throws combos, uses heavy punches when the player is dazed, guards, dodges, grabs and throws, and keeps away from the edge. When knocked down it presses at a steady human speed, and it backs off while the player is down. It has no difficulty setting.

**Skipped with v0.9.0, not planned now.** An entertaining training partner that behaves like an imperfect person, not a predictable script. It should:

- keep a good distance, move around the player, retreat, and avoid the edges
- choose suitable punches, use combos and counterattack
- manage stamina and avoid spamming heavy attacks
- notice when the player is vulnerable and try for ring-outs
- grab, throw, use anchors and recover from knockdowns

| Difficulty | Behaviour |
| --- | --- |
| Easy | Slow reactions, frequent mistakes |
| Normal | Balanced aggression, competent positioning |
| Hard | Better decisions, timing and stamina use |

- Difficulty changes decisions. It never secretly adds health, damage or stamina.
- The computer follows the same rules as a person, including the recovery challenge, with believable reactions and button pressing.
- Use a lightweight approach, such as a state machine or utility AI, without unnecessary complexity.

## 5. Presentation

### 5.1 HUD

**Now.** Clean, minimal and suited to a cartoon party game.

| Bottom left, local player only | Elsewhere | Not shown |
| --- | --- | --- |
| Health and a body figure | Match score, top centre | Opponent's health |
| A large stamina bar, marked with the price of an overhand and a charged punch | Recovery prompt, only when downed | Opponent's stamina |
| Labels while they apply, such as STAGGERED, STUN, WINDED or WEAK ARM | Controls before each round, in the Escape menu, or always with F1 | Opponent's exact stun |
| Space for mana later | All 15 body parts, in the Escape menu | |

Players should judge their opponent by how they move and react.

### 5.2 Hit feedback

**Now**

- A marker at the point of contact, then the body part and the damage, for example `HEAD — 24 DAMAGE`. BLOCKED, COUNTER and combos are named.
- Hits of 18 damage or more look heavier and give a small camera kick.
- A staggered or downed opponent gets a label and stars. Their exact stun stays hidden.
- When you are hit, the screen edges flash and the damage appears beside your health.
- **Shake** can be Off, Low, Normal or High. Off also stops the movement of the hit messages.
- Damage appears only after the host confirms it.

**Rule for later changes.** Feedback must not hide the fight. Any "freeze" effect on impact must be visual only and never pause the shared match.

### 5.3 Recovery screen

**Now.** It appears only when you are down. It shows the button, one block per press needed, the time left, and a clear success or failure. Players can hold the button instead of tapping, and choose any key.

### 5.4 Art direction

**Now.** The look is original and minimalist:

- Low-poly shapes, oversized heads and exaggerated proportions.
- Simple faces and funny, recognisable silhouettes.
- Bright colours, minimal textures and lightweight materials.
- Bodies that bend and react expressively. The physics decides where a body goes. Drawn-only movement such as breathing, squash and swinging hair comes on top and never moves a hitbox.

What to learn from each reference: simple geometry and materials from Muck, funny silhouettes from Crab Game, and expressive bodies from Human: Fall Flat.

### 5.5 The four fighters

**Now**

| Fighter | Look | Origin |
| --- | --- | --- |
| Blue | The default look: plain blue outfit, short hair | New, replaces Classic |
| Rapper | A fictional rapper: braids, cream shirt, gold chain. Uses no real name, logo or portrait. | New, replaces Cactus |
| Red | The default look in red | New |
| Alien | Green, big black eyes, two antennae | New |

The user chose these four on 28 December 2026, instead of the Streamer and Wildcard fighters. All four share one smooth, plain body. Only the colours and the head differ. The glove always shows the corner: blue for the host, red for the guest.

- **All four are fictional.** Real people may inspire energy or comic timing only. Do not copy anyone's face, name, voice, logo or signature look.
- All fighters share the same stats, hitboxes, skeleton and physics. Skins never affect gameplay.
- Each player must keep seeing the other's choice live in the lobby. All 16 combinations were tested with two copies on one Mac.

### 5.6 Lighting and arena

**Now.** The Ring floats on a bright sea with islands, clouds and a gradient sky. Falling out makes a splash. The rooftop has an evening sky, the ice rink a pale one. **No new maps.** Anything added later must stay as cheap: avoid expensive shaders, many moving lights, high-resolution textures and unnecessary post-processing. Keep the existing render pipeline (URP).

### 5.7 From lobby to fight

**Now.** The lobby and the arena share one Unity scene, so nothing is loaded when a match starts. It feels as if the camera physically enters the world:

1. Both players stay visible in the lobby, and skin changes appear in real time. The chosen skins are kept through the whole transition.
2. The arena is already loaded.
3. The camera moves toward the local player's fighter.
4. It blends smoothly into the first-person view.
5. The arena is revealed through a fitting environmental effect.
6. Both computers confirm they are ready.
7. A short countdown runs.
8. Both players gain control at the same moment.

The way in takes 3.4 seconds. The fighters hop to their places, the islands dive and pop up again, the ropes shoot from post to post, and both fighters greet. The camera is in first person 0.7 seconds before the bell.

- The host holds the clock until both computers have drawn the ring. If the guest does not get ready within 12 seconds, both go back to the lobby, still connected.
- The guest opens its controls at the moment the bell rings on the host, not when the news arrives.
- **Way into the ring: Short** in the options cuts straight to first person. A computer that cannot keep up does the same by itself.
- A rematch uses the same way in, starting with a cut.

### 5.8 Audio

**Now.** Sound effects are off. The five simple effects (swing, hit, grab, footstep and fall) and their code are kept, and come back with one switch in the `Impact` asset.

## 6. Networking and performance

### 6.1 Who decides what

The **host's computer decides everything that matters**: movement, hits, damage, stamina, stun, knockdowns, recovery, grabs, throws, upgrades, mana, weapons, deaths and score. The guest sends button presses and shows the result. Guest controls should feel immediate, but the guest never decides an outcome. Two computers must never both control fighters who are physically connected.

### 6.2 Current setup

| Item | Now |
| --- | --- |
| Online | Unity Relay with an invite code; no account needed for the friend |
| Local network | Direct connection by IP address, port 7777 |
| Simulation | 50 steps per second on the host |
| Updates to the guest | 470 bytes, 50 times per second. About 25 kB per second. |
| Own fighter | The guest looks ahead with the host's own footwork rules, then corrects to the host's answer. It never decides hits, falls or score. |
| Rival | Played back slightly behind live. The delay follows the measured jitter. |
| Button presses | Repeated until the host confirms them, so a lost packet costs almost nothing |
| Version check | Both players need the same protocol number, currently 20, and the same fight settings |

All 15 body points are sent for both fighters in every update, packed small. Measurements showed bandwidth was not a cause of lag.

### 6.3 Fixing lag

**Now.** v0.5.0 measured first and found two main causes:

- **The guest waited for the host before moving.** Fixed. Own movement now shows in 50 ms at any tested ping, the same as for the host. It took 134 to 284 ms before.
- **The online service is far away.** Unity Relay has no region in Africa. From South Africa the nearest is Mumbai, about 140 ms away, so two players there get a ping of about 300 ms. Hits, grabs and knockdowns still arrive that late, and at that ping the guest's punches missed more often than the host's (49% against 30%). Scripted hosts won 56 of 63 rounds (v0.8.0) there, 50 of 70 at 150 ms, and half without delay. A test showed that the delay itself is the cause: with equal delays for both fighters the rounds were even (23 to 19 at 300 ms). A more direct connection would fix it.

Figures, conditions and limits are in the development log.

### 6.4 Targets

- Stable 60 FPS with even frame pacing on suitable hardware.
- macOS through Metal, and Windows through its supported graphics system.
- Lightweight quality presets where useful.
- Never give up core gameplay physics just to raise FPS.

### 6.5 Connection tests

| Condition | Values |
| --- | --- |
| Added latency | 0, 50, 100, 150 and 300 ms |
| Jitter | With and without |
| Packet loss | Moderate |

In each case the host and guest must agree on combat, recovery, grabs, throws, deaths and score. Always state whether a result came from simulated conditions or two real computers.

### 6.6 Diagnostics overlay

**Now.** F3, or **Connection readout** in the options, shows FPS, frame time, ping, jitter, lost packets, bandwidth, simulation step, look-ahead, corrections and the online region.

## 7. Controls

**Now.** Keyboard and mouse only. Every key and mouse button below can be changed in the options, separately for each punch style. There is no controller support.

| Action | Easy (default) | Classic |
| --- | --- | --- |
| Look | Mouse, or left and right arrows to turn | The same |
| Move | W A S D, or up and down arrows | The same |
| Light punches and combos | Left click, again and again | Left click with a movement direction |
| Overhand, or hold for charged | Right click or F | F |
| Sprint | Hold Shift | Hold Shift |
| Quick step | Space with a direction | Space with a direction |
| Guard | C or the side button of the mouse | The same |
| Grab | E | E or right click |
| Throw the rival you hold | Left click, E or Q | E, Q or right click |
| Let go, drop item | Q | Q |

| Always the same | Input |
| --- | --- |
| Choose a card | 1, 2 or 3 twice, or click. Q twice keeps your cards |
| Get up | Tap Space, or hold it if chosen in the options |
| Pause menu and options | Escape. Practice stops, a match against a friend goes on. |
| Connection readout | F3 |
| Keep the controls list on screen | F1 |

**Planned.** A controller recovery button, as part of controller support. See [Open questions](#11-open-questions).

## 8. Roadmap

| Version | Name | Focus | Before starting |
| --- | --- | --- | --- |
| v0.2.0 | Rubber Bones | Body physics and movement | Built |
| v0.3.0 | Heavy Hands | Punches and combos | Built |
| v0.4.0 | Down But Not Out | Knockdowns, recovery, wrestling | Built |
| v0.5.0 | Smooth Connection | Lag and performance | Built |
| v0.6.0, v0.6.1 | Impact | HUD, feedback, stamina | Built |
| v0.7.0 | Identity | Characters and lighting | Built. Gate A postponed by the user on 28 December 2026, not passed |
| v0.8.0, v0.8.1 | Enter the Ring | Lobby-to-match transition, easier controls, options, faster pace | Built |
| v0.8.2, v0.8.3 | Quick Feet | Sprint, quick step, ram, looser bodies, faster response | Built |
| v0.9.0 | Sparring Partner | Computer opponent | **Skipped by the user** on 28 December 2026 |
| v0.10.0 | Chaos Theory | Cards between rounds, weapons as cards | Built. Gate B skipped by the user, not passed |
| v0.11.0 | Quality Control | Bugs, balance, speed | Built |
| v0.12.0 | Friends Alpha | First full playable release | Built as a release candidate. Not yet tested by two people |

**Gate A: is it fun?** Postponed by the user on 28 December 2026 so that v0.7.0 could start. It is not passed, and the ten matches still need to be played. Pass the ten-match fun test before significant work on skins, transitions, mana or weapons. Swap the host after every match. A lopsided result at a high ping says something about the connection, not about the fighting.

**Gate B: is it stable?** Skipped by the user on 28 December 2026, together with v0.9.0. It is not passed: no real match between two computers has been played. Start v0.10.0 only when the core game is enjoyable and online duels are reliable enough for playtesting. If online combat is still significantly unstable, write down what is blocking it instead of starting.

Every version also follows the [rules for every version](#9-rules-for-every-version).

### v0.4.0: Down But Not Out

**Goal.** Turn falling, stun and lost balance into meaningful gameplay with a full knockout and recovery system.

**Inspect first:** body physics, combat, health, stamina, networking and round management.

**Build**

- [Fighter states](#44-fighter-states-and-knockdowns)
- [Stun](#43-health-stamina-and-stun)
- [Recovery challenge](#45-getting-back-up), with a hold-to-recover prototype
- [Technical knockout](#ways-to-lose-a-round) as the third way to lose a round
- [Wrestling and throwing](#46-grabbing-wrestling-and-throwing), and [grabbing ropes](#47-ropes-and-anchors)

**Test.** Ticked items passed in the editor with simulated inputs. The last one was also checked with two copies on one Mac. None has been tested by two people yet.

- [x] Ordinary falls and severe knockdowns
- [x] Successful and failed recovery
- [x] Recovery while being grabbed
- [x] Throwing a downed opponent
- [x] Several knockdowns in one round
- [x] Health knockouts and ring-outs
- [x] Both fighters eliminated at once
- [x] Everything resets between rounds
- [x] Host and guest agree on every way of losing

**Record:** results, remaining risks and all configuration values.

### v0.5.0: Smooth Connection

**Goal.** Find out why online play lags, then fix the real cause.

**Inspect first:** networking, body physics, combat, grabs, recovery and physics synchronisation.

**Diagnose.** Take measurements with the available profiling and network tools before changing anything. See [Fixing lag](#63-fixing-lag).

**Networking**

- Research official Unity documentation and technical references for the installed packages.
- Investigate client-side prediction, reconciliation, snapshot interpolation, tick rate, message frequency, bandwidth and latency compensation.
- Avoid sending every body joint more often than needed.
- Evaluate separating the host's decisions from cosmetic movement calculated locally.
- Put stable punching, wrestling, throws, rope contact and knockdowns first.

**Performance**

- Profile processor, graphics and physics time per frame.
- Investigate collision layers, joint counts, solver iterations, the fixed timestep, unnecessary Update calls, memory allocations, garbage collection, pooling, draw calls, materials and shader cost.
- Add quality presets where useful.

**Also build:** the [diagnostics overlay](#66-diagnostics-overlay).

**Test.** Ticked items passed with two copies on one Mac and simulated connections. Two separate computers have not been tested.

- [x] All [connection tests](#65-connection-tests)
- [x] Host and guest agree on combat, recovery, grabs, throws, deaths and score

**Record:** before and after measurements, exact test conditions, improvements, limits and remaining bottlenecks. Do not claim lag is gone unless tests support it.

### v0.6.0: Impact

**Goal.** Make fights easy to read and satisfying. This version covers only readability, combat feedback and resource balance.

**Build**

- [HUD](#51-hud), [hit feedback](#52-hit-feedback) and [recovery screen](#53-recovery-screen)
- [Stamina changes](#43-health-stamina-and-stun)
- All balance values exposed for easy adjustment, in the `Impact` asset
- [Sound effects off](#58-audio), with the audio system kept

**Test.** Ticked items passed in the editor and with two copies on one Mac. Nobody has played it yet.

- [x] The HUD shows correct values
- [x] Damage appears only after the host confirms it
- [x] Stamina behaves as designed
- [x] Recovery prompts work
- [x] Different screen resolutions
- [x] Host and guest interfaces are consistent

**Record:** changes, balance values and tests.

### v0.7.0: Identity

**Goal.** Give the game an original, minimalist look. Gate A was postponed by the user, so the fun of the fighting is still unproven.

**Inspect first:** models, rigs, materials, colliders, skin selection and the render pipeline.

**Build**

- [Art direction](#54-art-direction) and [four fighters](#55-the-four-fighters)
- [Lighting and arena presentation](#56-lighting-and-arena) for The Ring

Use the Blender and Unity MCP tools if available. If not, note the limitation and use other project tools where practical.

**Test**

- [x] Profile geometry, materials, draw calls, shadows and graphics time
- [ ] macOS Metal and Windows still work (Metal yes, Windows not tested)
- [x] No new physics, skeleton or multiplayer problems
- [x] Skins stay synchronised in the lobby

**Record:** Blender and Unity assets made, model statistics, material decisions, performance, skin synchronisation and remaining issues.

### v0.8.0: Enter the Ring

**Goal.** Make lobby to match feel seamless.

**Inspect first:** main menu, lobby, character previews, skin synchronisation, cameras and scene loading.

**Build**

- The [lobby-to-fight sequence](#57-from-lobby-to-fight). Investigate background loading, camera blending, preloading and asset-loading strategies.
- The host coordinates readiness and the start. Combat never begins before both players are ready.
- Handle slow loading, disconnects, failed loads, cancelled matches and rematches gracefully.
- Never duplicate network objects or players. Keep match rules unchanged.
- Added by the user on 28 December 2026: easier controls, an options menu with field of view, a faster fight, and more animation on top of the physics.

**Test**

- [x] Host and guest views, with different skins
- [x] A slow-loading guest
- [x] Disconnects
- [x] Repeated matches
- [x] Frame-time spikes while loading

**Record:** implementation details, tests and limitations.

### v0.9.0: Sparring Partner (skipped)

The user skipped this version on 28 December 2026. v0.8.2 already has a livelier practice opponent. The plan stays here in case it is wanted later.

**Goal.** A computer opponent that is fun to train against and helps test the game.

**Inspect first:** the current computer opponent, movement, combat, wrestling, stamina and knockouts.

**Build**

- The [computer opponent](#412-computer-opponent) with three configurable difficulties
- Where practical, computer matches that help automatically test combat, physics stability, scoring and round resets

**Test**

- [ ] Works with every existing system
- [ ] Cost of its decision-making is measured

**Record:** AI design, behaviours, tuning, tests and outstanding problems. Computer matches never replace feedback from real players.

### v0.10.0: Chaos Theory

**Built on 28 December 2026.** Mana was left out on purpose, see [4.9](#49-mana). The user skipped Gate B.

**Goal.** Make matches more replayable with choices that change how people fight.

**Inspect first:** upgrades, combat, any mana-related code, stamina, weapon handling and the flow between rounds.

**Build, starting small**

- [Upgrade changes](#48-upgrades)
- [Mana](#49-mana), experimental and removable
- [Weapons](#410-weapons), experimental

Follow the [balance rules](#411-upgrade-balance). First to nine and all three ways of losing a round stay the same.

**Test**

- [x] Choosing, choosing at the same time, and running out of time
- [x] Cards together: one for each place, no stacking
- [x] Weapons. Mana was not built
- [x] Match resets
- [x] Host and guest agree

**Record:** experimental balance values and known problem combinations.

### v0.11.0: Quality Control

**Goal.** Make everything work together as one stable, enjoyable game. **No major new features.**

**Review gameplay**

- Movement response, body stability, punch satisfaction, attack variety, combos and body-part reactions
- Stamina, wrestling, throwing, knockout frequency, recovery difficulty and technical knockouts
- Upgrades, mana, weapons and computer opponent behaviour

**Find and fix**

- Unavoidable combos and endless grabs
- Excessive knockback and unstable physics
- Overpowered upgrades and resource exploits
- Unfair loss of control, and anything that feels unintentionally janky

Tune for fun over realism. Put critical bugs and stability ahead of cosmetic perfection.

**Test**

- [ ] Host and guest agree on movement, hits, health, stamina, stun, recovery, grabs, throws, upgrades, mana, weapons, deaths and score
- [ ] Complete first-to-nine matches, rematches, disconnects and transitions
- [ ] Latency, jitter and packet loss, where supported
- [ ] Earlier performance measurements repeated: frame spikes, memory, physics, network traffic, garbage collection and graphics, on macOS Metal and Windows
- [ ] Automated tests for fixed rules; editor and multiplayer tests for physics
- [ ] All three ways of losing a round, and replays when both lose at once

Performance work must not reduce combat quality.

**Record:** a detailed release-readiness report with verified features, failed tests, unresolved bugs, before and after measurements, balance changes, platform limits and what a real two-player playtest needs.

### v0.12.0: Friends Alpha

**Goal.** Two friends can launch, connect, pick characters, enter The Ring, finish a first-to-nine match and rematch without critical problems. It should feel goofy, expressive, smooth and genuinely enjoyable. **No automatic new content.**

**Read first:** the Game Brief, the development log and every release-readiness report. (The notes mention a `Game-Brief.md`, but it is not in this copy of the project.)

**Verify**

- [ ] Main menu, lobby, hosting and joining
- [ ] Four synchronised skins and the lobby-to-match transition
- [ ] Physics-driven movement, full-body punching, combos and damage reactions
- [ ] Wrestling, throwing and stamina
- [ ] Recovery challenges, health knockouts, ring-outs and technical knockouts
- [ ] First-to-nine scoring and replays when both lose at once
- [ ] Upgrades, plus experimental mana and weapons
- [ ] Computer training and rematches
- [ ] Performance and network stability

Experimental features may stay switched off if they harm the experience.

**Builds**

- Make macOS and Windows builds where the installed tools allow. Test the actual builds, not just the editor.
- Record missing platform support or signing requirements honestly.
- Include controls, host and join instructions, known issues, graphics settings and troubleshooting.
- Do not publish or upload anything without permission.

**Record:** update the development log, README and [changelog](CHANGELOG.md) with the real release status, supported platforms, measured performance, known issues and remaining priorities.

**Final playtest:** run every test the available tools allow, then list what still needs the two players.

If the build meets its acceptance criteria, create a release checkpoint in version control. If critical problems remain, call it a **release candidate**, not an alpha.

## 9. Rules for every version

1. **Save first.** Make a recoverable checkpoint before changing anything.
2. **Read first.** Read the development log and inspect the systems involved.
3. **One version at a time.** Finish it, then stop. Do not start the next one.
4. **Protect what works.** Keep existing rules and features unless the version changes them.
5. **Write it down.** Update `DEVELOPMENT_LOG.md` with results, settings, risks and known problems.
6. **Be honest about testing.** Say which kind of test each result came from:
   - in the Unity editor
   - in a finished build
   - two copies on one computer
   - two separate computers over the internet
   - still needs two real people
7. **Never invent results.** An untested feature is untested.
8. **Do not publish without permission.**
9. **Raise the protocol number** whenever the data sent between players changes, so mismatched versions cannot connect.

## 10. Alpha, beta and release

| Version | Stage |
| --- | --- |
| v0.1.0 to v0.11.0 | Pre-alpha development |
| v0.12.0 | Friends Alpha |
| v0.13.0 onward | Alpha improvements and more content |
| v0.5x.0 | Possible beta |
| v0.9x.0 | Release candidates |
| v1.0.0 | Full release |

These ranges are suggestions. Reaching alpha depends on how well the game plays, not on finishing a list of tasks.

## 11. Open questions

| Question | Why it matters | Recommendation |
| --- | --- | --- |
| Has the game passed the fun test? | Everything after v0.6.0 depends on it. | Play ten matches with upgrades off, at a low ping where possible and with a new host each match. Write down the host, the ping, the score, and what was fun and what was not. |
| Can two real computers play reliably? | Not tested yet. The Mac against Windows match was postponed on 28 December 2026. | Play it when convenient, with F3 on, and write down the ping. |
| How should two players in South Africa connect? | Relay adds a ping of about 300 ms because its nearest region is Mumbai. In scripted fights at that ping the host won 56 of 63 rounds (v0.8.0). | Try a direct connection through **Local / LAN**. If it helps, consider building it into the invite flow. If not, the choice is between accepting it, giving both players the same delay, and hit compensation. Compensation helped little in the reviewer's model. |
| Is controller support wanted now? | The recovery button should suit a controller, but nothing else supports one. | v0.4.0 is keyboard only. Plan controllers as separate work. |
| Does the new stamina feel right? | It was tuned with simulated fighters, not people. | Note when you run out and whether landing punches feels rewarded. Adjust the `Impact` asset. |
| Do the stun and recovery values feel right? | They come from simulated fights, not people. | Note how often you are knocked down and whether 10 presses is tiring. Adjust the `DownButNotOut` asset. |
| What happens to version names? | Public downloads already use `v0.3.0-duel` and `v0.4.0-impact`, and "Impact" is also the name of v0.6.0. | Never reuse an old tag. Add the update name, such as `v0.4.0-down-but-not-out`, and consider renaming v0.6.0. |
| What about the other three arenas? | The roadmap focuses on The Ring. | Keep them as optional prototypes. Do not expand them before alpha. |
| Do the existing hand items stay? | They overlap with the planned cartoon weapons. | Decided in v0.10.0: hammer, spring glove and hook are cards now. |

## 12. Tuning values

| Value | Now | Planned start | Version |
| --- | ---: | ---: | --- |
| Rounds to win | 9 | 9 | |
| Health | 150 | No change planned | |
| Stamina | 160 | | |
| Stamina recovery per second | 52 | | |
| Stamina back for a clean hit | 40% of its cost | | |
| Guard cost per second | 5.5 | | |
| Throw cost | 14 to 44 | | |
| Knockdown length | Up to 6 s | | |
| Presses to recover | 4 to 15 | | |
| Knockdown protection after standing | 2.1 s | | |
| Edge save time | 0.88 s | | |
| Upgrade choice time | 12 s | Keep until people have played it | |
| Cards at once | 4, one for each place | | |
| Simulation rate | 50 per second | Keep | |
| Frame rate target | 60 FPS | | |

Combat values, items and the strength of upgrades are in the `Impact` asset, together with how hits look and the sound switch. Body movement is in the `RubberBones` asset. Stun, knockdowns, recovery, holds and throws are in the `DownButNotOut` asset.

## 13. Glossary

| Term | Meaning |
| --- | --- |
| Active ragdoll | A floppy physics body that still tries to stand and move |
| Bandwidth | How much data is sent each second |
| Checkpoint | A saved copy of the project to return to if something breaks |
| Client-side prediction | Showing the guest's own actions immediately, then correcting them if the host disagrees |
| Garbage collection | Automatic memory clean-up that can cause small stutters |
| Host | The player whose computer runs the match and decides results |
| HUD | Information drawn on screen during play |
| Jitter | Uneven delay between network messages |
| Latency | The delay before one player's action reaches the other |
| Packet loss | Network messages that never arrive |
| Protocol | The agreed format of the data sent between players |
| Ring-out | Losing the round by falling out of the arena |
| Technical knockout | Losing the round by failing to get up in time |
| Tick | One step of the simulation, 50 per second |
