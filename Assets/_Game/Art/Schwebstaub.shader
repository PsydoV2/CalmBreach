// Staubkörnchen, die um die Kamera schweben. Man sieht sie nur, wo Sonne oder Lampen sie treffen.
Shader "CalmBreach/Schwebstaub"
{
    Properties
    {
        _Kasten ("Kantenlänge des Raums um die Kamera", Float) = 7
        _Korn ("Größe eines Korns", Float) = 0.0022
        _Staerke ("Helligkeit", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _Kasten, _Korn, _Staerke;
            CBUFFER_END

            struct Middle
            {
                float4 position : SV_POSITION;
                float2 ecke : TEXCOORD0;
                float3 world : TEXCOORD1;
                half kraft : TEXCOORD2;
            };

            // position = Platz im Kasten (0 bis 1), uv = Ecke des Vierecks
            Middle vert(float4 platz : POSITION, float2 ecke : TEXCOORD0)
            {
                Middle o;
                float3 s = platz.xyz, auge = GetCameraPositionWS();
                float t = _Time.y;
                float3 treiben = float3(sin(t * 0.11 + s.y * 40), sin(t * 0.07 + s.z * 50) - t * 0.05, cos(t * 0.09 + s.x * 45)) * 0.12
                    + float3(sin(t * 0.53 + s.z * 90), cos(t * 0.41 + s.x * 80), sin(t * 0.47 + s.y * 70)) * 0.018;
                o.world = auge + (frac(s + (treiben - auge) / _Kasten) - 0.5) * _Kasten;
                float3 weg = o.world - auge;
                float weit = length(weg);
                float korn = _Korn * (0.5 + 1.3 * frac(s.x * 91.7 + s.z * 37.3));
                // Nie kleiner als gut ein Bildpunkt, sonst flimmert es. Dafür wird es in der Ferne blasser.
                float punkt = weit * 1.5 / (UNITY_MATRIX_P._m11 * _ScreenParams.y);
                float gross = max(korn, punkt);
                float3 rechts = UNITY_MATRIX_V[0].xyz, hoch = UNITY_MATRIX_V[1].xyz;
                o.position = TransformWorldToHClip(o.world + (rechts * ecke.x + hoch * ecke.y) * gross);
                o.ecke = ecke;
                o.kraft = saturate(korn * korn / (gross * gross) * 1.6) * smoothstep(0.25, 0.9, weit) * smoothstep(0.5, 0.36, weit / _Kasten) * _Staerke;
                return o;
            }

            half4 frag(Middle i) : SV_Target
            {
                half rund = saturate(1 - dot(i.ecke, i.ecke));
                float3 blick = normalize(i.world - GetCameraPositionWS());
                Light sonne = GetMainLight(TransformWorldToShadowCoord(i.world, false), true, false);
                half3 licht = sonne.color * sonne.shadowAttenuation * (0.35 + 1.4 * pow(saturate(dot(blick, sonne.direction)), 4));
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.position);
                inputData.positionWS = i.world;
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light lampe = GetAdditionalLight(lightIndex, i.world, half4(1, 1, 1, 1), true);
                    licht += lampe.color * (min(lampe.distanceAttenuation, 2) * lampe.shadowAttenuation * 0.3);
                LIGHT_LOOP_END
                #endif
                return half4(licht * (rund * rund * i.kraft), 0);
            }
            ENDHLSL
        }
    }
}
