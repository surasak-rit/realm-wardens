// Realm Wardens — chibi toon shader (CharacterArt-Chibi 8.3).
// Vertex color rgb = baked albedo (player tint already multiplied in), alpha = region id / 15 (9 = emissive).
// uv1.x = fake ambient occlusion. Two-band toon light with a cool shadow tint, soft rim, main-light shadows.
// Every material property lives in UnityPerMaterial, so all characters batch with the SRP Batcher.
Shader "RealmWardens/ChibiToon"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.478, 0.525, 0.722, 1)
        _ShadowStrength ("Shadow Strength", Range(0, 1)) = 0.55
        _BandCenter ("Light Band Center", Range(-1, 1)) = 0.05
        _BandSoftness ("Light Band Softness", Range(0.001, 0.5)) = 0.05
        _RimPower ("Rim Power", Range(0.5, 8)) = 4
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.25
        _EmissiveBoost ("Emissive Boost", Range(1, 4)) = 2
        _AOStrength ("AO Strength", Range(0, 1)) = 1
        _HitFlashColor ("Hit Flash Color", Color) = (1, 1, 1, 1)
        _HitFlash ("Hit Flash", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _ShadowTint;
            half _ShadowStrength;
            half _BandCenter;
            half _BandSoftness;
            half _RimPower;
            half _RimStrength;
            half _EmissiveBoost;
            half _AOStrength;
            half4 _HitFlashColor;
            half _HitFlash;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv1 : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                half2 aoFog : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.color = input.color;
                // Meshes without uv1 read 0: treat that as "no occlusion".
                half ao = input.uv1.x > 0.0 ? input.uv1.x : 1.0;
                o.aoFog = half2(ao, ComputeFogFactor(pos.positionCS.z));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half ndl = dot(n, light.direction);
                half lit = smoothstep(_BandCenter - _BandSoftness, _BandCenter + _BandSoftness, ndl) * light.shadowAttenuation;

                half3 albedo = i.color.rgb * _BaseColor.rgb;
                half3 shade = albedo * lerp(half3(1, 1, 1), _ShadowTint.rgb, _ShadowStrength);
                half3 color = lerp(shade, albedo * max(light.color, half3(0.6, 0.6, 0.6)), lit);
                color *= lerp(1.0h, i.aoFog.x, _AOStrength);

                half3 viewDir = GetWorldSpaceNormalizeViewDir(i.positionWS);
                // Warm white rim on the lit side only.
                half rim = pow(1.0h - saturate(dot(n, viewDir)), _RimPower) * _RimStrength * lit;
                color += rim * half3(1.0h, 0.96h, 0.9h);

                half region = round(i.color.a * 15.0h);
                if (abs(region - 9.0h) < 0.5h) color = albedo * _EmissiveBoost;

                color = lerp(color, _HitFlashColor.rgb, _HitFlash);
                color = MixFog(color, i.aoFog.y);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 ShadowVert(ShadowAttributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return positionCS;
            }

            half4 ShadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct DepthAttributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 DepthVert(DepthAttributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformObjectToHClip(input.positionOS.xyz);
            }

            half DepthFrag() : SV_Target { return 0; }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
