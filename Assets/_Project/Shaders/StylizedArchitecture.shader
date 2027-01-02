Shader "Custom/StylizedArchitecture"
{
    // Upgraded Mediterranean architectural shader for Unity 6.7 URP (mobile-safe, zero extra draw calls).
    // Samples real Poly Haven stucco plaster texture in world space + renders deep cross-mullioned windows
    // (sky reflection + interior depth by day, warm honey-amber glowing panes at dusk/night) + soft roll-off.
    Properties
    {
        _PlasterTex ("Plaster Detail Albedo", 2D) = "white" {}
        _ShadowTint ("Cool Shadow Tint", Color) = (0.34, 0.41, 0.62, 1)
        _NightGlow  ("Window & Lantern Night Glow", Range(0, 2.5)) = 0.0
        _GlowColor  ("Warm Lantern Glow Color", Color) = (1.0, 0.72, 0.32, 1)
        _SkyReflect ("Day Window Sky Tint", Color) = (0.20, 0.38, 0.56, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Name "StylizedArchForward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_PlasterTex); SAMPLER(sampler_PlasterTex);

            struct Attributes
            {
                float4 posOS    : POSITION;
                float3 normalOS : NORMAL;
                float2 uv       : TEXCOORD0;
                float4 color    : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS    : SV_POSITION;
                float3 posWS    : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv       : TEXCOORD2;
                float4 color    : TEXCOORD3;
                float  fogCoord : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _PlasterTex_ST;
                float4 _ShadowTint;
                float  _NightGlow;
                float4 _GlowColor;
                float4 _SkyReflect;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                float3 ws = TransformObjectToWorld(IN.posOS.xyz);
                OUT.posWS = ws;
                OUT.posCS = TransformWorldToHClip(ws);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                OUT.fogCoord = ComputeFogFactor(OUT.posCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.posWS));

                // Detailed cross-mullioned windows & glowing lanterns (uv.x > 0.5)
                if (IN.uv.x > 0.5 && IN.uv.x < 0.81)
                {
                    // Local pseudo-depth interior gradient + crisp white/cream wooden window frame & mullions!
                    float2 fuv = frac(float2((IN.posWS.x + IN.posWS.z) * 0.92, IN.posWS.y * 0.72));
                    float borderX = step(fuv.x, 0.08) + step(0.92, fuv.x);
                    float borderY = step(fuv.y, 0.07) + step(0.93, fuv.y);
                    float mullion = step(abs(fuv.x - 0.5), 0.035) + step(abs(fuv.y - 0.54), 0.035);
                    float frameMask = saturate(borderX + borderY + mullion);

                    float fres = pow(max(1.0 - saturate(dot(N, V)), 1e-4), 2.4);
                    float depthGrad = lerp(0.28, 0.85, saturate(IN.uv.y));
                    float3 interiorDay = lerp(float3(0.05, 0.09, 0.14), _SkyReflect.rgb * depthGrad, 0.38 + fres * 0.48);
                    float3 interiorNight = _GlowColor.rgb * (0.85 + _NightGlow * 0.55) * lerp(0.65, 1.15, fuv.y);
                    float3 paneCol = lerp(interiorDay, interiorNight, saturate(_NightGlow * 0.68));
                    float3 frameCol = lerp(float3(0.58, 0.54, 0.48), float3(0.32, 0.30, 0.28), saturate(_NightGlow * 0.45));
                    float3 outGlass = lerp(paneCol, frameCol, frameMask * 0.92);
                    outGlass = MixFog(clamp(outGlass, 0.0, 1.35), IN.fogCoord);
                    return half4(outGlass, 1.0);
                }

                // Pure warm lantern bulbs / beacons / fountain shimmer (uv.x >= 0.81)
                if (IN.uv.x >= 0.81)
                {
                    float3 lampCol = lerp(IN.color.rgb * 0.95, _GlowColor.rgb * (1.05 + _NightGlow * 0.55), saturate(_NightGlow * 0.72));
                    lampCol = MixFog(clamp(lampCol, 0.0, 1.6), IN.fogCoord);
                    return half4(lampCol, 1.0);
                }

                // World-space box projection of real Poly Haven stucco plaster texture (zero UV stretch!)
                float3 absN = abs(N);
                float2 wuv = (absN.y > 0.65) ? IN.posWS.xz * 0.22
                           : (absN.x > 0.65) ? IN.posWS.zy * 0.22
                                             : IN.posWS.xy * 0.22;
                float3 plasterSample = SAMPLE_TEXTURE2D(_PlasterTex, sampler_PlasterTex, wuv).rgb;
                float roofRipple = (N.y > 0.30 && N.y < 0.90)
                    ? (sin(IN.posWS.x * 11.0 + IN.posWS.z * 11.0) * 0.065)
                    : 0.0;
                // Keep albedo well-balanced (avoid blown-out pure white stucco in Linear color space!)
                float3 baseCol = saturate(IN.color.rgb * 0.74 * lerp(float3(0.76, 0.76, 0.76), plasterSample * 1.18, 0.70) + roofRipple);

                // Subtle contact ambient occlusion near ground base (uv.y = 0 at foundation -> 1 upper walls)
                float ao = lerp(0.68, 1.0, smoothstep(0.0, 0.42, saturate(IN.uv.y)));

                float4 shadowCoord = TransformWorldToShadowCoord(IN.posWS);
                Light mainLight = GetMainLight(shadowCoord);
                float ndl = saturate(dot(N, mainLight.direction) * 0.52 + 0.48);
                float sh = lerp(0.45, 1.0, mainLight.shadowAttenuation);
                float toon = smoothstep(0.24, 0.74, ndl * sh);

                // Cool blue-lavender shadows vs warm sunlit plaster
                float3 col = baseCol * ao * lerp(_ShadowTint.rgb, float3(1.0, 0.97, 0.92), toon);
                col *= lerp(float3(0.72, 0.78, 0.90), mainLight.color.rgb * 0.94, toon);

                // Soft sunlit rim highlight on cornices & roof edges
                float rim = pow(max(1.0 - saturate(dot(N, V)), 1e-4), 3.6);
                col += mainLight.color.rgb * rim * 0.08 * toon;

                // Gentle highlight roll-off prevents bleached flat-white facades!
                col = col / (col * 0.38 + 1.0);
                col = MixFog(clamp(col, 0.0, 1.25), IN.fogCoord);
                return half4(col, 1.0);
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
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V SV(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); o.p = TransformObjectToHClip(i.p.xyz); return o; }
            half4 SF(V i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
