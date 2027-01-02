Shader "Custom/StylizedArchitecture"
{
    // Painterly BotW/Mediterranean architectural shader for batched coastal towns.
    // Vertex color = base RGB material (plaster, stone, terracotta roof, wood, fabric awning).
    // uv.x > 0.5 marks emissive window/lantern panes (sky-blue glossy by day, warm amber glow at night).
    // uv.y carries grounding AO factor (0 at foundation -> 1 upper walls).
    Properties
    {
        _ShadowTint ("Cool Shadow Tint", Color) = (0.40, 0.46, 0.70, 1)
        _NightGlow  ("Window & Lantern Night Glow", Range(0, 2.5)) = 0.0
        _GlowColor  ("Warm Lantern Glow Color", Color) = (1.0, 0.74, 0.34, 1)
        _SkyReflect ("Day Window Sky Tint", Color) = (0.28, 0.54, 0.76, 1)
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
                float4 _ShadowTint;
                float  _NightGlow;
                float4 _GlowColor;
                float4 _SkyReflect;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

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

                // Emissive window panes & harbor lanterns (uv.x > 0.5)
                if (IN.uv.x > 0.5)
                {
                    float fres = pow(max(1.0 - saturate(dot(N, V)), 1e-4), 2.2);
                    float3 dayGlass = lerp(IN.color.rgb, _SkyReflect.rgb, 0.55 + fres * 0.35);
                    float3 colGlass = lerp(dayGlass, _GlowColor.rgb * (0.95 + _NightGlow * 0.65), saturate(_NightGlow * 0.72));
                    colGlass = MixFog(clamp(colGlass, 0.0, 4.0), IN.fogCoord);
                    return half4(colGlass, 1.0);
                }

                // Subtle procedural plaster grain & roof tile ripples (zero blurry UV stretch!)
                float grain = hash21(floor(IN.posWS.xz * 3.0 + IN.posWS.y * 2.2)) * 0.045 - 0.022;
                float roofRipple = (N.y > 0.35 && N.y < 0.94)
                    ? (sin(IN.posWS.x * 9.0 + IN.posWS.z * 9.0) * 0.045)
                    : 0.0;
                float3 baseCol = saturate(IN.color.rgb + grain + roofRipple);

                // Subtle contact ambient occlusion near ground base (uv.y = 0 at foundation -> 1 higher)
                float ao = lerp(0.76, 1.0, smoothstep(0.0, 0.40, saturate(IN.uv.y)));

                float4 shadowCoord = TransformWorldToShadowCoord(IN.posWS);
                Light mainLight = GetMainLight(shadowCoord);
                float ndl = saturate(dot(N, mainLight.direction) * 0.52 + 0.48);
                float sh = lerp(0.45, 1.0, mainLight.shadowAttenuation);
                float toon = smoothstep(0.26, 0.72, ndl * sh);

                // Cool blue-lavender shadows vs warm honey sunlit plaster
                float3 col = baseCol * ao * lerp(_ShadowTint.rgb, float3(1.0, 0.98, 0.94), toon);
                col *= lerp(float3(0.84, 0.88, 0.98), mainLight.color.rgb * 1.10, toon);

                // Gentle rim highlight on sunlit cornices & roof edges
                float rim = pow(max(1.0 - saturate(dot(N, V)), 1e-4), 3.5);
                col += mainLight.color.rgb * rim * 0.14 * toon;

                col = MixFog(clamp(col, 0.0, 4.0), IN.fogCoord);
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
