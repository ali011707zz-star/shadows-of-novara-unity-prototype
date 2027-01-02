using System;
using System.Collections.Generic;

namespace Novara.Adventure
{
    public enum CoastalRoofStyle
    {
        Gabled = 0,
        Hipped = 1,
        Pyramidal = 2,
        FlatTerrace = 3
    }

    public readonly struct CoastalRgb
    {
        public readonly float R, G, B;
        public CoastalRgb(float r, float g, float b) { R = r; G = g; B = b; }
    }

    public readonly struct CoastalHouseSpec
    {
        public readonly string Id;
        public readonly float X;
        public readonly float Z;
        public readonly float BaseY;
        public readonly float Width;
        public readonly float Depth;
        public readonly int Floors;
        public readonly float FloorHeight;
        public readonly float YawDeg;
        public readonly CoastalRoofStyle Roof;
        public readonly CoastalRgb WallColor;
        public readonly CoastalRgb RoofColor;
        public readonly CoastalRgb ShutterColor;
        public readonly CoastalRgb AwningColor;
        public readonly bool HasArcade;
        public readonly bool HasBalcony;
        public readonly bool HasChimney;

        public CoastalHouseSpec(
            string id, float x, float z, float baseY,
            float width, float depth, int floors, float floorHeight, float yawDeg,
            CoastalRoofStyle roof, CoastalRgb wallColor, CoastalRgb roofColor,
            CoastalRgb shutterColor, CoastalRgb awningColor,
            bool hasArcade, bool hasBalcony, bool hasChimney)
        {
            Id = id;
            X = x;
            Z = z;
            BaseY = baseY;
            Width = width;
            Depth = depth;
            Floors = floors;
            FloorHeight = floorHeight;
            YawDeg = yawDeg;
            Roof = roof;
            WallColor = wallColor;
            RoofColor = roofColor;
            ShutterColor = shutterColor;
            AwningColor = awningColor;
            HasArcade = hasArcade;
            HasBalcony = hasBalcony;
            HasChimney = hasChimney;
        }

        public float TotalWallHeight => Floors * FloorHeight;
        public float FootprintRadius => 0.5f * MathF.Sqrt(Width * Width + Depth * Depth);
    }

    public readonly struct CoastalLandmarkSpec
    {
        public readonly string Id;
        public readonly float X;
        public readonly float Z;
        public readonly float BaseY;
        public readonly float Radius;
        public readonly float Height;

        public CoastalLandmarkSpec(string id, float x, float z, float baseY, float radius, float height)
        {
            Id = id;
            X = x;
            Z = z;
            BaseY = baseY;
            Radius = radius;
            Height = height;
        }
    }

    public readonly struct CoastalPathSample
    {
        public readonly float Cobble;
        public readonly float Plaza;
        public readonly float MeadowBoost;

        public CoastalPathSample(float cobble, float plaza, float meadowBoost)
        {
            Cobble = cobble;
            Plaza = plaza;
            MeadowBoost = meadowBoost;
        }
    }

    /// <summary>
    /// Pure deterministic C# coastal world geometry & layout math (zero UnityEngine refs so SimTests verifies it directly).
    /// Wave displacement matches Assets/_Project/Shaders/CoastalWater.shader verbatim.
    /// </summary>
    public static class CoastalWorldMath
    {
        public const float WorldHalfExtent = 800f;
        public const float SeaLevel = 0.0f;
        public const float QuayY = 2.40f;
        public const float OldTownY = 6.20f;
        public const float PiazzaY = 12.00f;
        public const float LighthouseY = 18.00f;
        public const float WatchtowerY = 15.50f;
        public const float DefaultWaveSpeed = 1.15f;
        public const float DefaultWaveHeight = 0.22f;

        public static readonly float MainPierX = -24f;
        public static readonly float MainPierStartZ = -12f;
        public static readonly float MainPierEndZ = -34f;
        public static readonly float MainPierDeckY = 1.95f;

        public static readonly float MarketPierX = 28f;
        public static readonly float MarketPierStartZ = -12f;
        public static readonly float MarketPierEndZ = -31f;
        public static readonly float MarketPierDeckY = 1.95f;

        public static readonly float HeroBoatX = -19.2f;
        public static readonly float HeroBoatZ = -26.5f;
        public static readonly float HeroBoatYawDeg = 148f;

        public static readonly float PlayerSpawnX = -42.0f;
        public static readonly float PlayerSpawnZ = -8.5f;
        public static readonly float PlayerSpawnYawDeg = 108f;

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
        private static float SmoothStep(float e0, float e1, float x)
        {
            float t = Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        private static float Hash2(float x, float z)
        {
            float n = MathF.Sin(x * 127.1f + z * 311.7f) * 43758.5453123f;
            return n - MathF.Floor(n);
        }

        private static float ValueNoise(float x, float z)
        {
            float ix = MathF.Floor(x);
            float iz = MathF.Floor(z);
            float fx = x - ix;
            float fz = z - iz;
            fx = fx * fx * (3f - 2f * fx);
            fz = fz * fz * (3f - 2f * fz);
            float a = Hash2(ix, iz);
            float b = Hash2(ix + 1f, iz);
            float c = Hash2(ix, iz + 1f);
            float d = Hash2(ix + 1f, iz + 1f);
            return Lerp(Lerp(a, b, fx), Lerp(c, d, fx), fz);
        }

        private static float Fbm(float x, float z)
        {
            float v = 0.50f * ValueNoise(x, z);
            v += 0.25f * ValueNoise(x * 2.03f + 7.1f, z * 2.07f - 3.4f);
            v += 0.125f * ValueNoise(x * 4.11f - 5.2f, z * 4.05f + 9.3f);
            return v;
        }

        private static float RectMask(float x, float z, float minX, float maxX, float minZ, float maxZ, float feather)
        {
            float mx = SmoothStep(minX - feather, minX + feather, x) * (1f - SmoothStep(maxX - feather, maxX + feather, x));
            float mz = SmoothStep(minZ - feather, minZ + feather, z) * (1f - SmoothStep(maxZ - feather, maxZ + feather, z));
            return mx * mz;
        }

        private static float RadialMask(float x, float z, float cx, float cz, float innerR, float outerR)
        {
            float d = MathF.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz));
            return 1f - SmoothStep(innerR, outerR, d);
        }

        /// <summary>
        /// Continuous sculpted heightfield for the 1600x1600m Mediterranean bay, terraced town, headlands,
        /// amphitheater mountain ridges, and 3 offshore destination islands.
        /// </summary>
        public static float SampleHeight(float x, float z)
        {
            // Base seabed sloping from north shore toward deep south bay
            float coastLineZ = -12f + 16f * MathF.Sin(x * 0.011f) + 6f * MathF.Cos(x * 0.023f);
            float inland = z - coastLineZ;

            float baseH;
            if (inland < 0f)
            {
                baseH = -MathF.Min(16f, -inland * 0.11f + 0.35f);
            }
            else
            {
                float gentleRise = MathF.Min(26f, inland * 0.16f + 0.2f);
                float hillNoise = (Fbm(x * 0.0085f, z * 0.0085f) - 0.38f) * 24f;
                baseH = gentleRise + hillNoise * SmoothStep(18f, 120f, inland);
            }

            // Dramatic encircling amphitheater mountain ridges (never an empty flat horizon!)
            float distFromTown = MathF.Sqrt(x * x * 0.72f + MathF.Pow(MathF.Max(0f, z - 40f), 2f));
            if (z > -25f)
            {
                float ridgeMask = SmoothStep(155f, 340f, distFromTown) * SmoothStep(-25f, 65f, z);
                float ridgeShape = 0.55f + 0.45f * MathF.Sin(x * 0.010f + 0.6f) + Fbm(x * 0.006f + 3.2f, z * 0.006f - 1.8f);
                float edgeTaper = 1f - 0.25f * SmoothStep(640f, 800f, MathF.Max(MathF.Abs(x), MathF.Abs(z)));
                baseH += ridgeMask * ridgeShape * 78f * edgeTaper;
            }

            // Western curving golden beach cove
            float beachMask = RectMask(x, z, -124f, -72f, -30f, 22f, 18f);
            if (beachMask > 0.001f)
            {
                float beachH = Lerp(-1.2f, 2.7f, SmoothStep(-28f, 18f, z));
                baseH = Lerp(baseH, beachH, beachMask * 0.90f);
            }

            // Eastern Lighthouse Headland plateau (18.0m) + gentle coastal path from Quay
            float lhPlateau = RadialMask(x, z, 112f, -26f, 15f, 44f);
            baseH = Lerp(baseH, LighthouseY, lhPlateau);
            float lhPath = RectMask(x, z, 58f, 102f, -14f, 10f, 9f);
            if (lhPath > 0.001f)
            {
                float pathT = SmoothStep(62f, 102f, x);
                baseH = Lerp(baseH, Lerp(QuayY, LighthouseY - 0.6f, pathT), lhPath * 0.92f);
            }

            // Western Sea Watchtower Cliff (15.5m) + ridge trail down to beach
            float wtPlateau = RadialMask(x, z, -132f, -28f, 12f, 34f);
            baseH = Lerp(baseH, WatchtowerY, wtPlateau);
            float wtPath = RectMask(x, z, -128f, -86f, -16f, 8f, 9f);
            if (wtPath > 0.001f)
            {
                float pathT = SmoothStep(-92f, -126f, x);
                baseH = Lerp(baseH, Lerp(2.4f, WatchtowerY - 0.8f, pathT), wtPath * 0.85f);
            }

            // Sculpted flat town terraces (strictly crisp plateaus so zero buildings float!)
            float quayMask = RectMask(x, z, -64f, 68f, -12f, 20f, 2.2f);
            baseH = Lerp(baseH, QuayY, quayMask);

            // Sharp seawall drop south of quay (z < -12) into navigable turquoise harbor basin
            float harborDrop = RectMask(x, z, -64f, 68f, -58f, -12.3f, 2.0f);
            if (harborDrop > 0.001f)
            {
                float seabed = -MathF.Min(7.5f, 2.0f + (-12f - z) * 0.14f);
                baseH = Lerp(baseH, seabed, harborDrop * 0.96f);
            }

            // Tidal cove inlet channel between Quay (-64) and Western Beach (-76) under Stone Arch Bridge!
            float inletMask = RectMask(x, z, -76f, -64f, -44f, 6f, 2.2f);
            if (inland > -45f && inletMask > 0.001f)
            {
                baseH = Lerp(baseH, -1.65f, inletMask * 0.96f);
            }

            // Old Town Terrace (6.20m)
            float oldTownMask = RectMask(x, z, -62f, 62f, 28f, 62f, 3.0f);
            baseH = Lerp(baseH, OldTownY, oldTownMask);

            // Smooth central & western cobblestone ramps Quay (2.4m) -> Old Town (6.2m)
            float rampC1 = RectMask(x, z, -8.5f, 8.5f, 16f, 30f, 1.4f);
            if (rampC1 > 0.001f)
            {
                float t = SmoothStep(17f, 29f, z);
                baseH = Lerp(baseH, Lerp(QuayY, OldTownY, t), rampC1);
            }
            float rampW1 = RectMask(x, z, -46f, -38f, 16f, 30f, 1.4f);
            if (rampW1 > 0.001f)
            {
                float t = SmoothStep(17f, 29f, z);
                baseH = Lerp(baseH, Lerp(QuayY, OldTownY, t), rampW1);
            }

            // Hilltop Campanile Piazza (12.00m)
            float piazzaMask = RectMask(x, z, -48f, 48f, 74f, 114f, 3.5f);
            baseH = Lerp(baseH, PiazzaY, piazzaMask);

            // Grand ramp Old Town (6.2m) -> Campanile Piazza (12.0m)
            float rampC2 = RectMask(x, z, -9.5f, 9.5f, 60f, 76f, 1.5f);
            if (rampC2 > 0.001f)
            {
                float t = SmoothStep(61f, 75f, z);
                baseH = Lerp(baseH, Lerp(OldTownY, PiazzaY, t), rampC2);
            }

            // 3 Offshore destination islands (reachable by sailboat!)
            // 1. Pine Island (center bay landmark!)
            float i1 = RadialMask(x, z, 18f, -122f, 4f, 36f);
            if (i1 > 0.001f)
            {
                float islandH = 11.8f * i1 + (ValueNoise(x * 0.06f, z * 0.06f) - 0.5f) * 2.4f * i1;
                baseH = MathF.Max(baseH, Lerp(-4f, islandH, i1));
            }
            // 2. Sea Stack Reef (southeast)
            float i2 = RadialMask(x, z, 122f, -138f, 3f, 26f);
            if (i2 > 0.001f)
            {
                float stackH = 16.5f * MathF.Pow(i2, 0.85f) + (ValueNoise(x * 0.09f + 2f, z * 0.09f) - 0.5f) * 3.0f * i2;
                baseH = MathF.Max(baseH, Lerp(-5f, stackH, i2));
            }
            // 3. West Sandbar Atoll (southwest)
            float i3 = RadialMask(x, z, -104f, -136f, 5f, 28f);
            if (i3 > 0.001f)
            {
                float atollH = 8.4f * i3 + (ValueNoise(x * 0.08f - 4f, z * 0.08f) - 0.5f) * 1.8f * i3;
                baseH = MathF.Max(baseH, Lerp(-4.5f, atollH, i3));
            }

            return baseH;
        }

        /// <summary>
        /// Computes normalized ocean depth (0 = shoreline/surf -> 1 = deep sapphire sea) for CoastalWater vertex.r.
        /// </summary>
        public static float SampleShoreDepth01(float x, float z)
        {
            float h = SampleHeight(x, z);
            if (h >= 0.05f) return 0f;
            float depth = SeaLevel - h;
            return Clamp01(depth / 10.5f);
        }

        /// <summary>
        /// Exact CPU replica of CoastalWater.shader vertex wave formula so BoatController pitches/bobs in sync.
        /// </summary>
        public static float SampleWaveHeight(
            float x, float z, float time, float depth01,
            float waveSpeed = DefaultWaveSpeed, float waveHeight = DefaultWaveHeight)
        {
            float d = Clamp01(depth01);
            float amp = waveHeight * Lerp(0.28f, 1.0f, d);
            float t = time * waveSpeed;
            float p1 = x * 0.14f + z * 0.19f + t * 1.15f;
            float p2 = -x * 0.23f + z * 0.11f + t * 1.55f;
            float p3 = x * 0.37f + z * 0.41f + t * 2.10f;
            return (MathF.Sin(p1) * 0.50f + MathF.Sin(p2) * 0.32f + MathF.Sin(p3) * 0.18f) * amp;
        }

        /// <summary>
        /// Vertex color masks for CoastalTerrain.shader: .r = cobblestone path/quay, .g = plaza, .b = sunlit meadow boost.
        /// </summary>
        public static CoastalPathSample SamplePathMask(float x, float z)
        {
            float cobble = 0f;
            float plaza = 0f;
            cobble = MathF.Max(cobble, RectMask(x, z, -64f, 68f, -12f, 19f, 1.5f));
            cobble = MathF.Max(cobble, RectMask(x, z, -8.5f, 8.5f, 14f, 76f, 1.5f));
            cobble = MathF.Max(cobble, RectMask(x, z, -46f, -38f, 14f, 32f, 1.2f));
            cobble = MathF.Max(cobble, RectMask(x, z, -52f, 52f, 39f, 48f, 1.5f));
            cobble = MathF.Max(cobble, RectMask(x, z, 56f, 108f, -14f, 4f, 3.0f));
            cobble = MathF.Max(cobble, RectMask(x, z, -126f, -84f, -12f, 2f, 3.0f));

            plaza = MathF.Max(plaza, RadialMask(x, z, 0f, 89f, 16f, 22f));
            plaza = MathF.Max(plaza, RadialMask(x, z, 112f, -26f, 9f, 13f));
            plaza = MathF.Max(plaza, RadialMask(x, z, -132f, -28f, 7f, 11f));

            float meadow = Clamp01(Fbm(x * 0.025f + 1.7f, z * 0.025f - 2.3f));
            return new CoastalPathSample(Clamp01(cobble), Clamp01(plaza), meadow);
        }

        public static CoastalLandmarkSpec[] BuildLandmarks()
        {
            return new[]
            {
                new CoastalLandmarkSpec("Landmark_Campanile", 0f, 98f, PiazzaY, 4.2f, 32.0f),
                new CoastalLandmarkSpec("Landmark_Lighthouse", 112f, -26f, LighthouseY, 4.6f, 24.0f),
                new CoastalLandmarkSpec("Landmark_Watchtower", -132f, -28f, WatchtowerY, 4.4f, 18.0f),
                new CoastalLandmarkSpec("Landmark_PiazzaFountain", 0f, 82f, PiazzaY, 3.6f, 2.8f)
            };
        }

        /// <summary>
        /// Deterministic non-overlapping terraced Mediterranean village of 38 multi-part buildings
        /// across Harbor Quay, Old Town Terrace, and Hilltop Piazza.
        /// </summary>
        public static CoastalHouseSpec[] BuildTownLayout()
        {
            var list = new List<CoastalHouseSpec>(38);

            CoastalRgb[] walls =
            {
                new CoastalRgb(0.96f, 0.92f, 0.84f), // warm cream limewash
                new CoastalRgb(0.94f, 0.80f, 0.62f), // sunlit ochre
                new CoastalRgb(0.90f, 0.64f, 0.52f), // Mediterranean terracotta blush
                new CoastalRgb(0.95f, 0.87f, 0.72f), // honey sandstone
                new CoastalRgb(0.84f, 0.90f, 0.86f), // sea-sage pastel
                new CoastalRgb(0.95f, 0.94f, 0.91f), // bright chalk white
                new CoastalRgb(0.93f, 0.73f, 0.64f), // coastal coral pastel
                new CoastalRgb(0.89f, 0.84f, 0.73f)  // warm limestone
            };
            CoastalRgb[] roofs =
            {
                new CoastalRgb(0.76f, 0.34f, 0.22f), // classic clay terracotta
                new CoastalRgb(0.68f, 0.31f, 0.21f), // aged sienna tile
                new CoastalRgb(0.80f, 0.41f, 0.25f), // sunlit barrel tile
                new CoastalRgb(0.46f, 0.48f, 0.52f)  // slate accent
            };
            CoastalRgb[] shutters =
            {
                new CoastalRgb(0.20f, 0.44f, 0.56f), // coastal teal
                new CoastalRgb(0.26f, 0.46f, 0.30f), // olive green
                new CoastalRgb(0.32f, 0.25f, 0.20f), // walnut wood
                new CoastalRgb(0.22f, 0.36f, 0.58f)  // Aegean blue
            };
            CoastalRgb[] awnings =
            {
                new CoastalRgb(0.78f, 0.22f, 0.20f), // crimson stripe
                new CoastalRgb(0.14f, 0.40f, 0.62f), // navy stripe
                new CoastalRgb(0.18f, 0.52f, 0.36f), // emerald stripe
                new CoastalRgb(0.86f, 0.58f, 0.16f)  // saffron stripe
            };

            int id = 0;
            void Add(float x, float z, float baseY, float w, float d, int floors, float yaw, CoastalRoofStyle roof, bool arcade, bool balcony)
            {
                int p = id;
                CoastalRgb wc = walls[(p * 3 + 1) % walls.Length];
                CoastalRgb rc = roofs[p % 3 == 0 && p % 6 == 0 ? 3 : (p % 3)];
                CoastalRgb sc = shutters[(p * 5 + 2) % shutters.Length];
                CoastalRgb ac = awnings[(p * 7) % awnings.Length];
                float fh = floors >= 3 ? 3.15f : 3.25f;
                list.Add(new CoastalHouseSpec(
                    $"House_{p:00}", x, z, baseY, w, d, floors, fh, yaw,
                    roof, wc, rc, sc, ac, arcade, balcony, hasChimney: (p % 2 == 0)));
                id++;
            }

            // TIER 1: Harbor Quay Promenade (14 waterfront buildings facing south toward turquoise bay)
            float[] quayXs = { -56f, -43f, -31f, -15f, -4f, 8f, 20f, 35f, 47f, 59f };
            for (int i = 0; i < quayXs.Length; i++)
            {
                float x = quayXs[i];
                // Skip exact center ramp x[-8.5..8.5] only? Wait - row sits at z=8.5, south of ramp start z=16!
                float w = (i % 3 == 1) ? 9.6f : 8.4f;
                float d = 7.4f + (i % 2) * 1.1f;
                int floors = (i == 2 || i == 5 || i == 7) ? 3 : 2;
                CoastalRoofStyle rs = (i % 4 == 0) ? CoastalRoofStyle.Hipped : CoastalRoofStyle.Gabled;
                Add(x, 6.2f + (i % 2) * 1.1f, QuayY, w, d, floors, 180f, rs, arcade: true, balcony: true);
            }
            // Harbor side wing houses framing eastern & western corners of quay
            Add(-56f, 16.5f, QuayY, 8.8f, 7.6f, 2, 130f, CoastalRoofStyle.Hipped, arcade: false, balcony: true);
            Add(58f, 16.8f, QuayY, 8.6f, 7.8f, 3, -135f, CoastalRoofStyle.Gabled, arcade: false, balcony: true);
            Add(-16f, 17.5f, QuayY, 8.2f, 6.8f, 2, 180f, CoastalRoofStyle.Gabled, arcade: true, balcony: false);
            Add(16f, 17.5f, QuayY, 8.2f, 6.8f, 2, 180f, CoastalRoofStyle.Hipped, arcade: true, balcony: true);

            // TIER 2: Old Town Terrace (14 buildings along cobblestone lane z=43, clear of central ramp x[-9..9])
            float[] otSouthXs = { -52f, -31f, -18f, 18f, 31f, 44f, 55f };
            for (int i = 0; i < otSouthXs.Length; i++)
            {
                float w = 8.4f + (i % 2) * 1.2f;
                float d = 7.8f;
                int floors = (i % 3 == 0) ? 3 : 2;
                CoastalRoofStyle rs = (i % 2 == 0) ? CoastalRoofStyle.Gabled : CoastalRoofStyle.Hipped;
                Add(otSouthXs[i], 33.5f + (i % 2) * 0.8f, OldTownY, w, d, floors, 180f, rs, arcade: (i % 2 == 0), balcony: true);
            }
            float[] otNorthXs = { -52f, -39f, -24f, 18f, 31f, 44f, 55f };
            for (int i = 0; i < otNorthXs.Length; i++)
            {
                float w = 8.2f + (i % 3) * 0.9f;
                float d = 8.0f;
                int floors = (i == 1 || i == 4) ? 4 : 3;
                CoastalRoofStyle rs = (i % 3 == 2) ? CoastalRoofStyle.Pyramidal : CoastalRoofStyle.Gabled;
                Add(otNorthXs[i], 53.5f + (i % 2) * 0.9f, OldTownY, w, d, floors, 180f, rs, arcade: true, balcony: true);
            }

            // TIER 3: Hilltop Campanile Piazza (10 grand villas/tavernas framing central fountain & 32m Bell Tower!)
            Add(-34f, 80f, PiazzaY, 9.8f, 8.2f, 3, 180f, CoastalRoofStyle.Hipped, arcade: true, balcony: true);
            Add(-21f, 80f, PiazzaY, 8.6f, 7.6f, 2, 165f, CoastalRoofStyle.Gabled, arcade: true, balcony: true);
            Add(21f, 80f, PiazzaY, 8.6f, 7.6f, 2, -165f, CoastalRoofStyle.Gabled, arcade: true, balcony: true);
            Add(34f, 80f, PiazzaY, 9.8f, 8.2f, 3, 180f, CoastalRoofStyle.Hipped, arcade: true, balcony: true);

            Add(-36f, 96f, PiazzaY, 9.0f, 8.6f, 3, 90f, CoastalRoofStyle.Gabled, arcade: false, balcony: true);
            Add(36f, 96f, PiazzaY, 9.0f, 8.6f, 3, -90f, CoastalRoofStyle.Gabled, arcade: false, balcony: true);

            Add(-24f, 108f, PiazzaY, 9.4f, 8.0f, 3, 180f, CoastalRoofStyle.Hipped, arcade: false, balcony: true);
            Add(-11f, 110f, PiazzaY, 8.2f, 7.4f, 2, 180f, CoastalRoofStyle.Pyramidal, arcade: false, balcony: true);
            Add(11f, 110f, PiazzaY, 8.2f, 7.4f, 2, 180f, CoastalRoofStyle.Pyramidal, arcade: false, balcony: true);
            Add(24f, 108f, PiazzaY, 9.4f, 8.0f, 3, 180f, CoastalRoofStyle.Hipped, arcade: false, balcony: true);

            return list.ToArray();
        }
    }
}
