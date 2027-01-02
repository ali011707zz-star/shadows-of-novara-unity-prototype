Shader "Custom/CoastalTerrain"
{
    // Upgraded painterly PBR coastal terrain shader for Unity 6.7 URP (mobile-safe, zero terrain layer overhead).
    // Samples real Poly Haven CC0 textures (sand, lush meadow grass, limestone cliff, cobblestone promenade)
    // with soft filmic roll-off so sunlit limestone & grass stay rich and never blow out in Linear color space.
    Properties
    {
        _SandTex        ("Sand Albedo", 2D) = "white" {}
        _GrassTex       ("Grass Albedo", 2D) = "white" {}
        _CliffTex       ("Cliff Albedo", 2D) = "white" {}
        _StoneTex       ("Cobble Albedo", 2D) = "white" {}
        _WetSandColor   ("Wet Sand Tint", Color) = (0.48, 0.39, 0.27, 1)
        _SandColor      ("Beach Sand Tint", Color) = (0.82, 0.72, 0.54, 1)
        _GrassColor     ("Meadow Olive-Emerald", Color) = (0.36, 0.52, 0.24, 1)
        _GrassWarmColor ("Meadow Golden-Green", Color) = (0.56, 0.62, 0.28, 1)
        _RockColor      ("Limestone Cliff Tint", Color) = (0.56, 0.50, 0.43, 1)
        _RockDarkColor  ("Cliff Strata Tint", Color) = (0.34, 0.30, 0.26, 1)
        _StonePathColor ("Cobble Promenade Tint", Color) = (0.62, 0.58, 0.52, 1)
        _ShadowTint     ("Cool Shadow Tint", Color) = (0.32, 0.40, 0.58, 1)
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

            TEXTURE2D(_SandTex);  SAMPLER(sampler_SandTex);
            TEXTURE2D(_GrassTex); SAMPLER(sampler_GrassTex);
            TEXTURE2D(_CliffTex); SAMPLER(sampler_CliffTex);
            TEXTURE2D(_StoneTex); SAMPLER(sampler_StoneTex);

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
                float4 _SandTex_ST;
                float4 _GrassTex_ST;
                float4 _CliffTex_ST;
                float4 _StoneTex_ST;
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
                float2 wxz = IN.posWS.xz;
                float macro = vnoise(wxz * 0.028);
                float micro = vnoise(wxz * 0.19);

                // Dual-scale sampling prevents visible tiling on wide hills & promenades
                float3 sandSample = SAMPLE_TEXTURE2D(_SandTex, sampler_SandTex, wxz * 0.085).rgb;
                float3 sand = lerp(_WetSandColor.rgb, _SandColor.rgb, smoothstep(0.10, 1.35, y)) * lerp(float3(0.72, 0.72, 0.72), sandSample * 1.15, 0.75);

                float3 gNear = SAMPLE_TEXTURE2D(_GrassTex, sampler_GrassTex, wxz * 0.11).rgb;
                float3 gFar  = SAMPLE_TEXTURE2D(_GrassTex, sampler_GrassTex, wxz * 0.027 + float2(0.37, 0.61)).rgb;
                float3 grassTex = lerp(gNear, gFar, 0.42);
                float3 grassTint = lerp(_GrassColor.rgb, _GrassWarmColor.rgb, saturate(macro * 0.75 + IN.color.b * 0.30));
                float3 grass = grassTint * lerp(float3(0.55, 0.55, 0.55), grassTex * 1.55, 0.80);

                float grassBlend = smoothstep(1.30, 3.10, y + (macro - 0.5) * 1.15);
                float3 col = lerp(sand, grass, grassBlend);

                // Stratified Mediterranean limestone cliff on steep slopes & high peaks
                float rockSlope = 1.0 - smoothstep(0.62, 0.86, N.y);
                float highRock = smoothstep(40.0, 96.0, y + macro * 14.0) * 0.65;
                float2 cliffUV = float2((wxz.x + wxz.y) * 0.06, y * 0.10);
                float3 cliffTex = SAMPLE_TEXTURE2D(_CliffTex, sampler_CliffTex, cliffUV).rgb;
                float strata = sin(y * 0.95 + macro * 4.2) * 0.5 + 0.5;
                float3 rock = lerp(_RockDarkColor.rgb, _RockColor.rgb, strata * 0.62 + micro * 0.38) * lerp(float3(0.7, 0.7, 0.7), cliffTex * 1.25, 0.72);
                col = lerp(col, rock, saturate(max(rockSlope, highRock)));

                // Real Poly Haven cobblestone/hex paving on harbor quay, ramps & plazas
                float cobble = smoothstep(0.28, 0.68, max(IN.color.r, IN.color.g));
                if (cobble > 0.01)
                {
                    float3 stA = SAMPLE_TEXTURE2D(_StoneTex, sampler_StoneTex, wxz * 0.24).rgb;
                    float3 stB = SAMPLE_TEXTURE2D(_StoneTex, sampler_StoneTex, wxz * 0.06 + float2(0.21, 0.13)).rgb;
                    float3 stSample = lerp(stA, stB, 0.25);
                    float3 stone = _StonePathColor.rgb * lerp(float3(0.62, 0.62, 0.62), stSample * 1.35, 0.88) * (0.92 + macro * 0.14);
                    col = lerp(col, stone, cobble);
                }

                // Real shadow-receiving soft lighting with cool blue-lavender shadows
                float4 shadowCoord = TransformWorldToShadowCoord(IN.posWS);
                Light mainLight = GetMainLight(shadowCoord);
                float ndl = saturate(dot(N, mainLight.direction) * 0.55 + 0.45);
                float shadow = lerp(0.46, 1.0, mainLight.shadowAttenuation);
                float lightBand = smoothstep(0.22, 0.78, ndl * shadow);

                float3 shaded = col * lerp(_ShadowTint.rgb, float3(1.0, 0.98, 0.94), lightBand);
                float3 lit = shaded * lerp(float3(0.72, 0.76, 0.86), mainLight.color.rgb * 0.92, lightBand);

                // Gentle highlight roll-off prevents bleached white-yellow Linear blowouts on Android
                lit = lit / (lit * 0.35 + 1.0);
                lit = MixFog(clamp(lit, 0.0, 1.25), IN.fogCoord);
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
