#ifndef CYBER_STYLIZED_SHADOW_CASTER_PASS_INCLUDED
#define CYBER_STYLIZED_SHADOW_CASTER_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

#include "CyberStylizedInput.hlsl"

// URP sets these values before rendering the ShadowCaster pass.
//
// Directional lights use _LightDirection.
// Point and spot lights use _LightPosition because the light direction
// changes for each shadow-casting vertex.
float3 _LightDirection;
float3 _LightPosition;

// Mesh data required for shadow-map rendering.
struct CyberShadowAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;

    UNITY_VERTEX_INPUT_INSTANCE_ID
};

// Data passed from the shadow vertex shader to the shadow fragment shader.
struct CyberShadowVaryings
{
    float4 positionCS : SV_POSITION;

    UNITY_VERTEX_INPUT_INSTANCE_ID
};

// Calculates the biased clip-space position used by the shadow map.
float4 CyberGetShadowPositionHClip(
    CyberShadowAttributes input)
{
    float3 positionWS =
        TransformObjectToWorld(input.positionOS.xyz);

    float3 normalWS =
        TransformObjectToWorldNormal(input.normalOS);

#if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)

    // Point and spot lights have a different direction at each vertex.
    float3 lightDirectionWS =
        normalize(_LightPosition - positionWS);

#else

    // Directional lights use one uniform direction.
    float3 lightDirectionWS =
        _LightDirection;

#endif

    // Apply URP shadow bias before transforming the position
    // into the shadow camera's clip space.
    float4 positionCS =
        TransformWorldToHClip(
            ApplyShadowBias(
                positionWS,
                normalWS,
                lightDirectionWS));

    // Clamp the depth against the platform's shadow near plane.
    positionCS =
        ApplyShadowClamping(positionCS);

    return positionCS;
}

// ShadowCaster vertex shader entry point.
CyberShadowVaryings CyberShadowCasterVertex(
    CyberShadowAttributes input)
{
    CyberShadowVaryings output = (CyberShadowVaryings) 0;

    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);

    output.positionCS =
        CyberGetShadowPositionHClip(input);

    return output;
}

// Opaque objects do not need to output visible color here.
// The pass is used to write depth into the shadow map.
half4 CyberShadowCasterFragment(
    CyberShadowVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);

    return 0;
}

#endif