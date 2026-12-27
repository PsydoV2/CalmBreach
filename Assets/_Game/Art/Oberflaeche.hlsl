// Eigene Werte und die Berechnung der Struktur für Oberflaeche.shader. Der Rest kommt unverändert aus URP/Lit.
#ifndef CALM_OBERFLAECHE_INCLUDED
#define CALM_OBERFLAECHE_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/DebugMipmapStreamingMacros.hlsl"

// LitInput.hlsl legt alle Werte des Materials in einen festen Block. Dieses Makro ist sein letzter Eintrag, hier hängen die eigenen Werte an.
#undef UNITY_TEXTURE_STREAMING_DEBUG_VARS
#define UNITY_TEXTURE_STREAMING_DEBUG_VARS \
    float4 _Struktur; float4 _Wirkung; float4 _Art; float4 _Streufarbe; \
    float4 unity_MipmapStreaming_DebugTex_ST; float4 unity_MipmapStreaming_DebugTex_TexelSize; \
    float4 unity_MipmapStreaming_DebugTex_MipInfo; float4 unity_MipmapStreaming_DebugTex_StreamInfo
#include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"

TEXTURE2D_ARRAY(_Strukturen); SAMPLER(sampler_Strukturen);

/// Ort im Raum des Teils, in Metern. So wandert die Struktur mit Türen, Waffen und Figuren mit.
float3 OrtInMetern(float3 positionOS)
{
    float4x4 m = GetObjectToWorldMatrix();
    return positionOS * float3(length(m._m00_m10_m20), length(m._m01_m11_m21), length(m._m02_m12_m22));
}

/// Struktur einer ebenen Fläche. Alle Formen im Spiel haben harte Flächen, deshalb genügt je Fläche eine Projektion statt dreier.
/// faser = Richtung der längsten Seite des Teils (Tangente), stueck = Zufallswert des Teils (Texturkoordinate).
void Struktur(float3 ort, float3 flaeche, float3 faser, float2 stueck, out float3 normalOS, out half ton, out half offen)
{
    float3 n = normalize(flaeche);
    bool wand = abs(n.y) < 0.75;
    float3 quer = wand ? normalize(cross(float3(0, 1, 0), n)) : float3(1, 0, 0);
    if (_Art.x > 0.5)
    {
        float3 lang = dot(faser, faser) > 0.25 ? faser : wand ? float3(0, 1, 0) : float3(1, 0, 0);
        lang -= n * dot(lang, n);
        if (dot(lang, lang) > 0.2) quer = lang; // sonst Hirnholz
    }
    float3 t = normalize(quer - n * dot(quer, n)), b = cross(n, t);
    float2 uv = float2(dot(ort, t), dot(ort, b)) * _Struktur.y + stueck * _Art.y * 7.3;
    float2 strom = float2(0.8, 0.6) * (_Time.y * _Struktur.w);
    half4 fein = SAMPLE_TEXTURE2D_ARRAY(_Strukturen, sampler_Strukturen, uv + strom, _Struktur.x);
    half4 grob = SAMPLE_TEXTURE2D_ARRAY(_Strukturen, sampler_Strukturen, uv * 0.137 + 0.41 - strom * 0.3, _Struktur.x);
    half2 neigung = (fein.rg * 2 - 1) + (grob.rg * 2 - 1) * 0.45;
    normalOS = normalize(n - (t * neigung.x + b * neigung.y) * _Struktur.z);
    ton = (fein.b * 2 - 1) * 0.65 + (grob.b * 2 - 1) * 0.55;
    offen = lerp(1, fein.a, _Wirkung.w);
}

half Glaette(half ton) { return saturate(_Smoothness + ton * _Wirkung.x); }

#endif
