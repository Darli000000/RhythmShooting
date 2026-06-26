#ifndef CYBER_STYLIZED_DEPTH_ONLY_PASS_INCLUDED
#define CYBER_STYLIZED_DEPTH_ONLY_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

#include "CyberStylizedInput.hlsl"

// Step 3B currently targets fully opaque geometry.
// UV sampling is not needed because alpha clipping is not implemented yet.
struct CyberDepthOnlyAttributes
{
    float4 positionOS : POSITION;

    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct CyberDepthOnlyVaryings
{
    float4 positionCS : SV_POSITION;

    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

CyberDepthOnlyVaryings CyberDepthOnlyVertex(
    CyberDepthOnlyAttributes input)
{
    CyberDepthOnlyVaryings output =
        (CyberDepthOnlyVaryings)0;

    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    output.positionCS =
        TransformObjectToHClip(input.positionOS.xyz);

    return output;
}

half CyberDepthOnlyFragment(
    CyberDepthOnlyVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    // The GPU depth pipeline writes depth from SV_POSITION.
    // Returning z mirrors URP's opaque DepthOnly pass convention.
    return input.positionCS.z;
}

#endif
