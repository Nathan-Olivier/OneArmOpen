# One Arm Open

**Friends Alpha · v0.12.0** &nbsp; · &nbsp; First-person boxing for two players

Each fighter gets one glove. Punch, grab, throw or knock your rival out of the ring. Choose one of four fighters and fight to nine, or try a short practice match against the computer.

## Download the game

[Windows x64 ZIP](https://github.com/Nathan-Olivier/OneArmOpen/releases/download/v0.12.0-friends-alpha/OneArmOpen-v0.12.0-Windows-x64.zip) &nbsp; · &nbsp; [Mac ZIP for Apple silicon](https://github.com/Nathan-Olivier/OneArmOpen/releases/download/v0.12.0-friends-alpha/OneArmOpen-v0.12.0-macOS-arm64.zip) &nbsp; · &nbsp; [Release notes and checksums](https://github.com/Nathan-Olivier/OneArmOpen/releases/tag/v0.12.0-friends-alpha)

Sign in with a GitHub account that has access to this private repository. Both players need **v0.12.0** with protocol **20**. The ZIPs under **Assets** contain the game. The automatic source archives are for development.

| Platform | Start playing |
| --- | --- |
| Windows x64 | Choose **Extract All**, then open **One Arm Open.exe** in the extracted folder. Keep the data folder and DLLs beside it. |
| Apple silicon Mac | Unzip the archive and open **One Arm Open.app**. |

These are independent alpha builds without distribution signing or notarization. Check the archive's SHA-256 against the release if you need to verify a copy.

**Quick start** · Choose **Practice vs CPU** for a local fight. For online play, **Host Match → Create Invite → Copy Code**. The second player copies the code and selects **Paste & Join**. The host clicks **Start Match**. Press **F1** for controls and **F3** for connection details.

[Controls](#controls) · [Options](#options) · [Troubleshooting](#something-is-wrong) · [Changelog](CHANGELOG.md) · [Project setup](#project) · [Development log](DEVELOPMENT_LOG.md)

## Play together

1. Choose your fighter. The host picks an arena and 3, 5 or 9 points to win. Nine is the default.
2. The host creates an invite and shares the code privately. Keep the game open.
3. The guest pastes the code or enters it manually and chooses **Join**.
4. Wait for both fighters in the lobby. The host starts the match. Both players must vote **Rematch** to play again.

Invite matches use Unity Relay. Both computers need internet. Players do not need the Unity Editor or a Unity account. A disconnect ends the match.

### If it feels laggy

Press **F3** to check ping. The host confirms hits and grabs. High latency gives the host an advantage. Swap hosts after a match to compare. If you are on the same network, you can also try [Local / LAN](#local-or-lan).

## Controls

| Action | Input |
| --- | --- |
| Turn and look up or down | Mouse, or the left and right arrow keys |
| Walk, back up and sidestep | W, S, A, D |
| Sprint | Hold Shift |
| Quick step to dodge or close in | Tap Space with a direction |
| Knock a rival back with your shoulder | Sprint into them |
| Punch | Left click. Click again after each hit to chain a jab, hook and uppercut |
| Straight in a combo | Hold W while you click |
| Running punch | Sprint at your rival, then left click |
| Heavy punch | Right click or F. Hold it for more power, then release |
| Guard against punches from the front | Hold C or the side button of the mouse |
| Grab a nearby fighter, yellow handle or rope | E |
| Throw a rival you are holding | Turn or run, then left click, E or Q |
| Let go, or drop your item | Q |
| Get up after a knockdown | Tap Space quickly |
| Pause menu and options | Escape |
| Keep the list of controls on screen | F1 |

**Every key can be changed** under **Options, Controls**. The same page has the **Classic** punch style from earlier versions. Left click with a direction (none jab, W straight, A or D hook, S uppercut), overhand on F, grab on E or right click. In Classic, throw a rival with E, Q or right click. Both styles throw the same punches for the same stamina.

**Practice vs CPU** starts an offline first-to-three fight. Escape pauses it, except while you choose a card. A match against a friend goes on while your menu is open.

## Options

Open them from the lobby, or press Escape.

- **Game:** field of view (80 to 125 degrees), mouse speed, inverted look, camera shake, injury sway, and a short way into the ring for slow computers.
- **Controls:** punch style, tap or hold to get up, and every key.
- **Screen:** graphics (**Fast** for slow computers), full screen or window, smooth picture, and the connection readout.

## Something is wrong?

| Problem | Try this |
| --- | --- |
| "Could not join" | Use the same version on both computers, then create a new invite |
| The code does not work | Codes run out. The host leaves and creates a new one |
| It runs slowly | **Options, Screen, Graphics: Fast**, and close other programs. The host matters most |
| Hits arrive late | Press F3. A ping above 150 ms is felt. See "If it feels laggy" |
| The picture shakes too much | **Options, Game**: set Shake and Injury sway to Off |
| A key is awkward | **Options, Controls** changes every key |

**Known issues in v0.12.0**

- At a high ping the host has a clear advantage. Swap the host after every match.
- A lost connection ends the match.
- Windows execution, play between two separate computers and human match balance still need testing.
- Sound effects are switched off.

## Heavy Hands

You start with 150 health and 160 stamina. Aim with the mouse and click as you step. Each form uses the same glove. Sprint before a running punch. During a heavy windup you can still move. Guard (C) cancels a charge.

| Punch | Base damage / stamina |
| --- | --- |
| Jab | 8 / 9 |
| Straight | 15 / 20 |
| Hook | 17 / 28 |
| Uppercut | 16 / 26 |
| Overhand | 22 / 36 |
| Charged | 28 to 34 / 50 |
| Running | 17 before momentum / 34 |

The host measures charge and speed. Click while sprinting in, before you slow down against the other fighter. Watch the charge bar and release before the 2.6 s timeout. Leave space to recover after a miss. Aim, gear, timing, injuries and momentum change the result. Guard (C) facing a punch to take 3 damage with a normal glove. Counters add 7 base damage. Rest between swings to recover stamina. A clean hit gives back 40% of what the punch cost, unless your rival is on the floor. Blocked punches and misses give nothing back.

Sprinting costs stamina, and so does each quick step. Sprinting into a rival knocks them off balance, but if they guard facing you, you bounce off instead.

A clean jab or hook opens a short follow-up window, shown below the middle of the screen. Click again while the bar is visible. In the Classic style, add the direction the screen shows. Keep aiming at the rival. The defender can move, block or strike back between hits. Chains end at three.

Face your opponent to grab them. Move away to pull. Excessive tension breaks the grip. The ropes spring back. Look for the striped gaps. If you stumble, step back toward the centre or grab a nearby yellow handle. If both fighters go out together, the round is replayed.

## Knockdowns

Hard hits make you stagger or fall. Hits to the head also build up stun, shown above your health. Stun makes you easier to knock down and fades when you avoid hits.

When you are down, tap Space quickly to get up before the 6 second count ends. A small fall takes about 6 taps, a normal knockdown about 10 and the hardest 15. Each knockdown in the same round adds 2. If tapping is uncomfortable, set **Get up** to **Hold the key** under **Options, Controls**.

On the floor you take less damage, and you can grab a nearby rail or rope with E to avoid being dragged out. Getting up breaks a rival's hold, and you cannot be knocked down again for about 2 seconds.

You lose the round, and your rival gets one point, if you run out of health, fall out of the ring or fail to get up in time.

## Wrestling

Holding a rival costs stamina and lasts about 3 seconds at most. Your arm then needs a rest. Turn to swing them around you. A throw is stronger with a fast turn, a run-up, steady feet and plenty of stamina. A rival you throw is open for a moment, so follow up with a punch. Heavy throws cost up to 44 stamina. You can also drag or throw a rival who is down.

## The match screen

Your own fighter is at the bottom left: a body figure, your health and a large stamina bar. The two marks on the bar are the prices of an overhand and a charged punch. Short labels above it tell you when you are staggered, stunned, winded, off balance or hurt.

You cannot see your rival's health or stamina. Watch how they move. When you hit them, the game names the body part and the damage, for example **HEAD — 24 DAMAGE**. Stars around the head mean they are staggered or down.

The controls are listed before each round. Press F1 to keep them on screen. Set **Shake** to **Off** in the options for a calmer picture. Sound effects are switched off in this version.

## Condition and recovery

The figure shows your condition from behind. Your right hand is on the right. Green is healthy, amber means hurt and coral means heavy damage. Press Escape for all 15 values.

Aim with the mouse. Look lower to target the torso or legs. Head and neck damage affect balance and recoil. Arm injuries slow and weaken swings. Hand damage weakens grips. Damaged legs and feet reduce support. Each injured part starts recovering about 1.25 seconds after its last hit. Condition recovers at 16 points per second. Health stays lost until the next round. Use Shake and Injury sway to tune camera movement.

## Upgrades and arenas

Both players start without cards. Cards are on by default and can be turned off in the lobby. After a round the loser chooses one of three cards. The winner chooses too in the first deal and in every third one. Press 1, 2 or 3 to lift a card and press again to take it, or click it. Q twice keeps what you have. You have 12 seconds.

There are 20 cards for four places: hand, feet, guard and heart. A new card pushes out the old one in its place. Green is what you get, red is what you pay. A rematch clears all cards.

Hammer, spring glove and hook sit in your hand. Q drops them for the rest of the round. With the hammer you cannot grab until you drop it.

The Ring has spring ropes. Ice Rink reduces traction. In Trap Gym, keep clear of the flashing orange pads. On Rooftop, cross the wide middle bridge or the narrower side bridge. Missing either crossing means a fall.

## Local or LAN

Both players can choose **Local / LAN**. The host chooses **Host Local**. The guest enters the host's local IPv4 address and matching UDP port and clicks **Join Local**. Use 127.0.0.1 for two copies on one computer. LAN games start automatically and run to nine.

## Project

Open the repository root in **Unity 6000.7.1f1**. Load `Assets/Scenes/SampleScene.unity`, press Play and choose **Practice vs CPU**. The project pins Netcode for GameObjects 3.3.1 and Multiplayer Services 2.6.0.

| Location | Contents |
| --- | --- |
| [Assets/OneArmOpen](Assets/OneArmOpen) | Gameplay, networking, UI and four fighters |
| [Resources](Assets/OneArmOpen/Resources) | Fight, knockdown and movement settings |
| [Art/Fighters](Art/Fighters) | Blender source and import tools |
| [Verification](Verification) | Editor checks, simulation tools and earlier results |
| [Development](DEVELOPMENT.md) | How to run the checks and compare rules |
| [Handover](HANDOVER.md) | Build notes, known issues and the first two-computer test |
| [Design](GDD.md) | Game design and scope |

Use the same project revision and settings for both platforms. Build a normal macOS Apple silicon player and a Windows x86-64 player. Keep test drivers outside `Assets`. Publish the complete ZIPs together under [Releases](https://github.com/Nathan-Olivier/OneArmOpen/releases).
