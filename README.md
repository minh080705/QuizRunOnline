# QuizRunOnline

![Unity](https://img.shields.io/badge/Unity-2022.3-black?logo=unity)
![Photon Fusion](https://img.shields.io/badge/Photon%20Fusion-2%20(Shared%20mode)-00A3E0)
![Firebase](https://img.shields.io/badge/Firebase-Auth%20%2B%20Firestore-FFCA28?logo=firebase&logoColor=black)
![Platform](https://img.shields.io/badge/platform-Android%20%7C%20Windows-3DDC84)

**A multiplayer 3D lane runner where every obstacle asks you a question.** Race other players down a
multi-lane track, jump and slide past obstacles, and when you hit one a math or English quiz pops up: answer
correctly to get a speed boost, answer wrong and you are slowed down. Pick up coins and buffs, climb the live
leaderboard and finish on the podium.

Graduation thesis project, built with Unity 2022.3 (C#) and Photon Fusion 2.

**▶ Play it:** download [QuizRunOnline.apk](https://github.com/minh080705/QuizRunOnline/releases/download/demo-video/QuizRunOnline.apk)
from [Releases](https://github.com/minh080705/QuizRunOnline/releases/tag/demo-video) (Android — allow "Install unknown apps";
online races need an internet connection).

**🎬 Gameplay video (90 s, three players in one race — one real Android phone plus two Unity simulators):**
[QuizRunOnline-gameplay.mp4](https://github.com/minh080705/QuizRunOnline/releases/download/demo-video/QuizRunOnline-gameplay.mp4)

| Race start | Quiz on impact | Finish → podium |
|:---:|:---:|:---:|
| <a href="https://github.com/minh080705/QuizRunOnline/releases/download/demo-video/QuizRunOnline-gameplay.mp4"><img src="docs/media/demo_start.gif" width="300" alt="Three players leaving the start line"></a> | <a href="https://github.com/minh080705/QuizRunOnline/releases/download/demo-video/QuizRunOnline-gameplay.mp4"><img src="docs/media/demo_quiz.gif" width="300" alt="A math question appears after hitting an obstacle"></a> | <a href="https://github.com/minh080705/QuizRunOnline/releases/download/demo-video/QuizRunOnline-gameplay.mp4"><img src="docs/media/demo_finish.gif" width="300" alt="Crossing the finish line and the results podium"></a> |

<sub>Click any clip for the full video.</sub>

## How it plays

- **Run:** change lanes, jump and slide; the track is generated as you go and difficulty rises with race progress,
  while every row always keeps at least one reachable lane.
- **Answer:** hitting an obstacle opens a question (100 questions loaded from JSON, math or English, shuffled so
  none repeats until the pool is used up). A right answer gives a speed buff, a wrong one a slowdown.
- **Collect:** coins, a coin magnet, shields and other buffs; you have three lives.
- **Compete:** a live leaderboard during the race, a podium and a results table at the end.
- **Play online:** create or join a room, pick a character and skin, and race when everyone is ready.

Five screens: login → shop (optional) → lobby → race → results.

## Highlights

**Multiplayer (Photon Fusion 2, Shared mode)**
- One `NetworkRunner` owned by a `DontDestroyOnLoad` lobby manager survives from the lobby into the race scene.
- Each player's own character holds state authority and writes its networked state; remote players only read it
  (the remote Animator is driven by `[Networked]` counters).
- The master client owns the shared countdown (`TickTimer`), the leaderboard (`NetworkDictionary`) and the
  finish order; clients fire static events when the race starts or ends.
- Obstacles are **not** network objects: the master generates spawn *data* in a `NetworkArray`, and every client
  instantiates local obstacle objects from it near its own player — cheap on bandwidth, identical for everyone.

**Gameplay architecture**
- `SpawnPlanner` is pure static logic (no MonoBehaviour, no networking): difficulty curve, reachable-lane check
  and coin patterns, driven by a `SpawnProfile` asset, and it can be simulated without running a race.
- Scoring goes through one entry point; each source (quiz, coin, rank bonus) is a ScriptableObject rule
  (`IScoreRule<TInput>`), so a new rule is a new asset, not a new `if`.
- Buffs are abstract ScriptableObjects with stacking and expiry hooks, so a new buff is a small class plus an asset.
- Systems talk through static C# events instead of direct references; the score system has no network dependency
  and a small reporter bridges it to the leaderboard.

**Backend**
- Firebase Authentication with Google Sign-In on Android; Firestore stores the profile, coins and purchased
  characters / skins. Standalone Windows builds fall back to a local in-memory login for quick two-instance tests.

**Mobile performance**
- Object pooling for map chunks, track pieces and effects; `Update` loops kept allocation-free and checked with the
  Unity Profiler (GC Alloc).
- Found that VSync on the Medium quality level locked the game at 30 FPS on Android and fixed it to 60 FPS.

## Built with AI

Developed with **Claude (Anthropic) via Claude Code**. The repository's [CLAUDE.md](CLAUDE.md) documents the
architecture, scene flow and conventions so the AI works inside the project's structure; design decisions, review
and testing are mine.

## Getting started

1. Open the project with **Unity 2022.3.62f3**.
2. Open `AccountScene` for the real flow (login → lobby → race). `LobbyScene` can also be opened directly in the
   Editor because the auth gate is bypassed there.
3. Multiplayer needs a Photon App ID — put your own in `Assets/Photon/Fusion/Resources/PhotonAppSettings.asset`.
4. To test a race, run two instances (for example a Windows build plus the Editor) and join the same room.

## Project layout

```
Assets/Scripts/
  Core/       scene names, player context, shared UI helpers, frame-rate settings
  Backend/    Firebase auth and user profile
  Lobby/ Menu/ Shop/    lobby, account and shop screens
  Network/    Fusion rooms, players and spawners
  Spawning/   pure planning logic (SpawnPlanner, SpawnProfile)
  Race/       track and map pooling, in-race HUD
  Question/ Buff/ Items/ PlayerScore/ RaceFinish/ RaceSummary/ ...   race features
Assets/Data/  ScriptableObject assets: buffs and score rules
```

Third-party code and assets (Photon Fusion, Firebase, Google Sign-In and several asset packs) stay under their own
licenses.
