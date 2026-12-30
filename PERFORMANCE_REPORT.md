# PERFORMANCE_REPORT — Shadows of Novara Unity (`v0.1.0`)

## Honest Measurement Status
- **Android Device Runtime Profiling (`Tecno Camon 20 Pro 4G` — Helio G99 / Mali-G57 MC2):** **NOT EXECUTED YET.**
  Unity Editor and a Unity license are not available in this cloud environment, so no APK was compiled and no device FPS, frame time, draw call, or thermal measurements exist yet. Do not treat target budgets below as measured runtime results.
- **What WAS Measured Automatically (`dotnet` on Linux):**
  - Pure C# simulation test suite (`Tools/DotNetCheck/Novara.SimTests`): **`37 PASSED / 0 FAILED`**
  - Full Runtime/Editor/Test C# syntax & type verification vs Unity 6.7 API stubs: **`0 Errors`** (`11` expected `CS0649` warnings on Unity `[SerializeField]` Inspector fields)
  - Curated asset footprint (`Assets/_Project`): **`38 MB`** (`40` self-contained `.glb` files, `0` external URIs)
  - Generated road network mesh budget (`RoadMeshDataBuilder` for entire `150×150 m` vertical slice):
    - Asphalt deck + intersection aprons: **`432` triangles**
    - Beveled curbs + raised sidewalks: **`1,264` triangles**
    - Lane dividers + edge stripes + zebra crosswalks: **`920` triangles**
    - **Total road network geometry:** **`2,616` triangles**

## Designed Android Quality Tiers (`Helio G99` / `Mali-G57 MC2` Target)

| Tier | Render Scale | Shadow Distance | Cascades | Shadow Res | Max Point Lights | AI Cars | Pedestrians | Bloom | Target FPS |
|---|---:|---:|---:|---:|---:|---:|---:|---|---:|
| **Performance** *(Android default)* | `0.72` | `36 m` | `1` | `512` | `2` | `3` | `5` | Off | `30` (`33.3 ms`) |
| **Balanced** | `0.85` | `62 m` | `2` | `1024` | `4` | `4` | `8` | On | `30` |
| **Quality** | `1.00` | `92 m` | `2` | `2048` | `6` | `5` | `10` | On | `30` |

## Mobile Optimizations Baked Into Code
- **SRP Batcher enabled** on all 3 URP assets (`URP_Performance`, `URP_Balanced`, `URP_Quality`).
- **GPU Instancing enabled** on all procedurally created and imported materials.
- **Shadow trimming:** Only the single largest mesh per building, prop, and vehicle casts shadows; road/sidewalk/marking decks have shadow casting off.
- **Bounded Night Street-Light Pool:** Max `2/4/6` shadowless `Point` lights dynamically assigned to the nearest lamp anchors (`4 Hz` refresh, zero per-frame allocations).
- **Controlled Night Window Emission:** Capped at `0.42` to avoid blown-out white Bloom blocks on mobile GPUs.
- **Object Pooling:** Pre-allocated pools for `5` low-poly AI vehicles (`2` meshes each) and `10` pedestrians.
- **Built-in Live Telemetry (`PerformanceMonitor`):** Reports FPS, Frame Time (ms), Draw Calls, Batches, Triangles, Allocated Memory (MB), Active Lights, and AI Counts via `Unity.Profiling.ProfilerRecorder` on Android.

## Next Step to Measure Real FPS
Once opened/built with Unity `6000.7.0f1` and installed on **Tecno Camon 20 Pro 4G**:
1. Run `Performance` mode (`0.72` scale), record `FPS / Frame Time / DC / Batches / Tris / RAM` after 2 minutes of driving and walking.
2. Repeat on `Balanced`, check night scene under street lamps, and adjust hero roadster material batching if `DC` exceeds mobile headroom (`hero_roadster.glb` currently has `45` source materials!).
