// Sichtbares Licht in der Luft: Der Blick läuft in Schritten durch den Raum und sammelt Sonne und Lampen, wo kein Schatten liegt.
// Gerechnet wird in halber Auflösung, der zweite Durchgang legt das Ergebnis tiefenrichtig über das Bild.
Shader "CalmBreach/Lichtnebel"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off

        HLSLINCLUDE
        #pragma target 4.5
        ENDHLSL

        Pass
        {
            Name "Sammeln"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float4 _Nebel; // Dichte je Meter, Reichweite, Vorwärtsstreuung, Schritte

            // Wie viel Licht in Blickrichtung umgelenkt wird, 1 = gleichmäßig nach allen Seiten
            float Lenkung(float c)
            {
                float g = _Nebel.z;
                return (1 - g * g) / pow(max(1 + g * g - 2 * g * c, 0.02), 1.5);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord;
                float raw = SampleSceneDepth(uv);
                float3 auge = GetCameraPositionWS(), weg = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP) - auge;
                float weit = length(weg);
                float3 blick = weg / max(weit, 1e-4);
                float ziel = min(weit, _Nebel.y);
                int stufen = (int)_Nebel.w;
                float versatz = InterleavedGradientNoise(i.positionCS.xy, 0);

                Light sonne = GetMainLight();
                float3 summe = 0;
                float sonnenlenkung = Lenkung(dot(blick, sonne.direction));
                for (int s = 0; s < stufen; s++)
                {
                    // Vorn dichter als hinten
                    float a = (s + versatz) / stufen, t = ziel * a * a, breit = ziel * 2 * a / stufen;
                    float3 ort = auge + blick * t;
                    float frei = exp(-_Nebel.x * t) * breit;
                    half schatten = SampleMainLightRealtimeShadow(TransformWorldToShadowCoord(ort, false), false);
                    summe += sonne.color * (sonnenlenkung * schatten * (1 - GetMainLightShadowFade(ort)) * frei);
                }
                #if defined(_ADDITIONAL_LIGHTS)
                int grob = max(4, stufen / 3);
                InputData inputData = (InputData)0;
                inputData.normalizedScreenSpaceUV = uv;
                uint pixelLightCount = GetAdditionalLightsCount();
                for (int g = 0; g < grob; g++)
                {
                    float a = (g + versatz) / grob, t = ziel * a * a, breit = ziel * 2 * a / grob;
                    inputData.positionWS = auge + blick * t;
                    float3 hier = 0;
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light licht = GetAdditionalLight(lightIndex, inputData.positionWS, half4(1, 1, 1, 1), true);
                        // Direkt an der Lampe wäre es unendlich hell.
                        hier += licht.color * (min(licht.distanceAttenuation, 1.2) * licht.shadowAttenuation * Lenkung(dot(blick, licht.direction)));
                    LIGHT_LOOP_END
                    summe += hier * exp(-_Nebel.x * t) * breit;
                }
                #endif
                return half4(min(summe * _Nebel.x * 0.25, 4), min(LinearEyeDepth(raw, _ZBufferParams), 500));
            }
            ENDHLSL
        }

        Pass
        {
            Name "Auflegen"
            Blend One One, Zero One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            half4 frag(Varyings i) : SV_Target
            {
                float tiefe = LinearEyeDepth(SampleSceneDepth(i.texcoord), _ZBufferParams);
                float2 punkt = _BlitTexture_TexelSize.xy, mitte = i.texcoord;
                float3 summe = 0;
                float gewicht = 1e-4;
                // Vier mal vier Nachbarn glätten das Raster, nur gleiche Tiefen zählen voll.
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 4; x++)
                    {
                        half4 probe = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, mitte + (float2(x, y) - 1.5) * punkt, 0);
                        float w = 1 / (0.02 + abs(probe.a - tiefe) / max(tiefe, 0.1));
                        summe += probe.rgb * w;
                        gewicht += w;
                    }
                return half4(summe / gewicht, 0);
            }
            ENDHLSL
        }
    }
}
