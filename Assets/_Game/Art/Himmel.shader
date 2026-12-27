// Himmel mit hohem Helligkeitsumfang: Verlauf, sehr helle Sonne oder Mond, Sterne und ziehende Wolken, die von der Sonne beschienen werden.
// Er beleuchtet nichts direkt, spiegelt sich aber über die Raumspiegelungen (Radiance) in allem, was glänzt.
Shader "CalmBreach/Himmel"
{
    Properties
    {
        _Top ("Oben", Color) = (0.4, 0.6, 0.85, 1)
        _Horizon ("Horizont", Color) = (1, 0.85, 0.65, 1)
        _DiscColor ("Sonne oder Mond", Color) = (1, 0.9, 0.7, 1)
        _DiscDir ("Richtung", Vector) = (0, 1, 0, 0)
        _DiscSize ("Größe in Grad", Float) = 2
        _Halo ("Schein", Range(0, 1)) = 0.4
        _Stars ("Sterne", Range(0, 1)) = 0
        _Clouds ("Bewölkung", Range(0, 1)) = 0.3
        _CloudColor ("Wolken", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Top, _Horizon, _DiscColor, _DiscDir, _CloudColor;
            float _DiscSize, _Halo, _Stars, _Clouds;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.dir = vertex.xyz;
                return o;
            }

            float hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                float a = hash(float3(i, 1)), b = hash(float3(i + float2(1, 0), 1));
                float c = hash(float3(i + float2(0, 1), 1)), d = hash(float3(i + 1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float puff(float2 p)
            {
                float sum = 0, power = 0.5;
                for (int o = 0; o < 6; o++)
                {
                    sum += noise(p) * power;
                    p = mul(float2x2(1.6, 1.2, -1.2, 1.6), p) + 7.3;
                    power *= 0.5;
                }
                return sum;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                float up = saturate(dir.y);
                float3 color = lerp(_Horizon.rgb, _Top.rgb, pow(up, 0.55));

                // Wolkendecke auf einer gedachten Ebene, zum Horizont hin verblasst sie im Dunst
                float3 disc = normalize(_DiscDir.xyz);
                float2 plane = dir.xz / (up + 0.12) * 0.9 + _Time.y * float2(0.004, 0.0015);
                float cover = puff(plane + puff(plane * 0.7) * 0.6);
                float cloud = smoothstep(1 - _Clouds - 0.12, 1 - _Clouds + 0.16, cover * 0.8 + 0.1) * smoothstep(0.02, 0.3, up);
                // Zur Sonne hin dünner heißt beleuchtet, dahinter liegt der eigene Schatten.
                float toward = puff(plane + disc.xz * 0.18 + puff(plane * 0.7) * 0.6);
                float lit = saturate(0.55 + (cover - toward) * 3.2);

                float3 grid = dir * 85;
                float3 cell = floor(grid);
                float lucky = hash(cell);
                float3 star = normalize(cell + 0.35 + 0.3 * float3(hash(cell + 3), hash(cell + 5), hash(cell + 9)));
                float glint = smoothstep(0.0021, 0.0008, length(dir - star)) * step(0.985, lucky) * (0.35 + 0.65 * hash(cell + 11));
                color += glint * _Stars * smoothstep(0.02, 0.25, up) * (1 - cloud);

                float angle = degrees(acos(clamp(dot(dir, disc), -1, 1)));
                float3 body = _CloudColor.rgb * lerp(0.62, 1.12, lit) + _DiscColor.rgb * _Halo * lit * exp(-angle * 0.035) * 0.55;
                color = lerp(color, body, cloud * 0.8);
                color += _DiscColor.rgb * _Halo * cloud * (1 - cloud) * exp(-angle * 0.09) * 2.4; // heller Saum vor der Sonne
                color += _DiscColor.rgb * _Halo * (exp(-angle * 0.12) * 0.55 + exp(-angle * 0.5) * 0.4);
                color = lerp(color, _DiscColor.rgb * lerp(1, 5, saturate(_Halo * 2.5)), smoothstep(_DiscSize + 0.12, _DiscSize - 0.12, angle) * (1 - cloud * 0.8) * _DiscColor.a);
                return float4(color, 1);
            }
            ENDCG
        }
    }
}
