Shader "Custom/CoastalSky"
{
    // Painterly BotW/Ghibli-inspired procedural skybox for Unity 6.7 URP (mobile-safe, zero texture reads).
    Properties
    {
        _ZenithColor   ("Zenith Color", Color) = (0.14, 0.42, 0.88, 1)
        _MidColor      ("Mid Sky Color", Color) = (0.38, 0.68, 0.96, 1)
        _HorizonColor  ("Horizon Color", Color) = (0.78, 0.90, 0.99, 1)
        _GroundColor   ("Below Horizon Color", Color) = (0.28, 0.50, 0.72, 1)
        _SunColor      ("Sun Color", Color) = (1.0, 0.96, 0.82, 1)
        _SunDir        ("Sun Direction", Vector) = (0.45, 0.62, 0.64, 0)
        _MoonDir       ("Moon Direction", Vector) = (-0.45, 0.52, -0.72, 0)
        _CloudColor    ("Cloud Lit Color", Color) = (1.0, 0.98, 0.94, 1)
        _CloudShadow   ("Cloud Shadow Color", Color) = (0.58, 0.69, 0.86, 1)
        _CloudDensity  ("Cloud Density", Range(0, 1)) = 0.52
        _CloudSpeed    ("Cloud Speed", Float) = 0.012
        _NightFactor   ("Night Factor", Range(0, 1)) = 0.0
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            Name "CoastalSkyPass"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 posOS : POSITION;
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float3 dir   : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _ZenithColor;
                float4 _MidColor;
                float4 _HorizonColor;
                float4 _GroundColor;
                float4 _SunColor;
                float4 _SunDir;
                float4 _MoonDir;
                float4 _CloudColor;
                float4 _CloudShadow;
                float  _CloudDensity;
                float  _CloudSpeed;
                float  _NightFactor;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm3(float2 p)
            {
                float v = 0.0;
                float a = 0.52;
                v += a * vnoise(p); p *= 2.07; a *= 0.50;
                v += a * vnoise(p); p *= 2.13; a *= 0.50;
                v += a * vnoise(p);
                return v;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.posCS = TransformObjectToHClip(IN.posOS.xyz);
                OUT.dir = IN.posOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 d = normalize(IN.dir);
                float h = d.y;

                // 3-stop painterly sky gradient with soft atmospheric horizon band
                float3 sky = lerp(_HorizonColor.rgb, _MidColor.rgb, smoothstep(0.0, 0.28, saturate(h)));
                sky = lerp(sky, _ZenithColor.rgb, smoothstep(0.20, 0.85, saturate(h)));
                if (h < 0.0)
                    sky = lerp(_HorizonColor.rgb, _GroundColor.rgb, smoothstep(0.0, 0.35, -h));

                // Sun glow + crisp disc (guard pow bases >= 1e-4 for Vulkan/Mali SPIR-V safety)
                float3 sunD = normalize(_SunDir.xyz + float3(0.0, 1e-5, 0.0));
                float sunDot = saturate(dot(d, sunD));
                float sunSafe = max(sunDot, 1e-4);
                float sunHalo = pow(sunSafe, 7.0) * 0.42 + pow(sunSafe, 48.0) * 0.55;
                float sunDisc = smoothstep(0.9982, 0.9994, sunDot);
                float dayVis = 1.0 - _NightFactor;
                sky += _SunColor.rgb * (sunHalo * (0.45 + 0.55 * dayVis) + sunDisc * 1.65 * dayVis);

                // Moon disc + cool silver halo at dusk/night
                float3 moonD = normalize(_MoonDir.xyz + float3(0.0, 1e-5, 0.0));
                float moonDot = saturate(dot(d, moonD));
                float moonDisc = smoothstep(0.9986, 0.9995, moonDot);
                float moonHalo = pow(max(moonDot, 1e-4), 18.0) * 0.30;
                sky += float3(0.76, 0.84, 1.0) * (moonHalo + moonDisc * 1.15) * _NightFactor;

                // Twinkling procedural starfield (visible during dusk & night)
                if (_NightFactor > 0.05 && h > 0.04)
                {
                    float2 starUV = d.xz / (h + 0.25) * 42.0;
                    float2 cell = floor(starUV);
                    float rnd = hash21(cell);
                    float starMask = step(0.968, rnd);
                    float2 local = frac(starUV) - 0.5;
                    float dist = length(local);
                    float twinkle = 0.65 + 0.35 * sin(_Time.y * (2.0 + rnd * 4.0) + rnd * 40.0);
                    float star = (1.0 - smoothstep(0.02, 0.22, dist)) * starMask * twinkle;
                    sky += float3(0.92, 0.95, 1.0) * star * _NightFactor * smoothstep(0.04, 0.25, h) * 1.35;
                }

                // Painterly drifting Ghibli/BotW cumulus clouds
                if (h > 0.025)
                {
                    float2 cuv = d.xz / (h + 0.20) * 0.58 + float2(_Time.y * _CloudSpeed, _Time.y * _CloudSpeed * 0.35);
                    float n = fbm3(cuv);
                    float nShift = fbm3(cuv + sunD.xz * 0.14);
                    float thresh = lerp(0.72, 0.42, _CloudDensity);
                    float cloud = smoothstep(thresh, thresh + 0.16, n);
                    float lit = saturate(0.55 + (n - nShift) * 3.8 + pow(sunSafe, 3.0) * 0.35);
                    float3 cCol = lerp(_CloudShadow.rgb, _CloudColor.rgb, lit);
                    float fadeHorizon = smoothstep(0.025, 0.22, h);
                    sky = lerp(sky, cCol, cloud * fadeHorizon * 0.88);
                }

                return half4(clamp(sky, 0.0, 4.0), 1.0);
            }
            ENDHLSL
        }
    }
    FallBack "Skybox/Procedural"
}
