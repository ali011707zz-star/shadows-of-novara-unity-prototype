# Showcase Street Pass — Grand Central Blvd (branch `feat/novara-city-slice500m`)

Starting commit for rollback: **`009e718`** (`feat(option1): add 5 sculpted PBR supercars, 2 luxury mall GLBs, casual-man player, all-car drivable mode & 3-phase smooth door entry/exit`).
Everything below is one commit on top of it. `main` was not touched.

## What changed

### 1. One street, dressed as a finished place
`DressShowcaseStreet` (in `NovaraCitySliceBuilder`) reads Grand Central Blvd straight out of
`city_manifest.json` (`rs_blvd_1..4`, row width 28 m, 4 m sidewalks) and dresses the 210 m the
player and the hero car spawn on:

- street lamps every 18 m, alternating sides, each with a real light anchor (the night pool picks them up)
- date palms every 16 m, benches every 30 m, planters every 24 m, bins, hydrants
- bollards every 7 m along both curb lines
- one bus shelter
- every station is skipped inside a 12 m junction exclusion radius, so nothing spawns in the intersection

Placement math lives in `Assets/_Project/Scripts/Simulation/ShowcaseStreetPlan.cs` (pure C#, no
UnityEngine), so it is covered by the `dotnet` test suite instead of by eyeballing.

### 2. Building variety on the same street
`BuildingVarietyPlan` derives a deterministic variant per building from its `variantSeed`:
height scale (0.84–1.26), one of four facade families (glass / residential / stucco / shopfront
batches), and 0–3 rooftop mechanical units. Hand-tuned landmarks (mosque, Spire hotel, parking
decks, villas) keep their authored proportions.

### 3. Light that reads as a city
- Sun drops from 54° to 34° elevation and turns warmer (1.0, 0.93, 0.82), so buildings, palms and
  cars throw long readable shadows across the road instead of a flat midday wash.
- Ambient moves to a richer trilight set, fog is slightly thinner and warmer.
- Shadow distance: Performance 36 → 40 m, Balanced 62 → 70 m, Quality 92 → 100 m. The Performance
  tier is still the Android default and stays inside the Mali-G57 budget.

### 4. Cockpit and dashboard
- Cockpit camera eye point moved up and back (`+0.62` up, `+0.02` forward from the seat anchor,
  1.5° down) with a 0.12 m near clip while in cockpit, so the wheel and dash frame the view.
- New `VehicleDashboardDisplay` replaces the car's static dashboard atlas with a generated,
  live texture. The atlas is a fixed set of clusters frozen at `0 km/h`; the screen mesh samples
  the top strip of it (u 0.00-1.00, v 0.00-0.25), so the dash could never show real speed. The
  component finds the material named `Screens`, reads the UV rectangle that mesh actually
  samples, sizes its texture to the physical panel so the pixels are square, and draws live
  speed, `KM/H` and gear into exactly that window.
  Rasterizer: `Assets/_Project/Scripts/Simulation/DashboardScreenRaster.cs` (pure C#, 5×7 font,
  no font asset or new texture shipped).

## Verified (automatically, no Unity license needed)
- `dotnet run --project Tools/DotNetCheck/Novara.SimTests` → **117 passed / 0 failed**
  (was 37 + city-core checks; 20 new assertions cover the street plan, building variety and the
  dashboard raster: determinism, sidewalk-band containment, junction clearance, UV window mapping,
  no pixels outside the UV window).
- `dotnet build Tools/DotNetCheck/Novara.UnityCompileCheck` → **0 errors** (all runtime/editor C#
  compiles against the Unity 6.7 API stubs).

## NOT verified — be honest about this
- **No APK was built.** The repo's `unity-android-build` job still skips the Unity test and APK
  steps because no Unity license secrets exist in the repository; there are zero build artifacts
  in the repo's history. Only the free `dotnet-verify` job runs.
- **No screenshot was rendered.** Nothing here has been seen running: no cockpit view, no street
  view, no FPS or draw-call measurement. The visual result of the lighting and prop pass is
  unconfirmed until a build exists.
- The white block in the cockpit is NOT identified. It is not the dashboard screen mesh: that
  mesh samples a dark gauge strip of the atlas, not a pale tile. Raising the cockpit eye point
  changes the framing but does not prove the block is gone. A screenshot from inside the car is
  needed to find it.
