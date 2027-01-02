# ATTRIBUTION & CREDITS — Shadows of Novara Unity Prototype

This prototype uses strictly free, openly licensed assets (`CC0 1.0`, `MIT`, `CC BY 4.0`, `OFL 1.1`, `CC0/CC-BY 3.0`). No paid assets or proprietary code are included. Upstream license texts are preserved in `Assets/ThirdParty/Licenses/`.

## 3D Models & Characters
- **Vinish.dev** (`https://vinish.dev/free-3d-models`) — **CC BY 4.0**
  - **Buildings (`Assets/_Project/Models/Buildings/`):** `tower_supertall.glb`, `tower_twisting.glb`, `tower_crescent_dubai.glb`, `tower_marina_glass.glb`, `bldg_glass_dome.glb`, `bldg_office.glb`, `bldg_boulevard_row.glb`, `bldg_souk_lane.glb`, `bldg_riad_house.glb`, `bldg_medina_house.glb`, `bldg_courtyard_apt.glb`, `bldg_pastel_coast.glb`, `luxury_mall_building.glb` (*Luxury Mall Building*, LOD2 optimized), `mall_front_entrance.glb` (*Grand Mall Front Entrance*, LOD2 optimized)
  - **Vehicles (`Assets/_Project/Models/Vehicles/`):** `hero_roadster.glb` (`modern-sports-roadster.glb`), `coupe_champagne.glb` (*Champagne Grand Coupe*, LOD2), `supercar_slate.glb` (*Slate Shark Supercar*, LOD2), `supercar_pearl.glb` (*Pearl Electric Supercar*, LOD2), `cabriolet_bronze.glb` (*Bronze Grand Cabriolet*, LOD2), `fastback_blue.glb` (*Steel Blue Fastback*, LOD2), `sedan-01.glb`, `suv-01.glb`, `taxi-01.glb`, `hatchback-01.glb`, `sports-car-01.glb`
  - **Trees (`Assets/_Project/Models/Trees/`):** `date_palm.glb`, `elm_tree.glb`, `oak_tree.glb`
  - **Characters / Player / Pedestrians (`Assets/_Project/Models/Characters/`):** `casual-man.glb` (Player + Pedestrian), `casual-woman.glb`, `business-man.glb`, `business-woman.glb`, `runner-woman.glb`
- **Quaternius — Universal Animation Library 1** (`https://quaternius.com`) — **CC0 1.0**
  - `Assets/_Project/Models/Characters/player_ual1.glb` (46 humanoid animation clips including `Idle_Loop`, `Walk_Loop`, `Jog_Fwd_Loop`, `Sprint_Loop`, `Jump_Start`, `Jump_Loop`, `Jump_Land`, `Driving_Loop`)
  - License copy: `Assets/ThirdParty/Licenses/Quaternius-UAL-ATTRIBUTION.md`, `Quaternius-CC0.txt`
- **Gridfall Street Props** — **MIT License**
  - `Assets/_Project/Models/Props/`: `fountain.glb`, `bench_modern.glb`, `bench_park.glb`, `lamp_street.glb`, `lamp_classic.glb`, `traffic_light.glb`, `stop_sign.glb`, `bollard.glb`, `bus_shelter.glb`, `planter_box.glb`, `planter_round.glb`, `trash_bin.glb`, `hydrant.glb`

## Textures & Skybox
- **Poly Haven** (`https://polyhaven.com`) — **CC0 1.0**
  - PBR texture sets (`Assets/_Project/Art/Textures/PBR/`): `asphalt_02`, `hexagonal_concrete_paving`, `concrete_floor_02`, `painted_plaster_wall`, `beige_wall_001`, `floor_tiles_06`, `leafy_grass`, `metal_plate`
  - HDR skybox (`Assets/_Project/Art/Skybox/sky_1k.hdr`)
  - License copy: `Assets/ThirdParty/Licenses/PolyHaven-HDRI-ATTRIBUTION.md`

## Audio & Typography
- **OpenGameArt Audio** (`Assets/_Project/Audio/`) — **CC0 / CC-BY 3.0**
  - Engine loops, starter crank, tire squeal, and footstep recordings (`boot_0..5.ogg`, `engine_start.wav`, `loop_0..5.wav`, `tire_squeal.wav`).
- **IBM Plex Sans Arabic** (`Assets/_Project/Art/Fonts/IBMPlexSansArabic-SemiBold.ttf`) — **SIL Open Font License 1.1** (`Assets/ThirdParty/Licenses/IBMPlexSansArabic-OFL.txt`).

## Procedural Textures & Open-Source Technical References
- **Procedural Architectural & Environment Textures (`Assets/_Project/Art/Textures/Procedural/`)** — **Original (MIT / Project License)**, deterministically generated via `Tools/generate_procedural_textures.py` (Python 3 + Pillow): Dubai-inspired glass curtain wall, limestone residential balconies, Gulf villa stucco/arches, retail shopfront arcades, parking deck concrete, HLOD3 haze skyline, wind-rippled desert sand, and RGBA contact shadow.
- **Open-Source Technical Inspiration (no third-party source code copied verbatim):**
  - Fake-interior window depth / lighting concepts: `Gaxil/Unity-InteriorMapping`, `knowercoder/BasicInteriorMap`, `herohiralal` URP Interior Mapping gist.
  - URP horizon sky/fog blending & mobile Forward/SRP Batcher tuning: `WeaverGames/UnityURPSkyFog`, Unity 6.7 URP Manual, `scenario-labs/skills` rendering notes.

## Port Novara Coastal Adventure Branch (`feat/adventure-coastal-laspeza-botw`)
- **`postadelmaga/laspeza`** (`https://github.com/postadelmaga/laspeza`) — **Used with author permission (shared directly with project owner)**
  - Adapted concepts and color direction for: *Breath of the Wild*-style daylight/sunset/atmosphere palette (`CoastalAtmosphereController.cs`, `CoastalSky.shader`), opaque depth-texture-free stylized coastal water (`CoastalWater.shader`), wind-swaying cel-shaded coastal vegetation (`CoastalVegetation.shader`), and warm Mediterranean recessed-window architecture (`StylizedArchitecture.shader`, `CoastalAdventureWorldBuilder.cs`).

## Engine & Packages
- **Unity 6.7 LTS (`6000.7.0f1`)** with URP `17.7.0`, Input System `6.7.0`, Cinemachine `6.7.0`, uGUI `2.7.0`, AI Navigation `2.0.17`, Splines `2.9.2`, glTFast `6.21.0`, Test Framework `1.6.0`, Performance Testing `6.7.0`.
