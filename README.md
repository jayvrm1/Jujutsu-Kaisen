# Jujutsu Kaisen (呪術廻戦)

A 3D fan-made anime arena fighting game built in Unity where you can play as either **Gojo Satoru** or **Ryomen Sukuna** in a best-of-3 cursed technique showdown.

![Gameplay Screenshot](docs/gameplay_banner.png)

## Why I Made This

I'm a big fan of Jujutsu Kaisen and wanted to build a playable 3D fight between Gojo and Sukuna instead of just watching clips. I started with basic movement and melee punches in an arena, and kept adding onto it—first Gojo's Limitless abilities, then Sukuna's boss AI and slashes, cutscenes, domain expansions, and finally menus, character select, and a round system. It's a solo fan project I put together to learn 3D combat, AI, and Unity's Universal Render Pipeline, and I had a lot of fun tuning the abilities and seeing both characters clash.

It's still an indie fan project, so there may be rough edges here and there.

## What the Game Is About

You pick either Gojo Satoru or Ryomen Sukuna and fight the other in an open stadium arena. Matches are best-of-3 rounds with a match timer, basic melee combos, and five special cursed techniques per character. Whichever fighter you don't pick is controlled by an AI that chases you, spaces its attacks, and uses its own techniques on cooldown.

## Main Features

- **Two Playable Fighters**: Play as Gojo Satoru (500 HP) or Ryomen Sukuna (1000 HP), with the other fighter controlled by AI.
- **10 Cursed Techniques (5 per character)**:
  - **Gojo**: Blue (gravitational pull), Red (repulsive blast), Hollow Purple (converging beam/explosion), Infinity (defensive shield that blocks melee hits), and Unlimited Void (Domain Expansion).
  - **Sukuna**: Dismantle (ranged slashes), Cleave (close-range heavy slash), Divine Flame / Fuga (explosive fire projectile), World Cutting Slash (telegraphed high-damage slash), and Malevolent Shrine (Domain Expansion).
- **Ability Cutscenes & Audio**: Recorded MP4 ability cutscenes and an opening match banner with background music ducking and Space/Escape skip support.
- **Fair Cooldown Pacing**: Individual cooldowns on every technique plus a shared 3-second gap between consecutive specials so neither the player nor the AI can spam ultimates back-to-back.
- **Arena Boundaries**: Invisible octagonal perimeter colliders and movement clamping keep both fighters inside the ring.
- **Full Game Loop**: Main menu, character selection, on-screen controls guide, round & match victory screens, rematch flow, pause menu, and saved audio/graphics settings.

## Controls

### Shared Controls

| Key                | Action                                           |
| ------------------ | ------------------------------------------------ |
| `WASD`             | Move                                             |
| `Mouse`            | Rotate Camera                                    |
| `Space`            | Jump                                             |
| `Left Click`       | Punch / Melee Combo                              |
| `Escape`           | Pause Menu (or Skip Cutscene during a cinematic) |
| `Space` / `Escape` | Skip Opening Banner / Cutscene                   |

### Gojo Satoru

| Key | Technique      | Cooldown |
| --- | -------------- | -------- |
| `Z` | Blue           | 6s       |
| `X` | Red            | 7s       |
| `C` | Hollow Purple  | 14s      |
| `V` | Infinity       | 12s      |
| `B` | Unlimited Void | 20s      |

### Ryomen Sukuna

| Key | Technique           | Cooldown |
| --- | ------------------- | -------- |
| `Q` | Dismantle           | 4s       |
| `E` | Cleave              | 5.5s     |
| `R` | Divine Flame / Fuga | 12s      |
| `T` | World Cutting Slash | 18s      |
| `Y` | Malevolent Shrine   | 25s      |

_(Note: After activating any special technique, there is a 3-second shared lock before you can use another special.)_

## How to Run the Game

### Play the Windows Build (Recommended)

1. Download the Windows build (`JujutsuKaisen.exe` along with its `JujutsuKaisen_Data` folder and DLLs) from the release package.
2. Extract all files into the same folder.
3. Run `JujutsuKaisen.exe`.

### Build from Source

1. Install **Unity 6 (`6000.7.0f1`)** with Windows Build Support and **Git LFS** (the repo uses LFS for `.fbx`, `.mp4`, `.wav`, and `.zip` assets).
2. Clone the repository:
   ```bash
   git clone https://github.com/jayvrm1/Jujutsu-Kaisen.git
   ```
3. Open the `jjk` folder in Unity Hub.
4. Open `Assets/Scenes/MainMenu.unity` and press Play, or build via **Build > Build Windows Release** (`Assets/Scripts/Editor/BuildScript.cs`).

## Technologies Used

- **Engine**: Unity 6 (`6000.7.0f1`) with Universal Render Pipeline (URP)
- **Language**: C#,python,html,javascript
- **Systems**: Unity `CharacterController`, `NavMeshAgent`, `VideoPlayer`, `ParticleSystem`, and Unity UI (`uGUI`)
- **Version Control**: Git + Git LFS

## Credits & Acknowledgements

This is a non-commercial fan project inspired by _Jujutsu Kaisen_ by Gege Akutami. Several third-party assets were used and are credited here:

- **Ryomen Sukuna 3D Model**: Created by **Yukio** on Sketchfab ([Ryomen Sukuna from Jujutsu Kaisen](https://sketchfab.com/3d-models/ryomen-sukuna-from-jujutsu-kaisen-8a08d381bbcf43688641928c31f7a7c9)), licensed under **CC BY 4.0** (attribution file preserved in `jjk/Assets/Models/Sukuna_Sketchfab/ATTRIBUTION.txt`).
- **Arena Environment (`MarpaStudio`)**: Arena environment assets by **MarioParadiso** (`mario_paradiso@icloud.com`), with graphics designed by Freepik (`jjk/Assets/MarpaStudio/Thank-You/Thank you.txt`).
- **Ability Cutscenes**: Recorded gameplay/ability clips integrated under `jjk/Assets/Videos/`.
- **Audio & SFX**: Synthesized ability/UI sound effects and background music tracks in `jjk/Assets/AUDIO/`.

## AI Assistance Disclosure

I used AI coding assistants (including Antigravity / Claude / Codex) during development to help write, refactor, and debug C# gameplay scripts, and Unity Editor automation. All design decisions, scene assembly, video recordings, asset integration, and playtesting were directed and verified by me.
