using System;
using System.Collections.Generic;

namespace Novara.Simulation
{
    public sealed class RoadDefinition
    {
        public string Name { get; }
        public RoadClass RoadClass { get; }
        public float Width { get; }
        public float SidewalkWidth { get; }
        public float SurfaceY { get; }
        public bool IsClosedLoop { get; }
        public IReadOnlyList<Vec2> ControlPoints { get; }

        public RoadDefinition(string name, RoadClass roadClass, float width, float sidewalkWidth,
            float surfaceY, bool isClosedLoop, IReadOnlyList<Vec2> controlPoints)
        {
            Name = name;
            RoadClass = roadClass;
            Width = width;
            SidewalkWidth = sidewalkWidth;
            SurfaceY = surfaceY;
            IsClosedLoop = isClosedLoop;
            ControlPoints = controlPoints;
        }
    }

    public sealed class BuildingPlacement
    {
        public string Id { get; }
        public DistrictId District { get; }
        public BuildingArchetype Archetype { get; }
        public string ModelFileName { get; }
        public Vec3 Position { get; }
        public float RotationYDeg { get; }
        public float TargetWidth { get; }
        public float TargetDepth { get; }
        public float TargetHeight { get; }
        public bool HasPodium { get; }
        public bool HasRooftopEquipment { get; }
        public bool IsHeroLandmark { get; }
        public ColorRGB AccentTint { get; }

        public RectXZ FootprintXZ
        {
            get
            {
                bool swapped = MathF.Abs(MathF.Sin(RotationYDeg * MathF.PI / 180f)) > 0.707f;
                return new RectXZ(
                    Position.X,
                    Position.Z,
                    swapped ? TargetDepth : TargetWidth,
                    swapped ? TargetWidth : TargetDepth);
            }
        }

        public BuildingPlacement(string id, DistrictId district, BuildingArchetype archetype,
            string modelFileName, Vec3 position, float rotationYDeg,
            float targetWidth, float targetDepth, float targetHeight,
            bool hasPodium, bool hasRooftopEquipment, bool isHeroLandmark, ColorRGB accentTint)
        {
            Id = id;
            District = district;
            Archetype = archetype;
            ModelFileName = modelFileName;
            Position = position;
            RotationYDeg = rotationYDeg;
            TargetWidth = targetWidth;
            TargetDepth = targetDepth;
            TargetHeight = targetHeight;
            HasPodium = hasPodium;
            HasRooftopEquipment = hasRooftopEquipment;
            IsHeroLandmark = isHeroLandmark;
            AccentTint = accentTint;
        }
    }

    public sealed class PropPlacement
    {
        public PropKind Kind { get; }
        public string ModelFileName { get; }
        public Vec3 Position { get; }
        public float RotationYDeg { get; }
        public float TargetHeight { get; }
        public bool EmitsNightLight { get; }

        public PropPlacement(PropKind kind, string modelFileName, Vec3 position,
            float rotationYDeg, float targetHeight, bool emitsNightLight = false)
        {
            Kind = kind;
            ModelFileName = modelFileName;
            Position = position;
            RotationYDeg = rotationYDeg;
            TargetHeight = targetHeight;
            EmitsNightLight = emitsNightLight;
        }
    }

    public sealed class ShowcaseCameraPose
    {
        public string Id { get; }
        public string LabelAr { get; }
        public Vec3 Position { get; }
        public Vec3 LookAt { get; }
        public TimeOfDayPreset SuggestedTime { get; }

        public ShowcaseCameraPose(string id, string labelAr, Vec3 position, Vec3 lookAt, TimeOfDayPreset suggestedTime)
        {
            Id = id;
            LabelAr = labelAr;
            Position = position;
            LookAt = lookAt;
            SuggestedTime = suggestedTime;
        }
    }

    public sealed class CityLayoutData
    {
        public const float WorldHalfExtent = 75f; // 150x150m vertical slice
        public const float CurbHeight = 0.15f;
        public const float MainBoulevardWidth = 12f;
        public const float CrossAvenueWidth = 10f;
        public const float LoopWidth = 9f;

        public IReadOnlyList<RoadDefinition> Roads { get; }
        public IReadOnlyList<BuildingPlacement> Buildings { get; }
        public IReadOnlyList<PropPlacement> Props { get; }
        public IReadOnlyList<Vec2> IntersectionCenters { get; }
        public IReadOnlyList<Vec2> ParkingBays { get; }
        public IReadOnlyList<Vec2> PlazaBoundsCorners { get; }
        public IReadOnlyList<ShowcaseCameraPose> ShowcaseCameras { get; }
        public RectXZ PlazaRect { get; }
        public RectXZ ResidentialParkingRect { get; }
        public Vec3 PlayerSpawn { get; }
        public float PlayerSpawnYawDeg { get; }
        public Vec3 HeroVehicleSpawn { get; }
        public float HeroVehicleYawDeg { get; }

        public CityLayoutData()
        {
            var roads = new List<RoadDefinition>
            {
                // Straight 4-lane Dubai-inspired boulevard E-W (Z = 0)
                new RoadDefinition(
                    "AlNovaraBoulevard",
                    RoadClass.Arterial,
                    MainBoulevardWidth,
                    3.2f,
                    0.025f,
                    false,
                    new[] { new Vec2(-70f, 0f), new Vec2(0f, 0f), new Vec2(70f, 0f) }),

                // Central N-S Avenue creating a 4-way signalized intersection at (0, 0)
                new RoadDefinition(
                    "MarinaAvenue",
                    RoadClass.Avenue,
                    CrossAvenueWidth,
                    3.0f,
                    0.022f,
                    false,
                    new[] { new Vec2(0f, -54f), new Vec2(0f, 0f), new Vec2(0f, 54f) }),

                // Smooth closed stadium/rounded-rectangle loop around all 4 districts
                new RoadDefinition(
                    "CrescentLoopRoad",
                    RoadClass.CurvedLoop,
                    LoopWidth,
                    2.6f,
                    0.020f,
                    true,
                    BuildRoundedLoopControlPoints(54f, 50f, 18f, 6))
            };
            Roads = roads;

            IntersectionCenters = new[]
            {
                new Vec2(0f, 0f),
                new Vec2(0f, 50f),
                new Vec2(0f, -50f),
                new Vec2(54f, 0f),
                new Vec2(-54f, 0f)
            };

            // Central walkable Public Plaza in NW quadrant (X: -39..-11, Z: 11..35)
            PlazaRect = new RectXZ(-25f, 23f, 28f, 24f);
            PlazaBoundsCorners = new[]
            {
                new Vec2(PlazaRect.MinX, PlazaRect.MinZ),
                new Vec2(PlazaRect.MaxX, PlazaRect.MinZ),
                new Vec2(PlazaRect.MaxX, PlazaRect.MaxZ),
                new Vec2(PlazaRect.MinX, PlazaRect.MaxZ)
            };

            // Residential parking bays in SW quadrant
            ResidentialParkingRect = new RectXZ(-19f, -15.5f, 18f, 6.5f);
            var bays = new List<Vec2>();
            for (int i = 0; i < 6; i++)
            {
                bays.Add(new Vec2(-26.5f + i * 3.0f, -15.5f));
            }
            ParkingBays = bays;

            // Player spawns on north sidewalk facing the hero convertible roadster & downtown towers
            PlayerSpawn = new Vec3(-14f, 0.16f, 8.0f);
            PlayerSpawnYawDeg = 105f;
            HeroVehicleSpawn = new Vec3(-10f, 0.06f, 3.0f);
            HeroVehicleYawDeg = 90f; // Facing East (+X) down Al-Novara Boulevard

            Buildings = BuildBuildings();
            Props = BuildProps();
            ShowcaseCameras = BuildShowcaseCameras();
        }

        public static List<Vec2> BuildRoundedLoopControlPoints(float halfX, float halfZ, float radius, int arcSteps)
        {
            var pts = new List<Vec2>();
            float r = Math.Clamp(radius, 4f, MathF.Min(halfX, halfZ) - 2f);
            // 4 corner centers in CCW order starting at NE
            var corners = new (float cx, float cz, float startAngle)[]
            {
                ( halfX - r,  halfZ - r, 0f),
                (-halfX + r,  halfZ - r, MathF.PI * 0.5f),
                (-halfX + r, -halfZ + r, MathF.PI),
                ( halfX - r, -halfZ + r, MathF.PI * 1.5f)
            };

            for (int c = 0; c < 4; c++)
            {
                var (cx, cz, startA) = corners[c];
                for (int s = 0; s <= arcSteps; s++)
                {
                    float a = startA + (MathF.PI * 0.5f) * (s / (float)arcSteps);
                    pts.Add(new Vec2(cx + MathF.Cos(a) * r, cz + MathF.Sin(a) * r));
                }
            }
            return pts;
        }

        public bool IsPointOnAnyRoad(float x, float z, float extraMargin = 0f)
        {
            // Straight Al-Novara Boulevard (Z=0, X:-70..70)
            if (MathF.Abs(x) <= 70f + extraMargin && MathF.Abs(z) <= MainBoulevardWidth * 0.5f + extraMargin)
                return true;

            // Straight Marina Avenue (X=0, Z:-54..54)
            if (MathF.Abs(z) <= 54f + extraMargin && MathF.Abs(x) <= CrossAvenueWidth * 0.5f + extraMargin)
                return true;

            // Rounded loop approximate signed distance to stadium boundary
            float hx = 54f;
            float hz = 50f;
            float r = 18f;
            float qx = MathF.Max(MathF.Abs(x) - (hx - r), 0f);
            float qz = MathF.Max(MathF.Abs(z) - (hz - r), 0f);
            float distOutside = MathF.Sqrt(qx * qx + qz * qz) - r;
            float distInside = MathF.Min(MathF.Max(MathF.Abs(x) - (hx - r), MathF.Abs(z) - (hz - r)), 0f) - r;
            float sdf = (qx > 0f && qz > 0f) ? distOutside : MathF.Max(MathF.Abs(x) - hx, MathF.Abs(z) - hz);
            if (MathF.Abs(x) > hx - r && MathF.Abs(z) > hz - r)
                sdf = distOutside;
            else
                sdf = MathF.Max(MathF.Abs(x) - hx, MathF.Abs(z) - hz);
            _ = distInside;
            return MathF.Abs(sdf) <= LoopWidth * 0.5f + extraMargin;
        }

        public bool IsPointInIntersection(float x, float z, float radius)
        {
            float r2 = radius * radius;
            for (int i = 0; i < IntersectionCenters.Count; i++)
            {
                Vec2 c = IntersectionCenters[i];
                float dx = x - c.X;
                float dz = z - c.Y;
                if (dx * dx + dz * dz <= r2)
                    return true;
            }
            return false;
        }

        private static List<BuildingPlacement> BuildBuildings()
        {
            var list = new List<BuildingPlacement>
            {
                // === DOWNTOWN (NE Quadrant: X +11..+47, Z +11..+43) — 5 varied iconic towers/structures ===
                new BuildingPlacement(
                    "DT_NovaraSpire", DistrictId.Downtown, BuildingArchetype.SupertallSpire,
                    "tower_supertall.glb", new Vec3(20f, 0f, 22f), 0f,
                    15f, 15f, 64f, true, true, true, new ColorRGB(0.84f, 0.91f, 0.98f)),

                new BuildingPlacement(
                    "DT_HelixTower", DistrictId.Downtown, BuildingArchetype.TwistingTower,
                    "tower_twisting.glb", new Vec3(38f, 0f, 21f), 45f,
                    12f, 12f, 50f, true, true, true, new ColorRGB(0.78f, 0.88f, 0.96f)),

                new BuildingPlacement(
                    "DT_CrescentTower", DistrictId.Downtown, BuildingArchetype.CrescentTower,
                    "tower_crescent_dubai.glb", new Vec3(22f, 0f, 38f), 180f,
                    16f, 10f, 44f, true, true, true, new ColorRGB(0.86f, 0.84f, 0.78f)),

                new BuildingPlacement(
                    "DT_ExecutiveAnnex", DistrictId.Downtown, BuildingArchetype.CommercialOffice,
                    "bldg_office.glb", new Vec3(39f, 0f, 36f), 270f,
                    14f, 10f, 15f, false, true, false, new ColorRGB(0.88f, 0.86f, 0.82f)),

                // === PUBLIC PLAZA FRAMING (NW Quadrant: north/west of plaza X -46..-11, Z +11..+43) ===
                new BuildingPlacement(
                    "PZ_MarinaGlassTower", DistrictId.PublicPlaza, BuildingArchetype.MarinaGlassTower,
                    "tower_marina_glass.glb", new Vec3(-40f, 0f, 36f), 0f,
                    12f, 12f, 46f, true, true, true, new ColorRGB(0.76f, 0.89f, 0.97f)),

                new BuildingPlacement(
                    "PZ_NovaraAtrium", DistrictId.PublicPlaza, BuildingArchetype.GlassDomeAtrium,
                    "bldg_glass_dome.glb", new Vec3(-21f, 0f, 39.5f), 0f,
                    18f, 10f, 14f, false, true, true, new ColorRGB(0.87f, 0.92f, 0.95f)),

                // === BUSINESS STREET (SE Quadrant: X +11..+46, Z -42..-11) ===
                new BuildingPlacement(
                    "BS_BoulevardArcade", DistrictId.BusinessStreet, BuildingArchetype.BoulevardRow,
                    "bldg_boulevard_row.glb", new Vec3(20f, 0f, -17f), 0f,
                    16f, 10f, 18f, false, true, false, new ColorRGB(0.92f, 0.87f, 0.78f)),

                new BuildingPlacement(
                    "BS_TradeOffice", DistrictId.BusinessStreet, BuildingArchetype.CommercialOffice,
                    "bldg_office.glb", new Vec3(38f, 0f, -17f), 0f,
                    16f, 10f, 17f, false, true, false, new ColorRGB(0.84f, 0.87f, 0.90f)),

                new BuildingPlacement(
                    "BS_SoukGallery", DistrictId.BusinessStreet, BuildingArchetype.SoukColonnade,
                    "bldg_souk_lane.glb", new Vec3(20f, 0f, -34f), 90f,
                    14f, 11f, 11f, false, true, false, new ColorRGB(0.93f, 0.84f, 0.70f)),

                new BuildingPlacement(
                    "BS_CornerSuites", DistrictId.BusinessStreet, BuildingArchetype.CoastalPastelBlock,
                    "bldg_pastel_coast.glb", new Vec3(37f, 0f, -33f), 180f,
                    14f, 10f, 14f, false, true, false, new ColorRGB(0.90f, 0.86f, 0.80f)),

                // === RESIDENTIAL AREA (SW Quadrant: X -46..-11, Z -42..-21, behind parking lot) ===
                new BuildingPlacement(
                    "RS_CourtyardApts", DistrictId.Residential, BuildingArchetype.CourtyardApartment,
                    "bldg_courtyard_apt.glb", new Vec3(-21f, 0f, -27f), 0f,
                    18f, 9.5f, 15f, false, true, false, new ColorRGB(0.91f, 0.86f, 0.79f)),

                new BuildingPlacement(
                    "RS_RiadVillaWest", DistrictId.Residential, BuildingArchetype.RiadResidence,
                    "bldg_riad_house.glb", new Vec3(-39f, 0f, -21f), 90f,
                    12f, 11f, 9.5f, false, true, false, new ColorRGB(0.94f, 0.89f, 0.80f)),

                new BuildingPlacement(
                    "RS_MedinaTownhouseA", DistrictId.Residential, BuildingArchetype.MedinaVilla,
                    "bldg_medina_house.glb", new Vec3(-38f, 0f, -35f), 0f,
                    10f, 10f, 10f, false, false, false, new ColorRGB(0.90f, 0.83f, 0.73f)),

                new BuildingPlacement(
                    "RS_MedinaTownhouseB", DistrictId.Residential, BuildingArchetype.MedinaVilla,
                    "bldg_medina_house.glb", new Vec3(-19f, 0f, -38f), 180f,
                    10f, 8.5f, 11f, false, false, false, new ColorRGB(0.87f, 0.82f, 0.75f))
            };
            return list;
        }

        private static List<PropPlacement> BuildProps()
        {
            var p = new List<PropPlacement>();

            // === Public Plaza Centerpiece (NW: center -25, 23) ===
            p.Add(new PropPlacement(PropKind.Fountain, "fountain.glb", new Vec3(-25f, 0.15f, 23f), 0f, 2.2f));
            // 4 benches facing fountain
            p.Add(new PropPlacement(PropKind.BenchModern, "bench_modern.glb", new Vec3(-25f, 0.15f, 18.2f), 0f, 0.55f));
            p.Add(new PropPlacement(PropKind.BenchModern, "bench_modern.glb", new Vec3(-25f, 0.15f, 27.8f), 180f, 0.55f));
            p.Add(new PropPlacement(PropKind.BenchModern, "bench_modern.glb", new Vec3(-20.2f, 0.15f, 23f), 270f, 0.55f));
            p.Add(new PropPlacement(PropKind.BenchModern, "bench_modern.glb", new Vec3(-29.8f, 0.15f, 23f), 90f, 0.55f));
            // Plaza planters + classic lamps + trash bins
            var plazaCorners = new[] { (-34f, 15f), (-16f, 15f), (-34f, 31f), (-16f, 31f) };
            foreach (var (cx, cz) in plazaCorners)
            {
                p.Add(new PropPlacement(PropKind.PlanterRound, "planter_round.glb", new Vec3(cx, 0.15f, cz), 0f, 0.9f));
                p.Add(new PropPlacement(PropKind.DatePalm, "date_palm.glb", new Vec3(cx + (cx < -25f ? -2.2f : 2.2f), 0.15f, cz), cx * 3f, 8.2f));
                p.Add(new PropPlacement(PropKind.LampClassic, "lamp_classic.glb", new Vec3(cx + (cx < -25f ? 2.6f : -2.6f), 0.15f, cz), 0f, 4.2f, true));
            }
            p.Add(new PropPlacement(PropKind.TrashBin, "trash_bin.glb", new Vec3(-19f, 0.15f, 15.5f), 0f, 1.0f));
            p.Add(new PropPlacement(PropKind.TrashBin, "trash_bin.glb", new Vec3(-31f, 0.15f, 30.5f), 180f, 1.0f));

            // === Central 4-Way Signalized Intersection (0, 0) ===
            p.Add(new PropPlacement(PropKind.TrafficLight, "traffic_light.glb", new Vec3(7.2f, 0.15f, 7.2f), 180f, 5.8f, true));
            p.Add(new PropPlacement(PropKind.TrafficLight, "traffic_light.glb", new Vec3(-7.2f, 0.15f, -7.2f), 0f, 5.8f, true));
            p.Add(new PropPlacement(PropKind.TrafficLight, "traffic_light.glb", new Vec3(-7.2f, 0.15f, 7.2f), 90f, 5.8f, true));
            p.Add(new PropPlacement(PropKind.TrafficLight, "traffic_light.glb", new Vec3(7.2f, 0.15f, -7.2f), 270f, 5.8f, true));

            // === Boulevard Street Lamps (E-W both sides, spaced every ~18m) ===
            float[] blvdX = { -42f, -24f, -11f, 11f, 24f, 42f };
            foreach (float x in blvdX)
            {
                p.Add(new PropPlacement(PropKind.LampStreet, "lamp_street.glb", new Vec3(x, 0.15f, 7.6f), 180f, 7.4f, true));
                p.Add(new PropPlacement(PropKind.LampStreet, "lamp_street.glb", new Vec3(x, 0.15f, -7.6f), 0f, 7.4f, true));
            }

            // === Marina Avenue Lamps (N-S) ===
            float[] aveZ = { -38f, -22f, 22f, 38f };
            foreach (float z in aveZ)
            {
                p.Add(new PropPlacement(PropKind.LampStreet, "lamp_street.glb", new Vec3(6.6f, 0.15f, z), 270f, 7.4f, true));
                p.Add(new PropPlacement(PropKind.LampStreet, "lamp_street.glb", new Vec3(-6.6f, 0.15f, z), 90f, 7.4f, true));
            }

            // === Business Street Details (SE sidewalk) ===
            p.Add(new PropPlacement(PropKind.BusShelter, "bus_shelter.glb", new Vec3(26f, 0.15f, -8.4f), 0f, 2.8f));
            p.Add(new PropPlacement(PropKind.PlanterBox, "planter_box.glb", new Vec3(14f, 0.15f, -9.2f), 0f, 0.85f));
            p.Add(new PropPlacement(PropKind.PlanterBox, "planter_box.glb", new Vec3(34f, 0.15f, -9.2f), 0f, 0.85f));
            p.Add(new PropPlacement(PropKind.TrashBin, "trash_bin.glb", new Vec3(29f, 0.15f, -8.6f), 0f, 1.0f));
            p.Add(new PropPlacement(PropKind.Hydrant, "hydrant.glb", new Vec3(10.5f, 0.15f, -8.2f), 0f, 0.85f));
            p.Add(new PropPlacement(PropKind.StopSign, "stop_sign.glb", new Vec3(8.5f, 0.15f, -11.5f), 0f, 2.5f));

            // === Downtown Sidewalk Palms & Bollards (NE) ===
            foreach (float x in new[] { 15f, 28f, 41f })
            {
                p.Add(new PropPlacement(PropKind.DatePalm, "date_palm.glb", new Vec3(x, 0.15f, 9.2f), x * 7f, 9.0f));
                p.Add(new PropPlacement(PropKind.Bollard, "bollard.glb", new Vec3(x - 2f, 0.15f, 6.7f), 0f, 0.9f));
                p.Add(new PropPlacement(PropKind.Bollard, "bollard.glb", new Vec3(x + 2f, 0.15f, 6.7f), 0f, 0.9f));
            }

            // === Residential Trees & Benches (SW) ===
            p.Add(new PropPlacement(PropKind.ElmTree, "elm_tree.glb", new Vec3(-32f, 0.15f, -13f), 25f, 7.2f));
            p.Add(new PropPlacement(PropKind.OakTree, "oak_tree.glb", new Vec3(-45f, 0.15f, -13f), 110f, 6.8f));
            p.Add(new PropPlacement(PropKind.DatePalm, "date_palm.glb", new Vec3(-12f, 0.15f, -22f), 40f, 7.8f));
            p.Add(new PropPlacement(PropKind.ElmTree, "elm_tree.glb", new Vec3(-29f, 0.15f, -39f), 80f, 6.5f));
            p.Add(new PropPlacement(PropKind.BenchPark, "bench_park.glb", new Vec3(-32f, 0.15f, -10.5f), 0f, 0.9f));

            // === Perimeter Palm Belt (frames the 150x150m slice smoothly against horizon) ===
            for (int i = -60; i <= 60; i += 20)
            {
                p.Add(new PropPlacement(PropKind.DatePalm, "date_palm.glb", new Vec3(i, 0f, 64f), i * 5f, 10.0f));
                p.Add(new PropPlacement(PropKind.DatePalm, "date_palm.glb", new Vec3(i, 0f, -64f), i * 9f, 9.5f));
                if (MathF.Abs(i) >= 20)
                {
                    p.Add(new PropPlacement(PropKind.DatePalm, "date_palm.glb", new Vec3(66f, 0f, i), i * 4f, 10.2f));
                    p.Add(new PropPlacement(PropKind.DatePalm, "date_palm.glb", new Vec3(-66f, 0f, i), i * 6f, 9.8f));
                }
            }

            return p;
        }

        private static List<ShowcaseCameraPose> BuildShowcaseCameras()
        {
            return new List<ShowcaseCameraPose>
            {
                new ShowcaseCameraPose("01_aerial_city", "منظر جوي للمدينة", new Vec3(-52f, 48f, -58f), new Vec3(4f, 10f, 6f), TimeOfDayPreset.Day),
                new ShowcaseCameraPose("02_street_walk", "شارع نوفارا — مستوى اللاعب", new Vec3(-22f, 2.3f, 8.2f), new Vec3(18f, 5.5f, 12f), TimeOfDayPreset.Day),
                new ShowcaseCameraPose("03_downtown_towers", "أبراج وسط المدينة", new Vec3(-4f, 3.0f, -10f), new Vec3(26f, 24f, 24f), TimeOfDayPreset.Day),
                new ShowcaseCameraPose("04_public_plaza", "الساحة العامة والنافورة", new Vec3(-12f, 3.2f, 13f), new Vec3(-28f, 2.5f, 26f), TimeOfDayPreset.Day),
                new ShowcaseCameraPose("05_residential", "الحي السكني والمواقف", new Vec3(-8f, 4.0f, -8f), new Vec3(-30f, 4.5f, -28f), TimeOfDayPreset.Day),
                new ShowcaseCameraPose("06_curved_loop", "الطريق المنحني والتقاطع", new Vec3(46f, 6.5f, 44f), new Vec3(24f, 1.5f, 49f), TimeOfDayPreset.Sunset),
                new ShowcaseCameraPose("07_sunset_boulevard", "غروب الشمس على الجادة", new Vec3(-42f, 3.5f, 2.5f), new Vec3(22f, 12f, 8f), TimeOfDayPreset.Sunset),
                new ShowcaseCameraPose("08_night_city", "نوفارا ليلاً", new Vec3(-26f, 5.0f, 10f), new Vec3(22f, 14f, 20f), TimeOfDayPreset.Night)
            };
        }
    }
}
