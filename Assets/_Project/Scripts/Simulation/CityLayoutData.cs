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

        public PropPlacement(PropKind kind, string modelFileName, Vec3 position, float rotationYDeg, float targetHeight)
        {
            Kind = kind;
            ModelFileName = modelFileName;
            Position = position;
            RotationYDeg = rotationYDeg;
            TargetHeight = targetHeight;
        }
    }

    public sealed class ShowcaseCameraPose
    {
        public string FileName { get; }
        public string LabelAr { get; }
        public Vec3 Position { get; }
        public Vec3 LookTarget { get; }
        public TimeOfDayPreset TimePreset { get; }
        public string Id => FileName;
        public Vec3 LookAt => LookTarget;
        public TimeOfDayPreset SuggestedTime => TimePreset;

        public ShowcaseCameraPose(string fileName, string labelAr, Vec3 position, Vec3 lookTarget, TimeOfDayPreset timePreset)
        {
            FileName = fileName;
            LabelAr = labelAr;
            Position = position;
            LookTarget = lookTarget;
            TimePreset = timePreset;
        }
    }

    /// <summary>
    /// Deterministic 1.2 x 1.2 km (1,200m x 1,200m) modular 6-district open-world city specification.
    /// Zero UnityEngine references so all layout invariants execute in pure .NET CI tests.
    /// </summary>
    public sealed class CityLayoutData
    {
        public const float WorldHalfExtent = 600f;
        public const float SectorSize = 200f;

        public const float MainBoulevardWidth = 13.5f;
        public const float CrossAvenueWidth = 11.5f;
        public const float SecondaryAvenueWidth = 10.0f;
        public const float LoopWidth = 10.0f;
        public const float HighwayWidth = 14.0f;
        public const float RoundaboutRadius = 22.0f;
        public const float RoundaboutRoadWidth = 9.0f;
        public const float SidewalkWidth = 3.2f;
        public const float CurbHeight = 0.16f;

        public const float InnerLoopHalfX = 100f;
        public const float InnerLoopHalfZ = 100f;
        public const float InnerLoopCornerR = 24f;

        public const float OuterRingHalfX = 460f;
        public const float OuterRingHalfZ = 460f;
        public const float OuterRingCornerR = 64f;

        public const float BeachStartX = 482f;
        public const float SeaStartX = 532f;

        public IReadOnlyList<RoadDefinition> Roads { get; }
        public IReadOnlyList<Vec2> IntersectionCenters { get; }
        public IReadOnlyList<Vec2> RoundaboutCenters { get; }
        public IReadOnlyList<BuildingPlacement> Buildings { get; }
        public IReadOnlyList<PropPlacement> Props { get; }
        public IReadOnlyList<ShowcaseCameraPose> ShowcaseCameras { get; }
        public IReadOnlyList<Vec2> PlazaBoundsCorners { get; }
        public IReadOnlyList<Vec2> ParkingBays { get; }
        public IReadOnlyList<RectXZ> ParkRects { get; }
        public IReadOnlyList<Vec2[]> PedestrianSidewalkRoutes { get; }
        public RectXZ PlazaRect { get; }
        public RectXZ ResidentialParkingRect { get; }
        public RectXZ BeachRect { get; }
        public RectXZ SeaRect { get; }
        public Vec3 PlayerSpawn { get; }
        public float PlayerSpawnYawDeg { get; }
        public Vec3 HeroVehicleSpawn { get; }
        public float HeroVehicleYawDeg { get; }

        public CityLayoutData()
        {
            RoundaboutCenters = new[]
            {
                new Vec2(200f, 0f),
                new Vec2(-200f, 0f)
            };

            var innerLoopPts = BuildRoundedLoopControlPoints(InnerLoopHalfX, InnerLoopHalfZ, InnerLoopCornerR, 6);
            var outerRingPts = BuildRoundedLoopControlPoints(OuterRingHalfX, OuterRingHalfZ, OuterRingCornerR, 8);
            var eastRoundaboutPts = BuildCircleControlPoints(200f, 0f, RoundaboutRadius, 24);
            var westRoundaboutPts = BuildCircleControlPoints(-200f, 0f, RoundaboutRadius, 24);

            Roads = new List<RoadDefinition>
            {
                // Primary E-W Grand Boulevard (split cleanly around the two roundabouts via continuous segments)
                new RoadDefinition("AlNovaraBoulevard_West", RoadClass.Arterial, MainBoulevardWidth, SidewalkWidth, 0.02f, false,
                    new[] { new Vec2(-460f, 0f), new Vec2(-330f, 0f), new Vec2(-222f, 0f) }),
                new RoadDefinition("AlNovaraBoulevard_Core", RoadClass.Arterial, MainBoulevardWidth, SidewalkWidth, 0.02f, false,
                    new[] { new Vec2(-178f, 0f), new Vec2(0f, 0f), new Vec2(178f, 0f) }),
                new RoadDefinition("AlNovaraBoulevard_East", RoadClass.Arterial, MainBoulevardWidth, SidewalkWidth, 0.02f, false,
                    new[] { new Vec2(222f, 0f), new Vec2(340f, 0f), new Vec2(460f, 0f) }),

                // Primary N-S Marina Avenue
                new RoadDefinition("MarinaAvenue", RoadClass.Avenue, CrossAvenueWidth, SidewalkWidth, 0.024f, false,
                    new[] { new Vec2(0f, -460f), new Vec2(0f, -200f), new Vec2(0f, 0f), new Vec2(0f, 200f), new Vec2(0f, 460f) }),

                // Secondary E-W Avenues (North & South Districts)
                new RoadDefinition("NorthSkylineAvenue", RoadClass.Avenue, SecondaryAvenueWidth, SidewalkWidth, 0.023f, false,
                    new[] { new Vec2(-460f, 200f), new Vec2(-200f, 200f), new Vec2(0f, 200f), new Vec2(200f, 200f), new Vec2(460f, 200f) }),
                new RoadDefinition("SouthHarborAvenue", RoadClass.Avenue, SecondaryAvenueWidth, SidewalkWidth, 0.023f, false,
                    new[] { new Vec2(-460f, -200f), new Vec2(-200f, -200f), new Vec2(0f, -200f), new Vec2(200f, -200f), new Vec2(460f, -200f) }),

                // Secondary N-S Avenues (split around roundabouts at Z=0)
                new RoadDefinition("EastCommerceAve_N", RoadClass.Avenue, SecondaryAvenueWidth, SidewalkWidth, 0.025f, false,
                    new[] { new Vec2(200f, 22f), new Vec2(200f, 200f), new Vec2(200f, 460f) }),
                new RoadDefinition("EastCommerceAve_S", RoadClass.Avenue, SecondaryAvenueWidth, SidewalkWidth, 0.025f, false,
                    new[] { new Vec2(200f, -460f), new Vec2(200f, -200f), new Vec2(200f, -22f) }),
                new RoadDefinition("WestGardenAve_N", RoadClass.Avenue, SecondaryAvenueWidth, SidewalkWidth, 0.025f, false,
                    new[] { new Vec2(-200f, 22f), new Vec2(-200f, 200f), new Vec2(-200f, 460f) }),
                new RoadDefinition("WestGardenAve_S", RoadClass.Avenue, SecondaryAvenueWidth, SidewalkWidth, 0.025f, false,
                    new[] { new Vec2(-200f, -460f), new Vec2(-200f, -200f), new Vec2(-200f, -22f) }),

                // Scenic Corniche Waterfront Drive
                new RoadDefinition("CornicheDrive", RoadClass.Avenue, 11.0f, 3.6f, 0.026f, false,
                    new[] { new Vec2(360f, -456f), new Vec2(360f, -200f), new Vec2(360f, 0f), new Vec2(360f, 200f), new Vec2(360f, 456f) }),

                // Inner Crescent Downtown Loop
                new RoadDefinition("CrescentLoopRoad", RoadClass.CurvedLoop, LoopWidth, 2.8f, 0.027f, true, innerLoopPts),

                // Outer Grand Ring Highway (14m fast cruise loop circling all 6 districts)
                new RoadDefinition("NovaraGrandRingHighway", RoadClass.Highway, HighwayWidth, 2.4f, 0.021f, true, outerRingPts),

                // Two Urban Roundabouts
                new RoadDefinition("EastCommerceRoundabout", RoadClass.Roundabout, RoundaboutRoadWidth, 2.6f, 0.028f, true, eastRoundaboutPts),
                new RoadDefinition("WestGardenRoundabout", RoadClass.Roundabout, RoundaboutRoadWidth, 2.6f, 0.028f, true, westRoundaboutPts)
            };

            IntersectionCenters = new List<Vec2>
            {
                // Core central intersection & inner crescent junctions
                new Vec2(0f, 0f),
                new Vec2(0f, 100f), new Vec2(0f, -100f), new Vec2(100f, 0f), new Vec2(-100f, 0f),
                // Secondary grid intersections
                new Vec2(0f, 200f), new Vec2(0f, -200f),
                new Vec2(200f, 200f), new Vec2(200f, -200f),
                new Vec2(-200f, 200f), new Vec2(-200f, -200f),
                // Corniche junctions
                new Vec2(360f, 0f), new Vec2(360f, 200f), new Vec2(360f, -200f),
                // Outer ring interchanges
                new Vec2(0f, 460f), new Vec2(0f, -460f), new Vec2(460f, 0f), new Vec2(-460f, 0f),
                new Vec2(200f, 460f), new Vec2(200f, -460f), new Vec2(-200f, 460f), new Vec2(-200f, -460f),
                new Vec2(460f, 200f), new Vec2(460f, -200f), new Vec2(-460f, 200f), new Vec2(-460f, -200f),
                new Vec2(360f, 460f), new Vec2(360f, -460f)
            };

            // Central walkable Public Plaza in NW core (X: -62..-22, Z: 20..56)
            PlazaRect = new RectXZ(-42f, 38f, 40f, 36f);
            PlazaBoundsCorners = new[]
            {
                new Vec2(PlazaRect.MinX, PlazaRect.MinZ),
                new Vec2(PlazaRect.MaxX, PlazaRect.MinZ),
                new Vec2(PlazaRect.MaxX, PlazaRect.MaxZ),
                new Vec2(PlazaRect.MinX, PlazaRect.MaxZ)
            };

            // Residential parking bay in SW core
            ResidentialParkingRect = new RectXZ(-34f, -22f, 24f, 8.5f);
            var bays = new List<Vec2>();
            for (int i = 0; i < 6; i++)
                bays.Add(new Vec2(-43.5f + i * 3.8f, -22f));
            ParkingBays = bays;

            // Green parks across multiple districts
            ParkRects = new List<RectXZ>
            {
                new RectXZ(-55f, -55f, 34f, 26f),   // Central Residential Park
                new RectXZ(-310f, 100f, 64f, 52f),  // West Suburban Botanical Park
                new RectXZ(280f, 100f, 48f, 44f),   // Marina Bay Park
                new RectXZ(-100f, 310f, 56f, 46f)   // North Skyline Park
            };

            // East Waterfront: Golden Beach + Turquoise Arabian Sea
            BeachRect = new RectXZ(508f, 0f, 56f, 1180f);
            SeaRect = new RectXZ(695f, 0f, 330f, 1500f);

            // Player spawns on north sidewalk of Al-Novara Grand Boulevard facing the hero car & downtown skyline
            PlayerSpawn = new Vec3(-18f, 0.16f, 8.8f);
            PlayerSpawnYawDeg = 102f;
            HeroVehicleSpawn = new Vec3(-12f, 0.06f, 3.2f);
            HeroVehicleYawDeg = 90f; // Facing East (+X) down Al-Novara Grand Boulevard toward East Roundabout & Marina

            Buildings = BuildBuildings();
            Props = BuildProps();
            PedestrianSidewalkRoutes = BuildPedestrianRoutes();
            ShowcaseCameras = BuildShowcaseCameras();
        }

        public static SectorCoord WorldToSector(float x, float z)
        {
            return new SectorCoord(
                (int)MathF.Floor(x / SectorSize),
                (int)MathF.Floor(z / SectorSize));
        }

        public static DistrictId GetDistrictAt(float x, float z)
        {
            if (x >= 200f) return DistrictId.MarinaCorniche;
            if (x <= -200f) return DistrictId.SuburbanHills;
            if (z >= 200f) return DistrictId.HighwayRing;
            if (z <= -200f) return DistrictId.IndustrialPort;
            if (x >= 0f && z >= 0f) return DistrictId.Downtown;
            if (x < 0f && z >= 0f) return DistrictId.PublicPlaza;
            if (x >= 0f && z < 0f) return DistrictId.BusinessStreet;
            return DistrictId.Residential;
        }

        public static string GetDistrictArabicName(DistrictId district) => district switch
        {
            DistrictId.Downtown => "وسط المدينة — الأبراج",
            DistrictId.PublicPlaza => "الساحة العامة",
            DistrictId.BusinessStreet => "الجادة التجارية",
            DistrictId.Residential => "الحي السكني",
            DistrictId.MarinaCorniche => "الكورنيش والمارينا",
            DistrictId.SuburbanHills => "الضواحي الغربية",
            DistrictId.IndustrialPort => "حي الميناء الجنوبي",
            DistrictId.HighwayRing => "الطريق الدائري السريع",
            _ => "مدينة نوفارا"
        };

        public static List<Vec2> BuildRoundedLoopControlPoints(float halfX, float halfZ, float radius, int arcSteps)
        {
            var pts = new List<Vec2>();
            float r = Math.Clamp(radius, 4f, MathF.Min(halfX, halfZ) - 2f);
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

        public static List<Vec2> BuildCircleControlPoints(float cx, float cz, float radius, int segments)
        {
            var pts = new List<Vec2>(segments);
            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * MathF.PI * 2f;
                pts.Add(new Vec2(cx + MathF.Cos(a) * radius, cz + MathF.Sin(a) * radius));
            }
            return pts;
        }

        public static float SignedDistanceRoundedBox(float x, float z, float hx, float hz, float r)
        {
            float qx = MathF.Max(MathF.Abs(x) - (hx - r), 0f);
            float qz = MathF.Max(MathF.Abs(z) - (hz - r), 0f);
            float distOutside = MathF.Sqrt(qx * qx + qz * qz) - r;
            if (MathF.Abs(x) > hx - r && MathF.Abs(z) > hz - r)
                return distOutside;
            return MathF.Max(MathF.Abs(x) - hx, MathF.Abs(z) - hz);
        }

        public float GetLoopSignedDistance(float x, float z) =>
            SignedDistanceRoundedBox(x, z, InnerLoopHalfX, InnerLoopHalfZ, InnerLoopCornerR);

        public float GetOuterRingSignedDistance(float x, float z) =>
            SignedDistanceRoundedBox(x, z, OuterRingHalfX, OuterRingHalfZ, OuterRingCornerR);

        public bool IsPointOnAnyRoad(float x, float z, float extraMargin = 0f)
        {
            return IsPointOnRoadMatching(x, z, extraMargin, null);
        }

        public bool IsPointOnRoadMatching(float x, float z, float extraMargin, string excludeRoadName)
        {
            // E-W Main Boulevard (Z=0, X:-460..460)
            if (excludeRoadName == null || !excludeRoadName.StartsWith("AlNovaraBoulevard"))
            {
                if (MathF.Abs(x) <= OuterRingHalfX + extraMargin && MathF.Abs(z) <= MainBoulevardWidth * 0.5f + extraMargin)
                    return true;
            }
            // N-S Marina Avenue (X=0, Z:-460..460)
            if (excludeRoadName != "MarinaAvenue")
            {
                if (MathF.Abs(z) <= OuterRingHalfZ + extraMargin && MathF.Abs(x) <= CrossAvenueWidth * 0.5f + extraMargin)
                    return true;
            }
            // Secondary E-W Avenues (Z = +-200)
            if (excludeRoadName != "NorthSkylineAvenue"
                && MathF.Abs(x) <= OuterRingHalfX + extraMargin
                && MathF.Abs(z - 200f) <= SecondaryAvenueWidth * 0.5f + extraMargin)
                return true;

            if (excludeRoadName != "SouthHarborAvenue"
                && MathF.Abs(x) <= OuterRingHalfX + extraMargin
                && MathF.Abs(z + 200f) <= SecondaryAvenueWidth * 0.5f + extraMargin)
                return true;

            // Secondary N-S Avenues (X = +-200)
            if ((excludeRoadName == null || !excludeRoadName.StartsWith("EastCommerceAve"))
                && MathF.Abs(z) <= OuterRingHalfZ + extraMargin
                && MathF.Abs(x - 200f) <= SecondaryAvenueWidth * 0.5f + extraMargin)
                return true;

            if ((excludeRoadName == null || !excludeRoadName.StartsWith("WestGardenAve"))
                && MathF.Abs(z) <= OuterRingHalfZ + extraMargin
                && MathF.Abs(x + 200f) <= SecondaryAvenueWidth * 0.5f + extraMargin)
                return true;

            // Corniche Drive (X = +360)
            if (excludeRoadName != "CornicheDrive"
                && MathF.Abs(z) <= OuterRingHalfZ + extraMargin
                && MathF.Abs(x - 360f) <= 5.5f + extraMargin)
                return true;

            // Inner Crescent Loop
            if (excludeRoadName != "CrescentLoopRoad"
                && MathF.Abs(GetLoopSignedDistance(x, z)) <= LoopWidth * 0.5f + extraMargin)
                return true;

            // Outer Grand Ring Highway
            if (excludeRoadName != "NovaraGrandRingHighway"
                && MathF.Abs(GetOuterRingSignedDistance(x, z)) <= HighwayWidth * 0.5f + extraMargin)
                return true;

            // Roundabouts (entire circular zone + central island when extraMargin > 0 for building safety)
            for (int i = 0; i < RoundaboutCenters.Count; i++)
            {
                string rbName = i == 0 ? "EastCommerceRoundabout" : "WestGardenRoundabout";
                if (excludeRoadName == rbName) continue;
                float dx = x - RoundaboutCenters[i].X;
                float dz = z - RoundaboutCenters[i].Y;
                float dist = MathF.Sqrt(dx * dx + dz * dz);
                if (extraMargin >= 0.5f)
                {
                    if (dist <= RoundaboutRadius + RoundaboutRoadWidth * 0.5f + extraMargin)
                        return true;
                }
                else
                {
                    if (MathF.Abs(dist - RoundaboutRadius) <= RoundaboutRoadWidth * 0.5f + extraMargin)
                        return true;
                }
            }

            return false;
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
            for (int i = 0; i < RoundaboutCenters.Count; i++)
            {
                Vec2 c = RoundaboutCenters[i];
                float dx = x - c.X;
                float dz = z - c.Y;
                float rr = RoundaboutRadius + 6.5f;
                if (dx * dx + dz * dz <= rr * rr)
                    return true;
            }
            return false;
        }

        private List<BuildingPlacement> BuildBuildings()
        {
            var list = new List<BuildingPlacement>();

            // === 1. HERO CORE LANDMARKS (Central Downtown, Plaza, Business, Residential inside Inner Loop) ===
            void TryAdd(BuildingPlacement bp)
            {
                var fp = bp.FootprintXZ;
                if (MathF.Abs(fp.MinX) > WorldHalfExtent - 20f || MathF.Abs(fp.MaxX) > WorldHalfExtent - 20f
                    || MathF.Abs(fp.MinZ) > WorldHalfExtent - 20f || MathF.Abs(fp.MaxZ) > WorldHalfExtent - 20f)
                    return;
                if (fp.MaxX > BeachStartX - 24f)
                    return;
                // Keep buildings clearly outside the beach, plaza, parking lot, and parks
                if (fp.Overlaps(PlazaRect, 2.5f) || fp.Overlaps(ResidentialParkingRect, 2.5f))
                    return;
                for (int p = 0; p < ParkRects.Count; p++)
                    if (fp.Overlaps(ParkRects[p], 2.5f)) return;

                // Ensure center and all 4 footprint corners are clear of all roads + sidewalks
                float roadClear = 4.2f;
                if (IsPointOnAnyRoad(bp.Position.X, bp.Position.Z, roadClear)) return;
                if (IsPointOnAnyRoad(fp.MinX, fp.MinZ, roadClear) || IsPointOnAnyRoad(fp.MaxX, fp.MinZ, roadClear)
                    || IsPointOnAnyRoad(fp.MinX, fp.MaxZ, roadClear) || IsPointOnAnyRoad(fp.MaxX, fp.MaxZ, roadClear))
                    return;
                // Midpoints of edges too (catches narrow roads passing across wide footprints)
                if (IsPointOnAnyRoad(fp.CenterX, fp.MinZ, roadClear) || IsPointOnAnyRoad(fp.CenterX, fp.MaxZ, roadClear)
                    || IsPointOnAnyRoad(fp.MinX, fp.CenterZ, roadClear) || IsPointOnAnyRoad(fp.MaxX, fp.CenterZ, roadClear))
                    return;

                for (int i = 0; i < list.Count; i++)
                {
                    if (fp.Overlaps(list[i].FootprintXZ, 2.2f))
                        return;
                }
                list.Add(bp);
            }

            // Iconic Downtown Core Skyscrapers (NE Core: X +18..+82, Z +18..+82)
            TryAdd(new BuildingPlacement("DT_NovaraSpire", DistrictId.Downtown, BuildingArchetype.SupertallSpire,
                "tower_supertall.glb", new Vec3(26f, 0f, 26f), 0f, 18f, 18f, 88f, true, true, true, new ColorRGB(0.84f, 0.91f, 0.98f)));
            TryAdd(new BuildingPlacement("DT_HelixTower", DistrictId.Downtown, BuildingArchetype.TwistingTower,
                "tower_twisting.glb", new Vec3(58f, 0f, 28f), 45f, 16f, 16f, 68f, true, true, true, new ColorRGB(0.78f, 0.88f, 0.96f)));
            TryAdd(new BuildingPlacement("DT_CrescentTower", DistrictId.Downtown, BuildingArchetype.CrescentTower,
                "tower_crescent_dubai.glb", new Vec3(28f, 0f, 62f), 180f, 19f, 13f, 58f, true, true, true, new ColorRGB(0.88f, 0.85f, 0.78f)));
            TryAdd(new BuildingPlacement("DT_MarinaGlassCentral", DistrictId.Downtown, BuildingArchetype.MarinaGlassTower,
                "tower_marina_glass.glb", new Vec3(62f, 0f, 64f), 90f, 16f, 16f, 54f, true, true, true, new ColorRGB(0.76f, 0.89f, 0.97f)));

            // Public Plaza Cultural Framing (NW Core)
            TryAdd(new BuildingPlacement("PZ_NovaraAtrium", DistrictId.PublicPlaza, BuildingArchetype.GlassDomeAtrium,
                "bldg_glass_dome.glb", new Vec3(-42f, 0f, 70f), 0f, 24f, 14f, 18f, false, true, true, new ColorRGB(0.88f, 0.92f, 0.96f)));
            TryAdd(new BuildingPlacement("PZ_WestLandmarkTower", DistrictId.PublicPlaza, BuildingArchetype.MarinaGlassTower,
                "tower_marina_glass.glb", new Vec3(-74f, 0f, 38f), 90f, 15f, 15f, 50f, true, true, true, new ColorRGB(0.78f, 0.90f, 0.98f)));

            // Business Street Core (SE Core)
            TryAdd(new BuildingPlacement("BS_BoulevardArcade", DistrictId.BusinessStreet, BuildingArchetype.BoulevardRow,
                "bldg_boulevard_row.glb", new Vec3(28f, 0f, -24f), 0f, 20f, 13f, 22f, false, true, false, new ColorRGB(0.92f, 0.87f, 0.78f)));
            TryAdd(new BuildingPlacement("BS_TradeOffice", DistrictId.BusinessStreet, BuildingArchetype.CommercialOffice,
                "bldg_office.glb", new Vec3(62f, 0f, -26f), 0f, 18f, 13f, 26f, true, true, false, new ColorRGB(0.84f, 0.87f, 0.90f)));
            TryAdd(new BuildingPlacement("BS_SoukGallery", DistrictId.BusinessStreet, BuildingArchetype.SoukColonnade,
                "bldg_souk_lane.glb", new Vec3(28f, 0f, -62f), 90f, 18f, 13f, 14f, false, true, false, new ColorRGB(0.93f, 0.84f, 0.70f)));
            TryAdd(new BuildingPlacement("BS_CornerSuites", DistrictId.BusinessStreet, BuildingArchetype.CoastalPastelBlock,
                "bldg_pastel_coast.glb", new Vec3(62f, 0f, -62f), 180f, 16f, 13f, 18f, false, true, false, new ColorRGB(0.90f, 0.86f, 0.80f)));

            // Residential Core (SW Core)
            TryAdd(new BuildingPlacement("RS_CourtyardApts", DistrictId.Residential, BuildingArchetype.CourtyardApartment,
                "bldg_courtyard_apt.glb", new Vec3(-24f, 0f, -48f), 0f, 20f, 12f, 16f, false, true, false, new ColorRGB(0.91f, 0.86f, 0.79f)));
            TryAdd(new BuildingPlacement("RS_RiadVillaWest", DistrictId.Residential, BuildingArchetype.RiadResidence,
                "bldg_riad_house.glb", new Vec3(-76f, 0f, -26f), 90f, 14f, 13f, 11f, false, true, false, new ColorRGB(0.94f, 0.89f, 0.80f)));
            TryAdd(new BuildingPlacement("RS_MedinaTownhouseA", DistrictId.Residential, BuildingArchetype.MedinaVilla,
                "bldg_medina_house.glb", new Vec3(-24f, 0f, -76f), 0f, 14f, 12f, 10f, false, false, false, new ColorRGB(0.92f, 0.86f, 0.76f)));
            TryAdd(new BuildingPlacement("RS_MedinaTownhouseB", DistrictId.Residential, BuildingArchetype.MedinaVilla,
                "bldg_medina_house.glb", new Vec3(-74f, 0f, -76f), 270f, 14f, 12f, 10f, false, false, false, new ColorRGB(0.95f, 0.90f, 0.82f)));

            // === 2. MODULAR 6-DISTRICT CITY BLOCKS (1.2 x 1.2 km grid, deterministic & GPU-instanced) ===
            var palettes = new Dictionary<DistrictId, (BuildingArchetype arch, string file, float minH, float maxH, float w, float d, bool podium, bool landmark)[]>
            {
                [DistrictId.Downtown] = new[]
                {
                    (BuildingArchetype.SupertallSpire, "tower_supertall.glb", 56f, 82f, 18f, 18f, true, true),
                    (BuildingArchetype.TwistingTower, "tower_twisting.glb", 48f, 70f, 16f, 16f, true, true),
                    (BuildingArchetype.CrescentTower, "tower_crescent_dubai.glb", 40f, 58f, 18f, 13f, true, true),
                    (BuildingArchetype.MarinaGlassTower, "tower_marina_glass.glb", 38f, 56f, 16f, 16f, true, true),
                    (BuildingArchetype.CommercialOffice, "bldg_office.glb", 20f, 32f, 18f, 14f, false, false)
                },
                [DistrictId.PublicPlaza] = new[]
                {
                    (BuildingArchetype.GlassDomeAtrium, "bldg_glass_dome.glb", 16f, 24f, 22f, 15f, false, true),
                    (BuildingArchetype.MarinaGlassTower, "tower_marina_glass.glb", 34f, 48f, 16f, 16f, true, true),
                    (BuildingArchetype.BoulevardRow, "bldg_boulevard_row.glb", 16f, 24f, 20f, 13f, false, false),
                    (BuildingArchetype.CommercialOffice, "bldg_office.glb", 18f, 28f, 18f, 13f, false, false)
                },
                [DistrictId.BusinessStreet] = new[]
                {
                    (BuildingArchetype.BoulevardRow, "bldg_boulevard_row.glb", 16f, 26f, 20f, 13f, false, false),
                    (BuildingArchetype.CommercialOffice, "bldg_office.glb", 18f, 30f, 18f, 14f, true, false),
                    (BuildingArchetype.SoukColonnade, "bldg_souk_lane.glb", 12f, 17f, 18f, 14f, false, false),
                    (BuildingArchetype.CoastalPastelBlock, "bldg_pastel_coast.glb", 15f, 22f, 17f, 13f, false, false)
                },
                [DistrictId.Residential] = new[]
                {
                    (BuildingArchetype.CourtyardApartment, "bldg_courtyard_apt.glb", 13f, 20f, 19f, 13f, false, false),
                    (BuildingArchetype.RiadResidence, "bldg_riad_house.glb", 9f, 13f, 15f, 13f, false, false),
                    (BuildingArchetype.MedinaVilla, "bldg_medina_house.glb", 8.5f, 12f, 14f, 12f, false, false),
                    (BuildingArchetype.CoastalPastelBlock, "bldg_pastel_coast.glb", 12f, 17f, 16f, 12f, false, false)
                },
                [DistrictId.MarinaCorniche] = new[]
                {
                    (BuildingArchetype.MarinaGlassTower, "tower_marina_glass.glb", 42f, 66f, 17f, 17f, true, true),
                    (BuildingArchetype.CrescentTower, "tower_crescent_dubai.glb", 38f, 58f, 18f, 13f, true, true),
                    (BuildingArchetype.CoastalPastelBlock, "bldg_pastel_coast.glb", 16f, 26f, 18f, 14f, false, false),
                    (BuildingArchetype.GlassDomeAtrium, "bldg_glass_dome.glb", 16f, 22f, 20f, 14f, false, false),
                    (BuildingArchetype.BoulevardRow, "bldg_boulevard_row.glb", 18f, 26f, 19f, 13f, false, false)
                },
                [DistrictId.SuburbanHills] = new[]
                {
                    (BuildingArchetype.MedinaVilla, "bldg_medina_house.glb", 8.5f, 12.5f, 15f, 13f, false, false),
                    (BuildingArchetype.RiadResidence, "bldg_riad_house.glb", 9.5f, 13.5f, 16f, 13f, false, false),
                    (BuildingArchetype.CourtyardApartment, "bldg_courtyard_apt.glb", 12f, 18f, 19f, 13f, false, false),
                    (BuildingArchetype.SoukColonnade, "bldg_souk_lane.glb", 11f, 15f, 17f, 13f, false, false)
                },
                [DistrictId.IndustrialPort] = new[]
                {
                    (BuildingArchetype.CommercialOffice, "bldg_office.glb", 16f, 28f, 20f, 15f, false, false),
                    (BuildingArchetype.BoulevardRow, "bldg_boulevard_row.glb", 15f, 24f, 22f, 14f, false, false),
                    (BuildingArchetype.SoukColonnade, "bldg_souk_lane.glb", 13f, 19f, 20f, 14f, false, false),
                    (BuildingArchetype.CourtyardApartment, "bldg_courtyard_apt.glb", 14f, 20f, 19f, 13f, false, false)
                },
                [DistrictId.HighwayRing] = new[]
                {
                    (BuildingArchetype.TwistingTower, "tower_twisting.glb", 44f, 64f, 16f, 16f, true, true),
                    (BuildingArchetype.MarinaGlassTower, "tower_marina_glass.glb", 36f, 54f, 16f, 16f, true, true),
                    (BuildingArchetype.CommercialOffice, "bldg_office.glb", 20f, 34f, 19f, 14f, true, false),
                    (BuildingArchetype.BoulevardRow, "bldg_boulevard_row.glb", 16f, 24f, 20f, 13f, false, false)
                }
            };

            ColorRGB[] warmTints =
            {
                new ColorRGB(0.94f, 0.90f, 0.84f),
                new ColorRGB(0.84f, 0.90f, 0.96f),
                new ColorRGB(0.92f, 0.86f, 0.78f),
                new ColorRGB(0.86f, 0.89f, 0.92f),
                new ColorRGB(0.95f, 0.88f, 0.80f),
                new ColorRGB(0.80f, 0.88f, 0.95f)
            };

            // Walk structured city blocks across [-420..+420] with ~48m spacing so streets feel lush & lined with buildings
            int idx = 0;
            for (int gx = -9; gx <= 9; gx++)
            {
                for (int gz = -9; gz <= 9; gz++)
                {
                    float cx = gx * 46f + ((gz & 1) == 0 ? 12f : -12f);
                    float cz = gz * 46f + ((gx & 1) == 0 ? 10f : -10f);

                    // Keep interior of the inner loop reserved for the curated hero landmarks above
                    if (MathF.Abs(cx) < 92f && MathF.Abs(cz) < 92f)
                        continue;

                    // Stay inside outer ring highway (leave 28m clearance inside the 460m ring)
                    if (GetOuterRingSignedDistance(cx, cz) > -26f)
                        continue;

                    DistrictId dist = GetDistrictAt(cx, cz);
                    var pool = palettes[dist];
                    int hash = Math.Abs((gx * 73856093) ^ (gz * 19349663) ^ 4219);
                    var entry = pool[hash % pool.Length];

                    float tH = ((hash / 7) % 100) / 100f;
                    float h = entry.minH + (entry.maxH - entry.minH) * tH;
                    float rot = ((hash / 13) % 4) * 90f;
                    bool isHero = entry.landmark && ((hash % 3) == 0);
                    ColorRGB tint = warmTints[(hash / 17) % warmTints.Length];

                    idx++;
                    TryAdd(new BuildingPlacement(
                        $"{dist}_{idx:D3}", dist, entry.arch, entry.file,
                        new Vec3(cx, 0f, cz), rot,
                        entry.w, entry.d, h,
                        entry.podium, h >= 18f, isHero, tint));
                }
            }

            return list;
        }

        private List<PropPlacement> BuildProps()
        {
            var p = new List<PropPlacement>();

            // === Central Public Plaza ===
            p.Add(new PropPlacement(PropKind.Fountain, "fountain.glb", new Vec3(-42f, 0.15f, 38f), 0f, 3.0f));
            p.Add(new PropPlacement(PropKind.BenchModern, "bench_modern.glb", new Vec3(-42f, 0.15f, 30f), 0f, 0.9f));
            p.Add(new PropPlacement(PropKind.BenchModern, "bench_modern.glb", new Vec3(-42f, 0.15f, 46f), 180f, 0.9f));
            p.Add(new PropPlacement(PropKind.BenchPark, "bench_park.glb", new Vec3(-33f, 0.15f, 38f), 90f, 0.9f));
            p.Add(new PropPlacement(PropKind.BenchPark, "bench_park.glb", new Vec3(-51f, 0.15f, 38f), 270f, 0.9f));

            float[] px = { -57f, -27f };
            float[] pz = { 24f, 52f };
            foreach (float x in px)
            {
                foreach (float z in pz)
                {
                    p.Add(new PropPlacement(PropKind.DatePalm, "date_palm.glb", new Vec3(x, 0.15f, z), (x + z) * 5f, 10.0f));
                    p.Add(new PropPlacement(PropKind.LampClassic, "lamp_classic.glb", new Vec3(x + (x < -42 ? 3.5f : -3.5f), 0.15f, z), 0f, 5.0f));
                }
            }

            // === Roundabout Centerpiece Islands (Fountain + Palms) ===
            for (int r = 0; r < RoundaboutCenters.Count; r++)
            {
                Vec2 rc = RoundaboutCenters[r];
                p.Add(new PropPlacement(PropKind.Fountain, "fountain.glb", new Vec3(rc.X, 0.18f, rc.Y), 0f, 3.4f));
                for (int k = 0; k < 4; k++)
                {
                    float a = k * MathF.PI * 0.5f + 0.4f;
                    p.Add(new PropPlacement(PropKind.DatePalm, "date_palm.glb",
                        new Vec3(rc.X + MathF.Cos(a) * 9.5f, 0.18f, rc.Y + MathF.Sin(a) * 9.5f), k * 90f, 9.8f));
                }
            }

            // === Major Signalized Intersections (Traffic Lights) ===
            Vec2[] signalJunctions =
            {
                new Vec2(0f, 0f), new Vec2(0f, 200f), new Vec2(0f, -200f),
                new Vec2(200f, 200f), new Vec2(-200f, 200f), new Vec2(360f, 0f)
            };
            foreach (var jc in signalJunctions)
            {
                p.Add(new PropPlacement(PropKind.TrafficLight, "traffic_light.glb", new Vec3(jc.X + 8.5f, 0.16f, jc.Y + 8.5f), 225f, 6.2f));
                p.Add(new PropPlacement(PropKind.TrafficLight, "traffic_light.glb", new Vec3(jc.X - 8.5f, 0.16f, jc.Y - 8.5f), 45f, 6.2f));
            }

            // === Al-Novara Grand Boulevard Street Lamps & Palms ===
            for (float x = -420f; x <= 420f; x += 36f)
            {
                if (IsPointInIntersection(x, 0f, 16f)) continue;
                p.Add(new PropPlacement(PropKind.LampStreet, "lamp_street.glb", new Vec3(x, 0.16f, 9.0f), 180f, 6.6f));
                p.Add(new PropPlacement(PropKind.LampStreet, "lamp_street.glb", new Vec3(x, 0.16f, -9.0f), 0f, 6.6f));
                if (((int)MathF.Abs(x) % 72) == 0)
                {
                    p.Add(new PropPlacement(PropKind.DatePalm, "date_palm.glb", new Vec3(x + 10f, 0.16f, 9.6f), x * 3f, 9.4f));
                    p.Add(new PropPlacement(PropKind.DatePalm, "date_palm.glb", new Vec3(x - 10f, 0.16f, -9.6f), x * 5f, 9.2f));
                }
            }

            // === Marina Avenue Lamps & Street Furniture ===
            for (float z = -420f; z <= 420f; z += 40f)
            {
                if (IsPointInIntersection(0f, z, 16f)) continue;
                p.Add(new PropPlacement(PropKind.LampStreet, "lamp_street.glb", new Vec3(8.0f, 0.16f, z), 270f, 6.6f));
                p.Add(new PropPlacement(PropKind.LampStreet, "lamp_street.glb", new Vec3(-8.0f, 0.16f, z), 90f, 6.6f));
                if (MathF.Abs(z) <= 160f)
                    p.Add(new PropPlacement(PropKind.PlanterBox, "planter_box.glb", new Vec3(8.4f, 0.16f, z + 6f), 0f, 1.1f));
            }

            // === Corniche Waterfront Palm Promenade & Benches (facing the Arabian Sea!) ===
            for (float z = -400f; z <= 400f; z += 28f)
            {
                if (IsPointInIntersection(360f, z, 16f)) continue;
                p.Add(new PropPlacement(PropKind.DatePalm, "date_palm.glb", new Vec3(368.5f, 0.16f, z), z * 4f, 10.4f));
                p.Add(new PropPlacement(PropKind.LampClassic, "lamp_classic.glb", new Vec3(368.0f, 0.16f, z + 14f), 270f, 5.4f));
                if (((int)MathF.Abs(z) % 56) == 0)
                    p.Add(new PropPlacement(PropKind.BenchModern, "bench_modern.glb", new Vec3(370.5f, 0.16f, z + 6f), 90f, 0.9f));
            }

            // === Beachfront Palms along the Golden Sand ===
            for (float z = -380f; z <= 380f; z += 44f)
            {
                p.Add(new PropPlacement(PropKind.DatePalm, "date_palm.glb", new Vec3(492f, 0.0f, z), z * 7f, 10.8f));
            }

            // === Park Trees & Benches across all 4 Parks ===
            foreach (var pk in ParkRects)
            {
                p.Add(new PropPlacement(PropKind.ElmTree, "elm_tree.glb", new Vec3(pk.CenterX - pk.SizeX * 0.28f, 0.08f, pk.CenterZ - pk.SizeZ * 0.24f), 20f, 7.6f));
                p.Add(new PropPlacement(PropKind.OakTree, "oak_tree.glb", new Vec3(pk.CenterX + pk.SizeX * 0.26f, 0.08f, pk.CenterZ + pk.SizeZ * 0.24f), 110f, 7.4f));
                p.Add(new PropPlacement(PropKind.ElmTree, "elm_tree.glb", new Vec3(pk.CenterX + pk.SizeX * 0.22f, 0.08f, pk.CenterZ - pk.SizeZ * 0.26f), 200f, 7.0f));
                p.Add(new PropPlacement(PropKind.BenchPark, "bench_park.glb", new Vec3(pk.CenterX, 0.08f, pk.CenterZ), 0f, 0.9f));
            }

            // === Bus Shelters, Hydrants, Trash Bins in Core ===
            p.Add(new PropPlacement(PropKind.BusShelter, "bus_shelter.glb", new Vec3(44f, 0.16f, -9.2f), 0f, 2.7f));
            p.Add(new PropPlacement(PropKind.BusShelter, "bus_shelter.glb", new Vec3(-44f, 0.16f, 9.2f), 180f, 2.7f));
            p.Add(new PropPlacement(PropKind.BusShelter, "bus_shelter.glb", new Vec3(351.5f, 0.16f, 52f), 90f, 2.7f));
            p.Add(new PropPlacement(PropKind.Hydrant, "hydrant.glb", new Vec3(14f, 0.16f, -8.5f), 0f, 0.9f));
            p.Add(new PropPlacement(PropKind.TrashBin, "trash_bin.glb", new Vec3(40f, 0.16f, -8.8f), 0f, 1.0f));
            p.Add(new PropPlacement(PropKind.StopSign, "stop_sign.glb", new Vec3(-8.5f, 0.16f, -15f), 0f, 2.4f));

            return p;
        }

        private static List<Vec2[]> BuildPedestrianRoutes()
        {
            return new List<Vec2[]>
            {
                // 1. Public Plaza Promenade (NW Core)
                new[] { new Vec2(-58f, 22f), new Vec2(-24f, 22f), new Vec2(-24f, 54f), new Vec2(-58f, 54f) },
                // 2. Al-Novara Grand Boulevard North Sidewalk (Downtown -> Plaza)
                new[] { new Vec2(-90f, 8.6f), new Vec2(90f, 8.6f), new Vec2(90f, 11.0f), new Vec2(-90f, 11.0f) },
                // 3. Al-Novara Grand Boulevard South Sidewalk (Business -> Residential)
                new[] { new Vec2(90f, -8.6f), new Vec2(-90f, -8.6f), new Vec2(-90f, -11.0f), new Vec2(90f, -11.0f) },
                // 4. Marina Avenue East Sidewalk
                new[] { new Vec2(7.6f, -90f), new Vec2(7.6f, 90f), new Vec2(10.0f, 90f), new Vec2(10.0f, -90f) },
                // 5. Corniche Waterfront Promenade (East Marina)
                new[] { new Vec2(368f, -160f), new Vec2(368f, 160f), new Vec2(371f, 160f), new Vec2(371f, -160f) },
                // 6. West Garden Suburbs Sidewalk
                new[] { new Vec2(-208f, -140f), new Vec2(-208f, 140f), new Vec2(-211f, 140f), new Vec2(-211f, -140f) }
            };
        }

        private static List<ShowcaseCameraPose> BuildShowcaseCameras()
        {
            return new List<ShowcaseCameraPose>
            {
                new ShowcaseCameraPose("01_aerial_city", "منظر جوي لمدينة نوفارا", new Vec3(-140f, 115f, -145f), new Vec3(40f, 16f, 35f), TimeOfDayPreset.Day),
                new ShowcaseCameraPose("02_street_walk", "جادة نوفارا — مستوى اللاعب", new Vec3(-26f, 2.3f, 8.8f), new Vec3(35f, 10f, 14f), TimeOfDayPreset.Day),
                new ShowcaseCameraPose("03_downtown_towers", "أبراج وسط المدينة", new Vec3(-12f, 4.0f, -16f), new Vec3(42f, 34f, 42f), TimeOfDayPreset.Day),
                new ShowcaseCameraPose("04_public_plaza", "الساحة العامة والنافورة", new Vec3(-18f, 4.0f, 22f), new Vec3(-42f, 3.0f, 38f), TimeOfDayPreset.Day),
                new ShowcaseCameraPose("05_marina_corniche", "الكورنيش والشاطئ", new Vec3(376f, 12f, -60f), new Vec3(430f, 6f, 45f), TimeOfDayPreset.Day),
                new ShowcaseCameraPose("06_east_roundabout", "الدوار الشرقي", new Vec3(165f, 12f, -26f), new Vec3(200f, 2f, 0f), TimeOfDayPreset.Sunset),
                new ShowcaseCameraPose("07_sunset_boulevard", "غروب الشمس على الجادة", new Vec3(-80f, 4.5f, 2.5f), new Vec3(40f, 16f, 12f), TimeOfDayPreset.Sunset),
                new ShowcaseCameraPose("08_night_city", "نوفارا ليلاً", new Vec3(-46f, 8.0f, 16f), new Vec3(38f, 20f, 36f), TimeOfDayPreset.Night)
            };
        }
    }
}
