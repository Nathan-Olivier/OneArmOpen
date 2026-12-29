# One Arm Open

Fight a friend in first person in a training ring. Each fighter has one glove. Blue hosts and red joins. Pick one of four fighters, a map and the rules before hosting or practicing.

## Play together

Use matching **Friends Alpha v0.12.0** builds on both computers. Older builds cannot join. If the host turns you away because of different fight settings, compare the settings code that the message or F3 shows on both computers.

1. On Windows, choose **Extract All** on the ZIP, open the extracted folder and launch **One Arm Open.exe**. Keep all the files together. On Apple silicon Macs, open **One Arm Open.app**.
2. The host chooses **Host Match**, picks 3, 5 or 9 points to win and clicks **Create Invite**. Nine is the default.
3. Click **Copy Code** and send that code privately to your friend. Keep the host game open.
4. Your friend copies just the code, leaves the field empty and clicks **Paste & Join**. They can also type the code and click **Join**.
5. Once the guest appears, click **Start Match**. The camera flies into the ring and counts down. The fight starts at the same moment on both computers, once both are ready. Both players choose **Rematch** at the end to play again.

The game signs in anonymously to Unity Relay. Both computers need internet access to the service. Your friend needs no Unity account, VPN, router configuration or Unity installation. If a code expires, leave the lobby and create a fresh invite. A disconnect ends the current match.

### If it feels laggy

Press **F3** and look at **PING**. Your own movement stays quick at any ping, but hits and grabs arrive that much later.

Invite codes use Unity's servers. There are none in Africa, so two players in South Africa connect through Mumbai at a ping of about 300 ms. A direct connection should be much faster, but has not been tested yet:

1. Both install the same private network app, such as Tailscale or ZeroTier, and join one network.
2. Both choose **Local / LAN**. The host clicks **Host Local**.
3. The guest enters the host's address from that app and clicks **Join Local**.

If the game runs slowly, set **Graphics** to **Fast** under **Options, Screen**. The host needs at least 20 frames per second. Below that, both players see slow motion.

## Controls

| Action | Input |
| --- | --- |
| Turn and look up or down | Mouse, or the left and right arrow keys |
| Walk, back up and sidestep | W, S, A, D |
| Sprint | Hold Shift |
| Quick step to dodge or close in | Tap Space with a direction |
| Knock a rival back with your shoulder | Sprint into them |
| Punch | Left click. Click again after a hit for a combo: jab, hook, uppercut |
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

**Every key can be changed** under **Options, Controls**. The same page has the **Classic** punch style from earlier versions: left click with a direction (none jab, W straight, A or D hook, S uppercut), overhand on F, grab on E or right click. In Classic you throw a rival with E, Q or right click, not with left click. Both styles throw the same punches for the same stamina.

**Practice vs CPU** starts an offline first-to-three fight. Escape pauses it, except while you choose a card. A match against a friend goes on while your menu is open.

## Options

Open them from the lobby, or press Escape.

- **Game:** field of view (80 to 125 degrees), mouse speed, inverted look, camera shake, injury sway, and a short way into the ring for slow computers.
- **Controls:** punch style, tap or hold to get up, and every key.
- **Screen:** graphics (**Fast** for slow computers), full screen or window, smooth picture, and the connection readout.

## Something is wrong?

| Problem | Try this |
| --- | --- |
| The Mac says the app cannot be opened | The game is not signed by Apple. Open **System Settings, Privacy & Security**, scroll down and choose **Open Anyway** |
| Windows shows a blue warning | The game is not signed. Choose **More info**, then **Run anyway**. Only do this with a copy you got from your friend |
| "Could not join" | Use the same version on both computers, then create a new invite |
| The code does not work | Codes run out. The host leaves and creates a new one |
| Joining over LAN times out | Check the address and the port, and allow the game through the firewall on the host |
| It runs slowly | **Options, Screen, Graphics: Fast**, and close other programs. The host matters most |
| Hits arrive late | Press F3. A ping above 150 ms is felt. See "If it feels laggy" |
| The picture shakes too much | **Options, Game**: set Shake and Injury sway to Off |
| A key is awkward | **Options, Controls** changes every key |

**Known issues in v0.12.0**

- At a high ping the host has a clear advantage. Swap the host after every match.
- A lost connection ends the match.
- Not yet tested: the Windows version, two separate computers, and matches between real people.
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

Unity 6000.7.1f1, Netcode for GameObjects 3.3.1 and Multiplayer Services 2.6.0. Open Assets/Scenes/SampleScene.unity and enter Play Mode. The host simulates movement, combat, holds and scoring. The host also solves foot placement and the live joints. Clients smooth the received pose and animate the first-person glove, camera and knockout ragdolls locally. See DEVELOPMENT_LOG.md for physics tuning and verification. Online invites use the linked Unity project and Relay over DTLS over UDP. See PROGRESS.md in the project for test results and open issues.

See CHANGELOG.md for what changed in each version. See DEVELOPMENT.md for the project audit, architecture and repeatable simulation checks.
