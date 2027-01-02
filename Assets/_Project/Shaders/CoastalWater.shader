Shader "Custom/CoastalWater"
{
    // Upgraded BotW-style coastal water (adapted from postadelmaga/laspeza ToonWater.shader with friend permission).
    // Opaque, zero _CameraDepthTexture cost for smooth Android Mali-G57 performance!
    // Expects vertex color.r = shore depth (0 at beach/quay -> 1 deep open sea).
    Properties
    {
        _ShallowColor ("Shallow Turquoise", Color) = (0.14, 0.82, 0.80, 1)
        _MidColor     ("Lagoon Teal", Color) = (0.04, 0.48, 0.72, 1)
        _DeepColor    ("Deep Sapphire", Color) = (0.02, 0.16, 0.48, 1)
        _FoamColor    ("Foam Color", Color) = (0.95, 0.99, 1.0, 1)
        _HorizonColor ("Horizon Tint", Color) = (0.62, 0.85, 0.98, 1)
        _ShadowTint   ("Shadow Tint", Color) = (0.10, 0.16, 0.38, 1)
        _WaveSpeed    ("Wave Speed", Float) = 1.15
        _WaveHeight   ("Wave Height", Float) = 0.22
        _FoamScale    ("Foam Scale", Float) = 14.0
        _SpecPower    ("Specular Power", Float) = 92.0
        _SpecStrength ("Specular Strength", Range(0, 1)) = 0.72
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+5" }
        LOD 200

        Pass
        {
            Name "CoastalWaterForward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 posOS : POSITION;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 posCS    : SV_POSITION;
                float3 posWS    : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float  fogCoord : TEXCOORD2;
                float  depth01  : TEXCOORD3;
                float  waveH    : TEXCOORD4;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _MidColor;
                float4 _DeepColor;
                float4 _FoamColor;
                float4 _HorizonColor;
                float4 _ShadowTint;
                float  _WaveSpeed;
                float  _WaveHeight;
                float  _FoamScale;
                float  _SpecPower;
                float  _SpecStrength;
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
                float depth01 = saturate(IN.color.r);
                float amp = _WaveHeight * lerp(0.28, 1.0, depth01);
                float t = _Time.y * _WaveSpeed;

                float p1 = ws.x * 0.14 + ws.z * 0.19 + t * 1.15;
                float p2 = -ws.x * 0.23 + ws.z * 0.11 + t * 1.55;
                float p3 = ws.x * 0.37 + ws.z * 0.41 + t * 2.10;

                float h = (sin(p1) * 0.50 + sin(p2) * 0.32 + sin(p3) * 0.18) * amp;
                ws.y += h;

                float dHx = (cos(p1) * 0.50 * 0.14 - cos(p2) * 0.32 * 0.23 + cos(p3) * 0.18 * 0.37) * amp;
                float dHz = (cos(p1) * 0.50 * 0.19 + cos(p2) * 0.32 * 0.11 + cos(p3) * 0.18 * 0.41) * amp;
                float3 nrm = normalize(float3(-dHx, 1.0, -dHz));

                OUT.posWS = ws;
                OUT.posCS = TransformWorldToHClip(ws);
                OUT.normalWS = nrm;
                OUT.fogCoord = ComputeFogFactor(OUT.posCS.z);
                OUT.depth01 = depth01;
                OUT.waveH = h / max(amp, 0.001);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                Light mainLight = GetMainLight();
                float3 N = normalize(IN.normalWS);
                float3 L = normalize(mainLight.direction);
                float3 V = normalize(GetWorldSpaceViewDir(IN.posWS));

                // Micro ripple perturbation for crisp glittering highlights
                float t = _Time.y * 0.45;
                float n1 = vnoise(IN.posWS.xz * 0.28 + float2(t, t * 0.7));
                float n2 = vnoise(IN.posWS.xz * 0.53 - float2(t * 0.8, -t * 0.4));
                N = normalize(N + float3((n1 - 0.5) * 0.16, 0.0, (n2 - 0.5) * 0.16));

                // 3-stop tropical turquoise -> teal -> sapphire depth gradient
                float d = IN.depth01;
                float3 baseCol = lerp(_ShallowColor.rgb, _MidColor.rgb, smoothstep(0.0, 0.32, d));
                baseCol = lerp(baseCol, _DeepColor.rgb, smoothstep(0.24, 0.88, d));

                // Dual-layer animated caustics shimmering across shallow cove floor
                float shallowMask = 1.0 - smoothstep(0.02, 0.55, d);
                float cA = vnoise(IN.posWS.xz * 0.75 + float2(t * 0.65, -t * 0.5));
                float cB = vnoise(IN.posWS.xz * 0.88 - float2(t * 0.45, t * 0.7));
                float caustics = smoothstep(0.58, 0.88, 1.0 - abs(cA - cB) * 2.4) * shallowMask;
                baseCol += _FoamColor.rgb * caustics * 0.28;

                // Soft stepped painterly light + cool tinted shadow
                float ndl = saturate(dot(N, L) * 0.5 + 0.5);
                float toon = smoothstep(0.32, 0.68, ndl);
                float3 col = lerp(baseCol * lerp(_ShadowTint.rgb * 1.45, float3(1,1,1), 0.28), baseCol * 1.08, toon);

                // Fresnel horizon sky reflection
                float fresnel = pow(max(1.0 - saturate(dot(N, V)), 1e-4), 3.2);
                col = lerp(col, _HorizonColor.rgb, fresnel * 0.58);

                // Sparkling sun glitter path
                float3 H = normalize(L + V + float3(0.0, 1e-5, 0.0));
                float ndh = max(saturate(dot(N, H)), 1e-4);
                float spec = pow(ndh, max(_SpecPower, 1.0));
                float specSoft = smoothstep(0.28, 0.62, spec);
                col += mainLight.color.rgb * (specSoft * _SpecStrength + pow(ndh, 18.0) * 0.14);

                // Animated double-ring shoreline surf foam + wave crest flecks
                float ft = _Time.y * 0.9;
                float foamNoise = vnoise(IN.posWS.xz * (_FoamScale * 0.04) + float2(ft * 0.35, ft * 0.22));
                float shoreEdge = 1.0 - smoothstep(0.0, 0.11, d);
                float waveRing = smoothstep(0.45, 0.85, sin((d * 34.0 - ft * 2.6) + foamNoise * 3.5)) * (1.0 - smoothstep(0.03, 0.24, d));
                float crestFoam = smoothstep(0.54, 0.82, IN.waveH * 0.65 + foamNoise * 0.55) * smoothstep(0.18, 0.65, d) * 0.42;
                float foamMask = saturate(shoreEdge * 0.92 + waveRing * 0.68 + crestFoam);
                col = lerp(col, _FoamColor.rgb * lerp(0.76, 1.04, toon), foamMask * 0.82);

                col = MixFog(clamp(col, 0.0, 4.0), IN.fogCoord);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
