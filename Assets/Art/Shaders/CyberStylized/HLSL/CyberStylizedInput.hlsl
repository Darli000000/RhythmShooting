#ifndef CYBER_STYLIZED_INPUT_INCLUDED
#define CYBER_STYLIZED_INPUT_INCLUDED

// All per-material numeric properties are placed in UnityPerMaterial.
// Keeping one consistent CBUFFER layout is required for SRP Batcher compatibility.
CBUFFER_START(UnityPerMaterial)

    float4 _BaseColor;
    float4 _FirstShadeColor;
    float4 _SecondShadeColor;

    // Unity texture tiling and offset values:
    // xy = tiling, zw = offset.
    float4 _BaseMap_ST;
    float4 _GradeMap_ST;

    float _BaseToFirstStep;
    float _BaseToFirstFeather;
    float _FirstToSecondStep;
    float _FirstToSecondFeather;

    // 0: preserve the exact authored toon colors.
    // 1: multiply the toon colors by the Unity main light color/intensity.
    float _SceneLightColorInfluence;

    // 0: ignore the realtime main-light shadow map.
    // 1: fully apply realtime shadow attenuation to the toon lighting grade.
    float _SystemShadowStrength;

    // 0: ignore the grade map.
    // 1: fully multiply the lighting grade by the sampled grade value.
    float _GradeMapStrength;
    
    // 0: ignore SSAO.
    // 1: fully apply SSAO to the lighting grade.
    float _AOStrength;

CBUFFER_END

// Textures and samplers are GPU resources and are not stored in the CBUFFER.
TEXTURE2D(_BaseMap);
SAMPLER(sampler_BaseMap);

TEXTURE2D(_GradeMap);
SAMPLER(sampler_GradeMap);

#endif
