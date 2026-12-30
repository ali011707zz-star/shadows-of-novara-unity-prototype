# PROJECT_ARCHITECTURE — Shadows of Novara Unity (`v0.1.0`)

## Assembly Separation (`.asmdef`)
```mermaid
flowchart LR
  Sim["Novara.Simulation\n(noEngineReferences: true)"] --> Runtime["Novara.Runtime\n(URP, InputSystem, Cinemachine,\nSplines, AI Nav, glTFast, uGUI)"]
  Sim --> Editor["Novara.Editor\n(Scene Builder, Validator,\nAndroid APK, Showcase Capture)"]
  Runtime --> Editor
  Sim --> EditTests["Novara.Tests.EditMode"]
  Runtime --> EditTests
  Editor --> EditTests
  Sim --> PlayTests["Novara.Tests.PlayMode"]
  Runtime --> PlayTests
```

Why separate `Novara.Simulation`? All math, geometry generation, district planning, traffic signal state machines, vehicle drivetrain curves, camera collision math, quality budgets, and Arabic RTL shaping have **zero UnityEngine dependency**. They execute deterministically in `< 1 second` via `dotnet test` / CI with no Unity license.

## Folder Structure
- `Assets/_Project/Scripts/Simulation/`: `GeoTypes`, `CityLayoutData`, `RoadMeshDataBuilder`, `TrafficAndPedestrianSim`, `VehiclePhysicsMath`, `LightingAndQualityProfiles`, `ArabicTextShaper`, `CameraCollisionMath`
- `Assets/_Project/Scripts/Core/`: `GameBootstrap`, `GameState` (Unity 6.7 domain-reload-safe statics), `NovaraConfigAsset`, `AssetGroundingUtility` (bounds normalization & GPU instancing)
- `Assets/_Project/Scripts/City/`: `RoadGenerator`, `BuildingGenerator`, `CityDistrictManager`
- `Assets/_Project/Scripts/Player/`: `InputController` (New Input System only), `PlayerController`, `ThirdPersonCameraController`
- `Assets/_Project/Scripts/Vehicles/`: `VehicleController` (`Rigidbody` + 4× `WheelCollider`), `VehicleCamera`
- `Assets/_Project/Scripts/AI/`: `TrafficManager`, `PedestrianManager` (object-pooled)
- `Assets/_Project/Scripts/Lighting/`: `LightingManager` (bounded pooled street-lamp `Point` lights, Day/Sunset/Night)
- `Assets/_Project/Scripts/Performance/`: `QualitySettingsManager`, `PerformanceMonitor` (`ProfilerRecorder`)
- `Assets/_Project/Scripts/Audio/`: `AudioController`
- `Assets/_Project/Scripts/UI/`: `MobileHUD` (RTL Arabic uGUI + dynamic Virtual Joystick + Minimap + Perf Overlay)
- `Assets/_Project/Editor/`: `NovaraEditorSceneBuilder`, `ProjectValidatorAndBuild`
- `Assets/Tests/`: `EditMode/NovaraEditModeTests.cs`, `PlayMode/NovaraPlayModeTests.cs`

## Unity 6.7 LTS Compliance
- **No obsolete APIs:** uses `FindAnyObjectByType<T>()` / `FindObjectsByType<T>()` (never `FindObjectOfType` or `FindFirstObjectByType`), `Rigidbody.linearVelocity` (never `.velocity`), and New Input System (`Keyboard.current`, `Mouse.current`, `InputSystemUIInputModule`).
- **Domain Reload Off Safe:** `EditorSettings.asset` sets `Reload Scene only` (Unity 6.7 default); `GameState` resets all static events/state via `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.
- **Verified Official Packages (`Packages/manifest.json`):**
  - `com.unity.render-pipelines.universal`: `17.7.0`
  - `com.unity.inputsystem`: `6.7.0` (Editor-tied core package)
  - `com.unity.cinemachine`: `6.7.0` (Editor-tied core package)
  - `com.unity.ugui`: `2.7.0`
  - `com.unity.ai.navigation`: `2.0.17`
  - `com.unity.splines`: `2.9.2`
  - `com.unity.cloud.gltfast`: `6.21.0`
  - `com.unity.test-framework`: `1.6.0`
  - `com.unity.test-framework.performance`: `6.7.0`

## Asset Normalization
Source `.glb` assets vary wildly in authoring scale (Gridfall props are `~0.05x`, Vinish skyscrapers reach `247m`, trees have `minY = -1m`). `AssetGroundingUtility.FitHeightAndGround` and `FitFootprintHeightAndGround` scale every model to exact real-world meters and seat `bounds.min.y` flush on its road, sidewalk, or podium surface. All 40 `.glb` files are 100% self-contained (`0` external URIs).
