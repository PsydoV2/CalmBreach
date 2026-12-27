// URP/Lit mit berechneter Oberfläche: Struktur, Rauheit und Verschattung aus Rauschen (SurfaceMixer), Licht durch Haut und Laub, echte Spiegelung auf glatten Böden.
Shader "CalmBreach/Oberflaeche"
{
    Properties
    {
        [MainTexture] _BaseMap ("Bild", 2D) = "white" {}
        [MainColor] _BaseColor ("Farbe", Color) = (1, 1, 1, 1)
        _Smoothness ("Glätte", Range(0, 1)) = 0.5
        _Metallic ("Metall", Range(0, 1)) = 0
        [NoScaleOffset] _Strukturen ("Strukturen", 2DArray) = "" {}
        _Struktur ("Ebene, je Meter, Tiefe, Strömung", Vector) = (0, 1, 0, 0)
        _Wirkung ("Rauheit, Farbe, Stück, Verschattung", Vector) = (0, 0, 0, 0)
        _Art ("Faser, Stück", Vector) = (0, 0, 0, 0)
        _Streufarbe ("Licht durch die Haut (A = von hinten)", Color) = (0, 0, 0, 0)
        _Cutoff ("Schwelle", Range(0, 1)) = 0.5
        _WorkflowMode ("Arbeitsweise", Float) = 1
        _SpecColor ("Glanzfarbe", Color) = (0.2, 0.2, 0.2)
        [HDR] _EmissionColor ("Leuchten", Color) = (0, 0, 0)
        _EmissionMap ("Leuchtbild", 2D) = "white" {}
        [HideInInspector] _BumpScale ("", Float) = 1
        [HideInInspector] _OcclusionStrength ("", Range(0, 1)) = 1
        _Surface ("", Float) = 0
        _Blend ("", Float) = 0
        _Cull ("Seite", Float) = 2
        [HideInInspector] _SrcBlend ("", Float) = 1
        [HideInInspector] _DstBlend ("", Float) = 0
        [HideInInspector] _ZWrite ("", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local_fragment _STREUUNG
            #pragma shader_feature_local_fragment _SPIEGEL
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_REFLECTION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _EXPOSURE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing
            #include "Oberflaeche.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            struct Stelle
            {
                Varyings lit;
                float3 ort : TEXCOORD8;
                float3 flaeche : TEXCOORD9;
                float3 faser : TEXCOORD10;
                float2 stueck : TEXCOORD11;
            };

            Stelle vert(Attributes input)
            {
                Stelle o;
                o.lit = LitPassVertex(input);
                UNITY_SETUP_INSTANCE_ID(input);
                o.ort = OrtInMetern(input.positionOS.xyz);
                o.flaeche = input.normalOS;
                o.faser = input.tangentOS.xyz;
                o.stueck = input.texcoord;
                return o;
            }

            #if defined(_SPIEGEL)
            TEXTURE2D(_SpiegelBild); SAMPLER(sampler_SpiegelBild);
            float4 _SpiegelEbene; // Ebene der laufenden Spiegelung in der Welt, Null = keine
            float _SpiegelStufen;
            #endif

            #if defined(_STREUUNG)
            /// Weiche Haut: Licht wandert ein Stück über die Schattengrenze, dünne Teile und Blätter leuchten von hinten durch.
            half3 Streuung(Light licht, half3 n, half3 blick)
            {
                half l = dot(n, licht.direction);
                half weich = saturate((l + 0.45) / 1.45);
                half ueber = max(0, weich * weich - saturate(l));
                half durch = pow(saturate(dot(blick, -normalize(licht.direction + n * 0.35))), 3) * _Streufarbe.a + saturate(-l) * _Streufarbe.a * 0.3;
                return licht.color * licht.distanceAttenuation * (ueber * lerp(0.35, 1, licht.shadowAttenuation) + durch * licht.shadowAttenuation);
            }
            #endif

            half4 frag(Stelle o) : SV_Target
            {
                Varyings input = o.lit;
                UNITY_SETUP_INSTANCE_ID(input);

                float3 normalOS;
                half ton, offen;
                Struktur(o.ort, o.flaeche, o.faser, o.stueck, normalOS, ton, offen);

                SurfaceData surfaceData;
                InitializeStandardLitSurfaceData(input.uv, surfaceData);
                half stueck = any(o.stueck) ? (o.stueck.x - 0.5) * 2 * _Wirkung.z : 0;
                surfaceData.albedo = saturate(surfaceData.albedo * (1 + ton * _Wirkung.y + stueck));
                surfaceData.smoothness = Glaette(ton);
                surfaceData.occlusion = offen;

                InputData inputData;
                InitializeInputData(input, half3(0, 0, 1), inputData);
                half3 eben = inputData.normalWS;
                inputData.normalWS = TransformObjectToWorldNormal(normalOS);
                InitializeBakedGIData(input, inputData);

                half4 color = UniversalFragmentPBR(inputData, surfaceData, IsSpecularSetup(), UseSpecularHighlights(), UseAlphaPremultiply(),
                    false, ReceiveShadows(), IsSurfaceTypeTransparent(), UseEnvironmentReflections());

                #if defined(_STREUUNG)
                {
                    half4 shadowMask = CalculateShadowMask(inputData);
                    AmbientOcclusionFactor ao = CreateAmbientOcclusionFactor(inputData, surfaceData, false);
                    half3 fremd = Streuung(GetMainLight(inputData, shadowMask, ao, true, false), inputData.normalWS, inputData.viewDirectionWS);
                    #if defined(_ADDITIONAL_LIGHTS)
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        fremd += Streuung(GetAdditionalLight(lightIndex, inputData, shadowMask, ao, true, false), inputData.normalWS, inputData.viewDirectionWS);
                    LIGHT_LOOP_END
                    #endif
                    color.rgb += fremd * _Streufarbe.rgb * surfaceData.albedo;
                }
                #endif

                #if defined(_SPIEGEL)
                // Liegt die Fläche in der Spiegelebene, ersetzt das gespiegelte Bild die grobe Umgebung.
                if (dot(eben, _SpiegelEbene.xyz) > 0.95 && abs(dot(_SpiegelEbene.xyz, inputData.positionWS) + _SpiegelEbene.w) < 0.05)
                {
                    BRDFData brdf = InitializeBRDFData(surfaceData, IsSpecularSetup(), false);
                    half3 blick = inputData.viewDirectionWS, umkehr = reflect(-blick, inputData.normalWS);
                    float2 uv = inputData.normalizedScreenSpaceUV + mul((float3x3)UNITY_MATRIX_V, inputData.normalWS - eben).xy * 0.12;
                    uv.x = 1 - uv.x; // die Spiegelkamera sieht seitenverkehrt
                    half3 bild = SAMPLE_TEXTURE2D_LOD(_SpiegelBild, sampler_SpiegelBild, uv, brdf.perceptualRoughness * _SpiegelStufen).rgb;
                    half kante = Pow4(1 - saturate(dot(inputData.normalWS, blick)));
                    half3 grob = GlossyEnvironmentReflection(umkehr, inputData.positionWS, brdf.perceptualRoughness, 1, inputData.normalizedScreenSpaceUV, true);
                    AmbientOcclusionFactor ao = CreateAmbientOcclusionFactor(inputData, surfaceData, false);
                    color.rgb = max(0, color.rgb + EnvironmentBRDFSpecular(brdf, kante) * (bild - grob) * ao.indirectAmbientOcclusion);
                }
                #endif

                color.rgb = ClampExposed(inputData.preExposureMultiplier * BlendDistanceFog(color.rgb, input.positionCS));
                color.a = OutputAlpha(color.a, IsSurfaceTypeTransparent());
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Oberflaeche.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #include "Oberflaeche.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        // Struktur und Glätte für Umgebungsverdeckung und Spiegelungen im Bildraum
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _WRITE_SMOOTHNESS
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing
            #include "Oberflaeche.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"

            struct Eingabe
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Stelle
            {
                float4 positionCS : SV_POSITION;
                float3 ort : TEXCOORD0;
                float3 flaeche : TEXCOORD1;
                float3 faser : TEXCOORD2;
                float2 stueck : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Stelle vert(Eingabe input)
            {
                Stelle o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.ort = OrtInMetern(input.positionOS.xyz);
                o.flaeche = input.normalOS;
                o.faser = input.tangentOS.xyz;
                o.stueck = input.texcoord;
                return o;
            }

            half4 frag(Stelle o) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(o);
                float3 normalOS;
                half ton, offen;
                Struktur(o.ort, o.flaeche, o.faser, o.stueck, normalOS, ton, offen);
                half4 ausgabe = half4(PackNormalWSToTexture(TransformObjectToWorldNormal(normalOS)), 0);
                #if defined(_WRITE_SMOOTHNESS)
                ausgabe.a = Glaette(ton);
                #endif
                return ausgabe;
            }
            ENDHLSL
        }

        Pass
        {
            Name "MotionVectors"
            Tags { "LightMode" = "MotionVectors" }
            ColorMask RG
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 4.5
            #include "Oberflaeche.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/Utils/ObjectMotionVectors.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
