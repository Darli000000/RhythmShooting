#ifndef CYBER_STYLIZED_FORWARD_PASS_INCLUDED
#define CYBER_STYLIZED_FORWARD_PASS_INCLUDED

// Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

#include "CyberStylizedInput.hlsl"
#include "CyberToonLighting.hlsl"

// Mesh data read by the vertex shader.
struct CyberAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float2 uv0        : TEXCOORD0;

    UNITY_VERTEX_INPUT_INSTANCE_ID
};

// Data interpolated from vertices to fragments.
struct CyberVaryings
{
    float4 positionCS : SV_POSITION;
    
    // World-space normal used by the toon lighting calculation.
    half3 normalWS    : TEXCOORD0;
    
    // World-space position used to calculate the main-light shadow coordinate.
    float3 positionWS : TEXCOORD1;
    
    // Separately transformed UVs allow independent tiling/offset controls.
    float2 baseUV : TEXCOORD2;
    float2 gradeUV : TEXCOORD3;

    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

// Vertex shader entry point.
CyberVaryings CyberStylizedVertex(CyberAttributes input)
{        
    CyberVaryings output = (CyberVaryings)0;

    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    VertexPositionInputs positionInputs =
        GetVertexPositionInputs(input.positionOS.xyz);

    VertexNormalInputs normalInputs =
        GetVertexNormalInputs(input.normalOS);

    output.positionCS = positionInputs.positionCS;
    output.positionWS = positionInputs.positionWS;
    output.normalWS = normalInputs.normalWS;
        
    output.baseUV = TRANSFORM_TEX(input.uv0, _BaseMap);
    output.gradeUV = TRANSFORM_TEX(input.uv0, _GradeMap);

    return output;
}

// Fragment shader entry point.
half4 CyberStylizedFragment(CyberVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    half3 normalWS = normalize(input.normalWS);
        
    // Sample the base map Sample.
    half4 baseMapSample =
        SAMPLE_TEXTURE2D(
            _BaseMap,
            sampler_BaseMap,
            input.baseUV);

    // The grade map is a data texture. Only the red channel is used.
    half gradeMapValue =
        SAMPLE_TEXTURE2D(
            _GradeMap,
            sampler_GradeMap,
            input.gradeUV).r;

    // Convert the current fragment's world-space position
    // into the main light's shadow-map coordinate system.
    float4 shadowCoord =
        TransformWorldToShadowCoord(input.positionWS);

    // The returned Light contains direction, color and shadowAttenuation.
    Light mainLight =
        GetMainLight(shadowCoord);

    // Half-Lambert remaps dot(N,L) from [-1, 1] to [0, 1].
    half halfLambert =
        saturate(
            dot(normalWS, mainLight.direction) * 0.5h + 0.5h);

    // Apply realtime system shadows before classifying the result
    // into the three authored toon color bands.
    half lightingGrade =
        CyberApplySystemShadowToLightingGrade(
            halfLambert,
            mainLight.shadowAttenuation,
            _SystemShadowStrength);
        
    // Then apply the authored grade map.
    lightingGrade =
        CyberApplyGradeMapToLightingGrade(
            lightingGrade,
            gradeMapValue,
            _GradeMapStrength);
        
    // SSAO
    float2 screenUV =
        GetNormalizedScreenSpaceUV(input.positionCS);
    // SSAO Sampling
    AmbientOcclusionFactor aoFactor =
        GetScreenSpaceAmbientOcclusion(screenUV);
    
    // SSAO ao affect Light Grade （indirectAmbientOcclusion can be changed into directAmbientOcclusion）
    lightingGrade =
        CyberApplyAOToLightingGrade(
            lightingGrade,
            aoFactor.indirectAmbientOcclusion,
            _AOStrength);
        
    // The base map is an albedo / graphic-design texture.
    // Component-wise multiplication tints the same texture information
    // with each authored toon band color.
    half3 baseColor =
        _BaseColor.rgb * baseMapSample.rgb;

    half3 firstShadeColor =
        _FirstShadeColor.rgb * baseMapSample.rgb;

    half3 secondShadeColor =
        _SecondShadeColor.rgb * baseMapSample.rgb;

    half3 toonColor = CyberEvaluateThreeColorToon(
        lightingGrade,
        baseColor.rgb,
        firstShadeColor.rgb,
        secondShadeColor.rgb,
        _BaseToFirstStep,
        _BaseToFirstFeather,
        _FirstToSecondStep,
        _FirstToSecondFeather);
        
    // SSAO ao affect Toon Color
    //half ao = lerp(1.0h, aoFactor.indirectAmbientOcclusion, _AOStrength);
    //toonColor *= ao;

    toonColor = CyberApplyMainLightColor(
        toonColor,
        mainLight.color,
        _SceneLightColorInfluence);

    return half4(toonColor, baseMapSample.a);
}

#endif
