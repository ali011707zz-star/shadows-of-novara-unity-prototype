# BUILD_GUIDE — Shadows of Novara Unity (`v0.1.0`)

## Environment Inspection Result (Authoring VM)
On the cloud VM where this repository was created:
- **Installed:** `.NET SDK 10.0.115` (`8.0.134`), `Java 21`, `Android SDK` (`/opt/android-sdk`), `Gradle`, `Python 3`, `Git`, `gh` CLI.
- **Not Installed:** **Unity Editor (`6000.7.0f1`)**, **Unity CLI**, and a **Unity License (`.ulf` / credentials)**.

Because Unity's build pipeline requires a licensed Unity Editor, the APK could not be produced directly inside that VM. Everything is pre-configured for one-click local or GitHub Actions builds.

---

## Option A — Build Locally with Unity Hub (Recommended)
1. Install **Unity Hub** and **Unity 6.7 LTS (`6000.7.0f1`)** with **Android Build Support** (OpenJDK, Android SDK & NDK Tools, IL2CPP).
2. Clone this repository and add it in Unity Hub. Wait for Package Manager to resolve `Packages/manifest.json` (`glTFast 6.21.0`, `URP 17.7.0`, `Input System 6.7.0`, `Cinemachine 6.7.0`, `Splines 2.9.2`, `AI Navigation 2.0.17`).
3. In the Unity menu bar, run:
   - **`Novara > 1. Setup URP & Build Vertical Slice (150x150m)`** — creates URP mobile assets, `NovaraConfig.asset`, `PlayerAnimator.controller` (mapped to exact `player_ual1.glb` clips), wires all 40 GLB models, PBR textures, audio, and `IBMPlexSansArabic` font, and saves `Assets/_Project/Scenes/NovaraVerticalSlice.unity`.
   - **`Novara > 2. Validate Project`** — confirms zero missing scripts and valid Android config.
   - **`Novara > 4. Capture 8 Showcase Screenshots`** — writes real Unity PNG captures to `Captures/Showcase/`.
   - **`Novara > 3. Build Android APK (IL2CPP ARM64)`** — outputs `Builds/Android/ShadowsOfNovaraUnity.apk`.
4. Install via `adb install -r Builds/Android/ShadowsOfNovaraUnity.apk`.

## Option B — Automated Cloud Build via GitHub Actions (GameCI)
The workflow `.github/workflows/unity_android_build.yml` runs two jobs:
1. **`dotnet-verify`** *(already active, free, no license needed)*: runs `Novara.SimTests`, compiles all Unity C# scripts against Unity 6.7 API stubs, and checks `manifest.json` + GLB self-containment.
2. **`unity-android-build`** *(auto-activates once secrets are set)*:
   - Open GitHub repo → **Settings → Secrets and variables → Actions**.
   - Add either:
     - `UNITY_LICENSE` (contents of your personal `.ulf` license file), **OR**
     - `UNITY_EMAIL` + `UNITY_PASSWORD` (Unity ID with Personal/Pro license).
   - Re-run the workflow (`workflow_dispatch` or push) to execute Unity EditMode tests and download the compiled `ShadowsOfNovaraUnity-APK` artifact.

> **Security Note:** Never commit `.ulf`, `.alf`, `.keystore`, or credentials into the repository. All sensitive files are excluded in `.gitignore`.

## Android Build Target Settings
- **Package ID:** `com.novara.shadows.unity`
- **Product Name:** `Shadows of Novara Unity`
- **Scripting Backend:** `IL2CPP` (`ARM64` only)
- **Graphics APIs:** `Vulkan` (primary), `OpenGL ES 3` (fallback)
- **Color Space:** `Linear`
- **Min / Target SDK:** `26` / `35`
- **Orientation:** Landscape Left / Right
- **Active Input Handling:** Input System Package (New)
