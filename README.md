# Shadows of Novara — Unity Edition (`v0.1.0`)

An independent **Unity 6.7 LTS (`6000.7.0f1`) + URP `17.7.0`** Android open-world vertical slice (`150×150 m`) inspired by modern Gulf / Dubai architecture. Built to evaluate migrating **Shadows of Novara** from Godot 4.7.2 to Unity **without modifying the original Godot repository**.

- **Engine:** Unity 6.7 LTS (`6000.7.0f1`), C# only, Universal Render Pipeline (URP) Forward Mobile
- **Target Platform:** Android (`ARM64`, `IL2CPP`, `Vulkan` with `OpenGL ES 3` fallback, `minSdk 26`, `targetSdk 35`)
- **Package Identifier:** `com.novara.shadows.unity`
- **Reference Device:** Tecno Camon 20 Pro 4G (`Helio G99` / `Mali-G57 MC2`, `30 FPS` / `33.3 ms` target in `Balanced`)

Android now starts in **Balanced** quality instead of **Performance**: render scale rises from `0.72` to `0.85`, shadow distance from `36 m` to `62 m`, and main-light shadows from `512` to `1024` with two cascades. **Performance** remains available in Settings for slower devices; **Quality** remains an optional higher-cost tier.

The Unity prototype also uses a faster arcade roadster tune (`165 km/h` target with gear-multiplied wheel torque), quicker run/sprint/jump movement, touch steering that supports both directions independently, press feedback on circular controls, and eased vehicle entry/exit with sitting transition clips. Exiting is restricted to near-stop speed.

## Playable Vertical Slice (`150×150 m`)
- **Downtown (NE):** 4 distinct towers/annexes (`tower_supertall` Novara Spire 64m, `tower_twisting` 50m, `tower_crescent_dubai` 44m, `bldg_office` podium)
- **Public Plaza (NW):** Paved `hexagonal_concrete_paving` square with fountain, benches, round planters, date palms, classic lamps, flanked by `tower_marina_glass` and `bldg_glass_dome` atrium
- **Business Street (SE):** `bldg_boulevard_row`, `bldg_office`, `bldg_souk_lane`, `bldg_pastel_coast`, bus shelter, planters, bollards, stop sign
- **Residential Area (SW):** `bldg_courtyard_apt`, `bldg_riad_house`, 2× `bldg_medina_house`, marked 6-bay parking lot, elm/oak/palm trees
- **Roads:** Straight 4-lane `AlNovaraBoulevard`, N–S `MarinaAvenue`, smooth Catmull-Rom curved `CrescentLoopRoad`, 4-way signalized intersection with zebra crosswalks, beveled curbs, raised sidewalks, and rounded aprons

## Controls & UI
- **Mobile (Arabic RTL HUD):** Left dynamic Virtual Joystick, right Jump/Sprint/Enter-Exit buttons, touch-drag camera look, driving Gas/Brake/Left/Right/Handbrake/Camera mode, live Minimap, Speedometer/Gear, Clock, Cash, Wanted indicator, Settings drawer (Performance/Balanced/Quality + Day/Sunset/Night + Perf Overlay).
- **Desktop Testing (New Input System):** `WASD` / Arrows move or drive, `Shift` sprint, `Space` jump / handbrake, `E`/`F` enter or exit vehicle, `C` cycle camera mode (`Chase`/`Cockpit`/`Orbit`), hold Right Mouse Button to orbit camera.

## Verified Environment Status
- **Pure C# Simulation & Geometry Tests (`dotnet`):** `37 PASSED / 0 FAILED`
- **Full Runtime/Editor/Test C# Syntax & Type Check (`dotnet build` vs Unity 6.7 API stubs):** `0 Errors` (`11` expected `CS0649` `[SerializeField]` warnings)
- **Curated Licensed Assets:** `38 MB` total (`40` self-contained `.glb` models, `0` external URIs)
- **Unity Editor Build / APK / Real Screenshots:** Not executed on the authoring Linux VM because Unity Editor and a Unity license are not installed there. See [BUILD_GUIDE.md](BUILD_GUIDE.md) and `.github/workflows/unity_android_build.yml`.

## Documentation
- [PROJECT_ARCHITECTURE.md](PROJECT_ARCHITECTURE.md)
- [PERFORMANCE_REPORT.md](PERFORMANCE_REPORT.md)
- [BUILD_GUIDE.md](BUILD_GUIDE.md)
- [ATTRIBUTION.md](ATTRIBUTION.md)
