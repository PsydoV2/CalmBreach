// Weicher Rauchballen: Die Deckung folgt der Strecke, die der Blick durch das Ellipsoid zurücklegt. Kanten, Wände und die eigene Kamera schneiden deshalb
// nie hart hinein. Die groben Flächen des Netzes geben nur die Schattierung.
Shader "CalmBreach/Rauch"
{
    Properties
    {
        _Density ("Dichte je Meter", Range(0, 4)) = 1.15
        _Facet ("Flächen sichtbar", Range(0, 1)) = 0.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Seite", Float) = 2
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Tiefentest", Float) = 4
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Rauch"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull [_Cull]
            ZTest [_ZTest]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            float _Density, _Facet;

            UNITY_INSTANCING_BUFFER_START(Puff)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Tint)
            UNITY_INSTANCING_BUFFER_END(Puff)

            struct Input
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Middle
            {
                float4 position : SV_POSITION;
                float3 eye : TEXCOORD0;
                float3 ray : TEXCOORD1;
                float3 world : TEXCOORD2;
                nointerpolation half4 tint : TEXCOORD3;
            };

            Middle vert(Input input)
            {
                Middle o;
                UNITY_SETUP_INSTANCE_ID(input);
                o.world = TransformObjectToWorld(input.position.xyz);
                o.position = TransformWorldToHClip(o.world);
                // Im Raum des Ballens ist er eine Einheitskugel.
                o.eye = TransformWorldToObject(GetCameraPositionWS());
                o.ray = input.position.xyz - o.eye;
                float3 normal = TransformObjectToWorldNormal(input.normal);
                half shade = 1 + _Facet * (normal.y * 0.16 + normal.x * 0.05 - normal.z * 0.04);
                half4 tint = UNITY_ACCESS_INSTANCED_PROP(Puff, _Tint);
                o.tint = half4(tint.rgb * shade, tint.a);
                return o;
            }

            // Stammfunktion der Dichte 1 - r² entlang des Strahls
            float Sum(float t, float a, float b, float c) { return (1 - c) * t - b * t * t - a * t * t * t / 3; }

            half4 frag(Middle i) : SV_Target
            {
                float3 way = i.world - GetCameraPositionWS();
                float reach = length(way);
                float3 ray = i.ray / reach; // ein Meter Weg im Raum des Ballens
                float a = dot(ray, ray), b = dot(i.eye, ray), c = dot(i.eye, i.eye);
                float root = b * b - a * (c - 1);
                if (root <= 0) discard;
                root = sqrt(root);

                float depth = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.position)), _ZBufferParams);
                float wall = depth * reach / max(dot(way, GetViewForwardDir()), 0.001);
                float from = max((-b - root) / a, 0), to = min((-b + root) / a, wall);
                if (to <= from) discard;
                float smoke = Sum(to, a, b, c) - Sum(from, a, b, c);
                return half4(i.tint.rgb, 1 - exp(-_Density * i.tint.a * max(smoke, 0)));
            }
            ENDHLSL
        }
    }
}
