# Shadows of Novara — Unity Edition (`v0.1.0`)

An independent **Unity 6.7 LTS (`6000.7.0f1`) + URP `17.7.0`** Android open-world vertical slice (`150×150 m`) inspired by modern Gulf / Dubai architecture. Built to evaluate migrating **Shadows of Novara** from Godot 4.7.2 to Unity **without modifying the original Godot repository**.

- **Engine:** Unity 6.7 LTS (`6000.7.0f1`), C# only, Universal Render Pipeline (URP) Forward Mobile
- **Target Platform:** Android (`ARM64`, `IL2CPP`, `Vulkan` with `OpenGL ES 3` fallback, `minSdk 26`, `targetSdk 35`)
- **Package Identifier:** `com.novara.shadows.unity`
- **Reference Device:** Tecno Camon 20 Pro 4G (`Helio G99` / `Mali-G57 MC2`, `30 FPS` / `33.3 ms` target in `Performance`)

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

## v0.2.0 — Modular 1.2x1.2 km Living City Upgrade (`feat/novara-modular-city-v020`)
- **Expanded World (`1.2 x 1.2 km`, 6 Districts)**: Downtown Towers, Public Plaza, Business Boulevard, Residential & Parks, Marina Corniche + Golden Beach + Turquoise Arabian Sea, West Suburban Hills, and South Industrial/Port framed by an Outer Grand Ring Highway and 2 Urban Roundabouts.
- **Sector Streaming (`200m x 200m`)**: `CitySectorStreamer` dynamically activates nearby building/prop sectors around the player or active vehicle while keeping `SkylineLandmarks` visible across the horizon.
- **Visual & PBR Fixes**: Fixed PolyHaven `*_color_1k.jpg` albedo & normal wiring across asphalt, sidewalks, sandstone ground, plazas, and grass; added global `ReflectionProbe`, URP `ACES Tonemapping` + `ColorAdjustments` + subtle `Bloom`, balanced golden afternoon lighting (`15:30`), styled character outfit materials, and glossy clearcoat hero car materials + emissive brake lights.
- **Upgraded Vehicle Physics**: Tuned 5-speed automatic drivetrain (`2100 Nm` base torque with gear multiplication, `165 km/h` top speed, AWD traction, responsive handbrake drift stiffness, and highway downforce).
- **Interactive City Minimap & Living AI**: Procedurally baked `192x192` road/water/park/building minimap with rotating player heading arrow, parked vehicle marker, tap-to-set GPS waypoint + distance readout, Arabic district banner, 16 pooled AI vehicles across 3 city loops, and 24 pooled pedestrians across 6 district routes.
