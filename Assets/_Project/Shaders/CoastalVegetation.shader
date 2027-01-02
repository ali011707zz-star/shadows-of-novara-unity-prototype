Shader "Custom/CoastalVegetation"
{
    // Upgraded BotW-style vegetation shader (adapted from postadelmaga/laspeza ToonVegetation.shader with friend permission).
    // Supports per-vertex colors, real shadows, warm sun subsurface backlighting, rim light & dual breeze sway.
    Properties
    {
        _ShadowTint   ("Cool Shadow Tint", Color) = (0.28, 0.40, 0.56, 1)
        _RimStrength  ("Rim Strength", Range(0, 1)) = 0.42
        _SssStrength  ("Sun Backlight Glow", Range(0, 1)) = 0.48
        _WindSpeed    ("Wind Speed", Float) = 1.35
        _WindStrength ("Wind Strength", Float) = 0.16
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 150

        Pass
        {
            Name "CoastalVegForward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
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
                float4 color    : TEXCOORD2;
                float  sway01   : TEXCOORD3;
                float  fogCoord : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _ShadowTint;
                float  _RimStrength;
                float  _SssStrength;
                float  _WindSpeed;
                float  _WindStrength;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                float3 ws = TransformObjectToWorld(IN.posOS.xyz);

                // uv.y = 0 at trunk root -> 1 at swaying canopy tips / flower tops
                float sway = saturate(IN.uv.y);
                float ph = _Time.y * _WindSpeed + ws.x * 0.21 + ws.z * 0.15;
                ws.x += (sin(ph) + sin(ph * 2.9 + ws.y) * 0.22) * _WindStrength * sway;
                ws.z += sin(ph * 1.35 + 1.4) * _WindStrength * 0.55 * sway;

                OUT.posWS = ws;
                OUT.posCS = TransformWorldToHClip(ws);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.color = IN.color;
                OUT.sway01 = sway;
                OUT.fogCoord = ComputeFogFactor(OUT.posCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.posWS));

                float4 shadowCoord = TransformWorldToShadowCoord(IN.posWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = normalize(mainLight.direction);

                float ndl = saturate(dot(N, L) * 0.5 + 0.5);
                float sh = lerp(0.50, 1.0, mainLight.shadowAttenuation);
                float toon = smoothstep(0.28, 0.72, ndl * sh);

                float3 baseCol = IN.color.rgb * (0.90 + IN.sway01 * 0.18);
                float3 col = baseCol * lerp(_ShadowTint.rgb, float3(1.02, 1.0, 0.92), toon);

                // Warm subsurface backlighting when looking through canopy toward the sun
                float sss = pow(max(saturate(dot(-V, L)), 1e-4), 2.8) * IN.sway01;
                col += mainLight.color.rgb * baseCol * sss * _SssStrength;

                // Crisp atmospheric rim light
                float rim = pow(max(1.0 - saturate(dot(N, V)), 1e-4), 2.8);
                col += mainLight.color.rgb * rim * _RimStrength * (0.35 + 0.65 * toon) * 0.45;

                col *= lerp(float3(0.84, 0.90, 0.98), mainLight.color.rgb * 1.06, toon);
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
