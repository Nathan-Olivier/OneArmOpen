# Start here: One Arm Open v0.12.0

For the coding agent or person who takes over this project. Read this first, then [PROGRESS.md](PROGRESS.md) and the top entry of [DEVELOPMENT_LOG.md](DEVELOPMENT_LOG.md).

**One Arm Open** is a two-player, first-person boxing game with one glove each, made in Unity. The players are two friends, one on a Mac and one on Windows. The look is simple and funny, like Muck.

## Where things stand

- v0.12.0 Friends Alpha is built and tested as far as one Mac allows. It is a **release candidate**, because two people have not played it yet.
- **Still to do, in this order:**
  1. Make a Windows build and a Mac build from the same commit.
  2. Start the Windows build on a real Windows PC. No version has ever been started on one. The last Windows builds were made for v0.3.0.
  3. Play a match between the two computers. The list is at the end of this file.
  4. Upload to GitHub, once the owner agrees.
- Nothing after the first Unity commit has been pushed.

## The history is not on main

All versions since v0.4.0 are on the branch **checkpoint/2026-12-28**. The branch **main** holds only the first, empty Unity project. This copy has the branch **friends-alpha** checked out, which ends at v0.12.0.

    git log --oneline friends-alpha
    git for-each-ref refs/checkpoints      # saved states from before and after each version

## Before any push

- The remote **origin** is the owner's GitHub repository. **Check that it is private and ask the owner before the first push.** Older documents contain folder paths with user names, and ProjectSettings holds the Unity project IDs.
- **Every commit except the first carries the owner's private e-mail address as its author.** Anyone who can see a pushed repository can read it. Keep the repository private, or ask the owner about changing the authors before a first public push.
- Public downloads are in a second repository, OneArmOpen-Playtest, as releases. The tags v0.1.0, v0.2.0, v0.3.0-duel and v0.4.0-impact are taken. Never reuse a tag. Use a new one such as **v0.12.0-friends-alpha**.
- A release needs only the finished builds and the player guide, not the source.

## The rest of the USB drive

This project is in the folder **OneArmOpen-v0.12.0**. Older versions of the game were removed from the drive. Everything else on the drive is private and has nothing to do with the game. Do not open, change, delete or upload it.

## Open and build

1. Copy the project from the USB drive to the computer first. Unity is very slow on a USB stick, and this one has the FAT32 format. Copy the whole folder, with the hidden folder **.git**. Then run **git config core.filemode false** in the copy, because FAT32 does not keep file permissions. **git status** must show no changes. If it lists files that start with ._, delete those files. They come from macOS.
2. Open it with **Unity 6000.7.1f1**. Another version may change files. The first start takes several minutes and needs internet, because Unity makes the Library folder again and downloads its packages. **Git must be installed** on that computer, because one package (Unity MCP, an editor tool that is not in the game) comes from GitHub.
3. The scene is **Assets/Scenes/SampleScene.unity**. Press Play and choose **Practice vs CPU**.
4. **Windows build:** File, Build Profiles, Windows, x86_64. It works from a Mac when the module **Windows Build Support (Mono)** is installed. Zip the whole build folder, not only the .exe.
5. **Mac build:** File, Build Profiles, macOS, Apple silicon. The app is not signed. The README tells players how to open it.
6. Leave **Development Build** off for a release.
7. A build rewrites two files: ProjectSettings/ProjectSettings.asset and Assets/Settings/UniversalRenderPipelineGlobalSettings.asset. Undo that with git before you commit.
8. Both players need builds from the same commit. The network protocol is 20.

Online play uses Unity Relay through the Unity project that is linked in ProjectSettings. Builds work without signing in. To change the service itself, the owner has to be signed in to their Unity account.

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
- **Uploading, publishing and making the repository public.**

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
