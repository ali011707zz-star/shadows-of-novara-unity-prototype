Shader "Custom/CoastalTerrain"
{
    // Painterly height + slope + path-mask terrain shader for unity 6.7 URP (mobile-safe, zero terrain layers limit).
    // Expects vertex color.r = cobblestone/harbor path mask, color.g = plaza warm stone mask, color.b = lush meadow tint.
    Properties
    {
        _WetSandColor   ("Wet Sand", Color) = (0.64, 0.52, 0.34, 1)
        _SandColor      ("Beach Sand", Color) = (0.90, 0.78, 0.54, 1)
        _GrassColor     ("Meadow Emerald", Color) = (0.28, 0.58, 0.24, 1)
        _GrassWarmColor ("Meadow Sunlit", Color) = (0.50, 0.68, 0.22, 1)
        _RockColor      ("Limestone Cliff", Color) = (0.64, 0.57, 0.48, 1)
        _RockDarkColor  ("Cliff Strata", Color) = (0.44, 0.39, 0.34, 1)
        _StonePathColor ("Cobble Promenade", Color) = (0.80, 0.75, 0.66, 1)
        _ShadowTint     ("Cool Shadow Tint", Color) = (0.34, 0.42, 0.64, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Name "CoastalTerrainForward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 posOS    : POSITION;
                float3 normalOS : NORMAL;
                float4 color    : COLOR;
            };

            struct Varyings
            {
                float4 posCS    : SV_POSITION;
                float3 posWS    : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 color    : TEXCOORD2;
                float  fogCoord : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _WetSandColor;
                float4 _SandColor;
                float4 _GrassColor;
                float4 _GrassWarmColor;
                float4 _RockColor;
                float4 _RockDarkColor;
                float4 _StonePathColor;
                float4 _ShadowTint;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.5);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 ws = TransformObjectToWorld(IN.posOS.xyz);
                OUT.posWS = ws;
                OUT.posCS = TransformWorldToHClip(ws);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.color = IN.color;
                OUT.fogCoord = ComputeFogFactor(OUT.posCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float y = IN.posWS.y;
                float macro = vnoise(IN.posWS.xz * 0.032);
                float micro = vnoise(IN.posWS.xz * 0.36);

                // Beach & wet shoreline -> lush painterly BotW meadow
                float3 sand = lerp(_WetSandColor.rgb, _SandColor.rgb, smoothstep(0.15, 1.35, y));
                float3 grass = lerp(_GrassColor.rgb, _GrassWarmColor.rgb, saturate(macro * 0.85 + IN.color.b * 0.35 + (micro - 0.5) * 0.22));
                float grassBlend = smoothstep(1.35, 3.30, y + (macro - 0.5) * 1.1);
                float3 col = lerp(sand, grass, grassBlend);

                // Stratified Mediterranean limestone cliff on steep slopes & high peaks
                float rockSlope = 1.0 - smoothstep(0.60, 0.84, N.y);
                float highRock = smoothstep(42.0, 95.0, y + macro * 14.0) * 0.65;
                float strata = sin(y * 1.15 + macro * 4.5) * 0.5 + 0.5;
                float3 rock = lerp(_RockDarkColor.rgb, _RockColor.rgb, strata * 0.72 + micro * 0.28);
                col = lerp(col, rock, saturate(max(rockSlope, highRock)));

                // Cobblestone harbor quay & uphill coastal promenade mask (vertex color.r / .g)
                float cobble = smoothstep(0.25, 0.65, max(IN.color.r, IN.color.g));
                if (cobble > 0.01)
                {
                    float2 g = frac(IN.posWS.xz * 0.85) - 0.5;
                    float joint = smoothstep(0.42, 0.49, max(abs(g.x), abs(g.y)));
                    float3 stone = lerp(_StonePathColor.rgb * (0.94 + micro * 0.12), _StonePathColor.rgb * 0.68, joint * 0.55);
                    col = lerp(col, stone, cobble);
                }

                // Real shadow-receiving soft painterly cel shading
                float4 shadowCoord = TransformWorldToShadowCoord(IN.posWS);
                Light mainLight = GetMainLight(shadowCoord);
                float ndl = saturate(dot(N, mainLight.direction) * 0.55 + 0.45);
                float shadow = lerp(0.42, 1.0, mainLight.shadowAttenuation);
                float lightBand = smoothstep(0.26, 0.78, ndl * shadow);

                float3 shaded = col * lerp(_ShadowTint.rgb, float3(1.0, 0.98, 0.93), lightBand);
                float3 lit = shaded * lerp(float3(0.86, 0.88, 0.96), mainLight.color.rgb * 1.08, lightBand);

                lit = MixFog(clamp(lit, 0.0, 4.0), IN.fogCoord);
                return half4(lit, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex SV
            #pragma fragment SF
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 p : POSITION; };
            struct V { float4 p : SV_POSITION; };
            V SV(A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); return o; }
            half4 SF(V i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
