# One Arm Open · Friends Alpha handover

The private [OneArmOpen repository](https://github.com/Nathan-Olivier/OneArmOpen) holds the project and [both downloads](https://github.com/Nathan-Olivier/OneArmOpen/releases/tag/v0.12.0-friends-alpha). Use **main** for the current project. The first commit restores the exact tree of FLDP revision **4b7a1d8**. Earlier commit identifiers in historical notes refer to the separate backup.

Open the project root with Unity **6000.7.1f1**. The scene is **Assets/Scenes/SampleScene.unity**. For tests and builds see [DEVELOPMENT.md](DEVELOPMENT.md) and [DEVELOPMENT_LOG.md](DEVELOPMENT_LOG.md). For play see [README.md](README.md). The next verification step is a real Windows launch and a two-computer match. Preserve protocol 20 for this release.

## What is where

| Folder or file | Content |
| --- | --- |
| Assets/OneArmOpen | All game code and the finished fighters |
| Assets/OneArmOpen/Resources | The three settings files with all fight numbers, and the fighters |
| Art/Fighters | The Blender file with the four fighters, and the scripts that build and import them |
| Verification | Checks, studies, test players and all results |
| GDD.md | Game design document: what the game should be |
| DEVELOPMENT_LOG.md | What was built, measured and tested in each version |
| DEVELOPMENT.md | How the code works and how to run the checks |
| README.md | Guide for players |
| CHANGELOG.md | Changes for players |

## Rules that matter

- A changed number must be changed in the code **and** in the file in Assets/OneArmOpen/Resources. The checks fail if they differ.
- Raise **ProtocolVersion** in RingGame.cs when messages, rules or the look-ahead change.
- Test scripts ending in .cs.txt are copied into Assets/OneArmOpen for a test build and **removed afterwards**. None may be in a release.
- Run all checks after every change, see "Run all checks" at the top of [DEVELOPMENT.md](DEVELOPMENT.md). Say honestly what was tested and how.
- More rules are in section 9 of the GDD.

## Decisions that belong to the owner

- **Host advantage.** At a ping of 300 ms the host wins most rounds. Possible answers: a direct connection (Tailscale or ZeroTier), the same delay for both, checking hits against what the guest saw, or accepting it. Nothing has been built for this.
- **Sound effects** exist but are switched off by an earlier decision.
- Keep the source and distributions private unless the owner approves a visibility change.

## Small faults that are known and open

Found in the last review. None of them stops a match.

- With Showboat or Cornered, a guest who holds the guard key often cannot start a heavy punch. ReadInput in RingSync.cs takes the guard key without asking CanGuard.
- A good invite code is cleared after a temporary Relay error, although the message says to retry. See RingRelay.cs, where joinCode is emptied.
- The guest's screen does not know that a Fishing Hook is resting after a throw. The guest is pulled back for a moment.
- Two checks in QualityChecks.cs are too loose to notice if their fix is lost: the speed limit of 14 metres a second and the rest of a Perfect Block guard.

## The first match between two people

1. Same build on both computers. Host creates an invite, guest joins.
2. Press F3 on both and write down the ping.
3. Play to nine with cards. Swap the host and play again. Try a rematch.
4. Let one player close the game in the middle of a round. The other should read that the host left or the connection was lost.
5. Ask both: Did it feel fast? Did losses feel fair? Which card was too strong, and which one was useless?
