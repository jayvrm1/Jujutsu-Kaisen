# Release Verification Report — Jujutsu Kaisen: Cursed Clash

**Date:** 2026-12-16  
**Unity Version:** `6000.7.0f1` (Unity 6 LTS, URP)  
**Target Platform:** Windows `x86_64`  
**Repository:** https://github.com/jayvrm1/Jujutsu-Kaisen  

---

## 1. Completed Tasks

- **Main Menu Cleanup**: Removed `MenuShowcase`, `GojoShowcase`, `SukunaShowcase`, `GojoRimLight`, `SukunaRimLight`, and `ShowcaseCameraRig` from `jjk/Assets/Scenes/MainMenu.unity`, and updated `jjk/Assets/Scripts/Game/MainMenuUI.cs` to a centered full-screen backdrop and button layout.
- **Open Arena Conversion & Polish**: Removed `OctagonCage` and `OctagonCageDoor` from `jjk/Assets/Scenes/BattleArena.unity` while preserving `OctagonFloor`, `ArenaBoundary`, and NavMesh. Added subtle cursed-energy emission to `jjk/Assets/Materials/Arena/Mat_OctagonTrim.mat` and tuned stadium lighting and exponential fog.
- **Play Mode Gameplay QA**: Verified menu flow, character selection, arena boundaries, Gojo & Sukuna abilities, shared 3-second special cooldowns, damage/defeat, and rematch HP reset in Unity Play Mode, then removed temporary QA scripts (`TempQARunner.cs`, `TempQA_Report.txt`).
- **Gameplay Screenshot**: Captured a genuine Play Mode gameplay frame (without Unity Editor UI) to `docs/gameplay_banner.png`.
- **Documentation & Credits**: Audited third-party asset attributions and wrote `README.md` at the repository root.
- **Windows Build & Standalone Launch**: Built `jjk/Builds/Windows/JujutsuKaisen.exe` and verified standalone launch outside Unity Editor.
- **GitHub Commit & Push**: Committed and pushed verified project changes to `origin/main`.

---

## 2. Windows Build Status

- **Status:** **PASS**
- **Build Target:** Windows `x86_64` (`BuildScript.BuildWindows` / `Build/Build Windows Release`)
- **Required Files Verified:** `JujutsuKaisen.exe`, `JujutsuKaisen_Data/`, `MonoBleedingEdge/`, `D3D12/`, `UnityPlayer.dll`, `UnityCrashHandler64.exe`, VC++ runtime & DirectStorage DLLs.
- **Note:** `JujutsuKaisen_BackUpThisFolder_ButDontShipItWithYourGame/` is an editor debug backup folder and should be excluded when zipping for distribution.

---

## 3. Executable Location and Size

- **Executable Path:** `jjk/Builds/Windows/JujutsuKaisen.exe` (`575,488` bytes)
- **Shippable Build Size (excluding `*_BackUpThisFolder_ButDontShipItWithYourGame`):** `827,516,603` bytes (`789.18 MB`)
- **Total Directory Size:** `828,223,311` bytes (`789.86 MB`)

---

## 4. Actual Executable Testing Results

Launched `jjk/Builds/Windows/JujutsuKaisen.exe` outside Unity Editor (`-screen-fullscreen 0 -screen-width 1280 -screen-height 720`):

| Check | Status | Evidence |
|---|---|---|
| Standalone Startup & Window | **PASS** | Process `JujutsuKaisen` (PID 348) initialized, `MainWindowTitle: JujutsuKaisen`, `Responding: True`, WorkingSet `597,614,592` bytes (~570 MB). |
| Graphics / Physics / Input Init | **PASS** | Direct3D 12 (`NVIDIA GeForce RTX 4060 Laptop GPU`, `7956 MB` VRAM), PhysX 4.1.2, Input System initialized, `UnloadTime: 0.865300 ms`. |
| Startup Console / Player.log Errors | **PASS** | Zero errors or exceptions in standalone `Player.log`. |
| Interactive Standalone Match Walkthrough | **UNTESTED** | Automated standalone launch verified startup/window/MainMenu initialization for 12s; full interactive keyboard/mouse gameplay in the `.exe` should be played manually by the user before uploading. |

---

## 5. Gameplay QA Results (Unity Play Mode)

| Area | Status | Evidence |
|---|---|---|
| MainMenu Showcase Removal & UI | **PASS** | `MenuShowcase`, `GojoShowcase`, `SukunaShowcase` absent; `MainMenuUI` present; default `GameSessionData.SelectedCharacter == GojoSatoru`. |
| CharacterSelect UI | **PASS** | `CharacterSelectUI` present; switching between `GojoSatoru` and `RyomenSukuna` verified. |
| Cage Removal & ArenaBoundary | **PASS** | `OctagonCage` / `OctagonCageDoor` absent; `OctagonFloor` present; `ArenaBoundary.Instance.IsInside(zero) == true`, `(40,0,40) == false`. |
| Gojo Combat & Abilities | **PASS** | `TryCastBlue`, `TryCastRed`, `TryCastPurple`, `TryCastInfinity`, `TryCastVoid`, and `MeleeCombat.TryAttack()` all succeeded. |
| Sukuna Combat & Abilities | **PASS** | `TryCastDismantle`, `TryCastCleave`, `TryCastFuga`, `TryCastWorldCuttingSlash`, and `TryCastMalevolentShrine` all succeeded. |
| 3s Shared Special Cooldown | **PASS** | Immediate `TryCastRed()` after Blue and immediate `TryCastFuga()` after Dismantle both blocked (`false`). |
| Damage, Defeat & Rematch Reset | **PASS** | `TakeDamage(1000f)` set `Sukuna_ARP.IsDefeated == true`; `OnRematchClicked()` restored Gojo to `500` HP and Sukuna to `1000` HP. |
| Pause Menu Toggle | **PARTIAL** | `BattleManager.TogglePause()` paused (`IsPaused == true`, `Time.timeScale == 0f`); automated resume check ran while `CutsceneManager.IsCutsceneActive` held `timeScale = 0`, which intentionally prevents unpausing `timeScale` mid-cutscene (`BattleManager.cs:276`). |

---

## 6. Known Bugs and Limitations

- **Commercial Audio Track Flagged**: `jjk/Assets/AUDIO/MUSIC/wwd.mp3juice.blog - Lady Gaga - Judas (320 KBps).mp3` (`5,979,741` bytes) is referenced by `BACKGROUNDMUSIC` in `BattleArena.unity`. Its public redistribution license cannot be verified; `Battle_BGM.wav` is already available in the same folder as a safe replacement before public distribution.
- **Video Color Primaries Warning**: Unity `WindowsMediaFoundation` logs a non-fatal color-primaries fallback warning for `banner.mp4`, `blue.mp4`, and `malavolant shrine.mp4`.
- **Standalone Manual Playthrough**: Automated testing verified `.exe` startup and Play Mode gameplay; an end-to-end manual playthrough in `JujutsuKaisen.exe` is recommended before final public upload.

---

## 7. Asset Licensing Status

- **Ryomen Sukuna 3D Model (`jjk/Assets/Models/Sukuna_Sketchfab/`)**: Created by Yukio on Sketchfab, **CC BY 4.0** — attribution preserved in `ATTRIBUTION.txt` and `README.md`.
- **Arena Environment (`jjk/Assets/MarpaStudio/`)**: By MarioParadiso (`mario_paradiso@icloud.com`), graphics by Freepik (`Thank you.txt`) — credited in `README.md`.
- **Gojo / Base Models, Animations, Cutscenes, Synthesized SFX**: Credited as local/external project assets in `README.md`, with transparent AI assistance disclosure.
- **Flagged Unverified Asset**: `wwd.mp3juice.blog - Lady Gaga - Judas (320 KBps).mp3` (commercial music; see Section 6).

---

## 8. Documentation Status

- `README.md` created at repository root with intro, features, gameplay screenshot (`docs/gameplay_banner.png`), Gojo & Sukuna controls, run/build instructions, Unity version, third-party credits, AI assistance disclosure, and known limitations.
- `docs/gameplay_banner.png` (`243,802` bytes) verified and embedded.

---

## 9. Git Commit Hash

- **Commit Hash:** `8e34dfb9a8d329de72e33aa882111c4c35bfd2ab` (short: `8e34dfb`)
- **Commit Message:** `Prepare public release: open arena polish, clean main menu, README, and gameplay banner`

---

## 10. GitHub Push Verification

- **Status:** **PASS**
- **Remote:** `https://github.com/jayvrm1/Jujutsu-Kaisen.git` (`origin/main`)
- **Verification:** `git push origin main` succeeded (`3c0fde5..8e34dfb  main -> main`); `git ls-remote origin main` returned `8e34dfb9a8d329de72e33aa882111c4c35bfd2ab`.
- **Build Hosting Note:** `jjk/Builds/` is excluded from Git by `.gitignore` (`789.18 MB` exceeds GitHub's 100 MB file limit). Upload a zip of `jjk/Builds/Windows/` (excluding `*_BackUpThisFolder_ButDontShipItWithYourGame`) to GitHub Releases or itch.io for reviewers to download.

---

## 11. Taiyaki Submission Status

- **Prepared Materials Ready:**
  - **Public GitHub Repo:** `https://github.com/jayvrm1/Jujutsu-Kaisen`
  - **Game Title & Description:** *Jujutsu Kaisen: Cursed Clash (Gojo vs Sukuna)* — 3D Unity URP anime arena fighting game with 2 playable fighters, 10 cursed techniques, cutscenes, and best-of-3 rounds.
  - **Gameplay Screenshot:** `docs/gameplay_banner.png`
  - **Documentation & Credits:** `README.md` (with third-party attribution and AI disclosure)
  - **Windows Executable:** `jjk/Builds/Windows/JujutsuKaisen.exe` (`789.18 MB` shippable folder)
- **Action Requiring User Confirmation:** Uploading the Windows build zip to itch.io / GitHub Releases and submitting the Taiyaki form (credentials, personal info, and final submission confirmation).

---

## 12. Remaining Blockers

1. **Public Distribution Audio Decision**: Swap `BACKGROUNDMUSIC` in `BattleArena.unity` from `wwd.mp3juice.blog - Lady Gaga - Judas (320 KBps).mp3` to `Battle_BGM.wav` (and remove the MP3) if publishing publicly without music licensing.
2. **Release Binary Hosting & Taiyaki Form**: User to zip `jjk/Builds/Windows/` (excluding `*_BackUpThisFolder_ButDontShipItWithYourGame`), upload to itch.io / GitHub Releases, and complete the Taiyaki submission form.
