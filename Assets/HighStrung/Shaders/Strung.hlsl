#ifndef HIGH_STRUNG_INCLUDED
#define HIGH_STRUNG_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// How much the whole scene is woken up, 0 in the dark and 1 when a puzzle is solved.
half _HS_Awake;
half _HS_Fill;

// A room to reflect: dark blue below and at the sides, warm where the lamps are, a little sky above.
half3 Surroundings(half3 r)
{
    half up = r.y * 0.5 + 0.5;
    half3 night = lerp(half3(0.010, 0.012, 0.020), half3(0.045, 0.060, 0.095), up);
    half band = smoothstep(0.25, 0.0, abs(r.y + 0.15)) * 0.10;
    return night * (1 + _HS_Awake) + band * half3(1.0, 0.72, 0.45) * (0.35 + _HS_Awake);
}

half3 Shade(float3 world, half3 normal, half3 view, half3 albedo, half metal, half gloss)
{
    half3 diffuse = albedo * (1 - metal);
    half3 specular = lerp(half3(0.04, 0.04, 0.04), albedo, metal);
    half power = exp2(2 + 8 * gloss);
    half3 sum = diffuse * lerp(half3(0.030, 0.034, 0.050), half3(0.10, 0.095, 0.095), _HS_Awake);
    uint count = GetAdditionalLightsCount();
    for (uint i = 0; i < count; i++)
    {
        Light light = GetAdditionalLight(i, world, half4(1, 1, 1, 1));
        half3 colour = light.color * light.distanceAttenuation * lerp(0.35, 1, light.shadowAttenuation);
        half n = dot(normal, light.direction);
        half3 middle = normalize(light.direction + view);
        half shine = pow(saturate(dot(normal, middle)), power) * (power + 2) * 0.10;
        sum += colour * (diffuse * saturate(n * 0.8 + 0.2) + specular * shine * saturate(n * 4));
    }
    // A little light from where the player stands, so that nothing they may have to cut is lost in the dark.
    half facing = saturate(dot(normal, view));
    sum += (diffuse + specular * 0.9) * facing * _HS_Fill * half3(0.88, 0.95, 1.12);
    half edge = pow(1 - facing, 4);
    sum += Surroundings(reflect(-view, normal)) * lerp(specular, 1, edge * 0.5) * (0.4 + 1.8 * gloss);
    return sum;
}

float3 _LightDirection;
float3 _LightPosition;

float4 ShadowClip(float3 world, float3 normal)
{
#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 toLight = normalize(_LightPosition - world);
#else
    float3 toLight = _LightDirection;
#endif
    float4 clip = TransformWorldToHClip(ApplyShadowBias(world, normal, toLight));
    return ApplyShadowClamping(clip);
}

#endif
