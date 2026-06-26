#ifndef CYBER_STYLIZED_DEPTH_NORMALS_PASS_INCLUDED
#define CYBER_STYLIZED_DEPTH_NORMALS_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

#include "CyberStylizedInput.hlsl"

// Step 3B writes geometry normals only.
// Normal-map support will be added in the later normal-mapping step.
struct CyberDepthNormalsAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;

    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct CyberDepthNormalsVaryings
{
    float4 positionCS : SV_POSITION;
    half3 normalWS    : TEXCOORD0;

    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

CyberDepthNormalsVaryings CyberDepthNormalsVertex(
    CyberDepthNormalsAttributes input)
{
    CyberDepthNormalsVaryings output =
        (CyberDepthNormalsVaryings)0;

    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    VertexPositionInputs positionInputs =
        GetVertexPositionInputs(input.positionOS.xyz);

    VertexNormalInputs normalInputs =
        GetVertexNormalInputs(input.normalOS);

    output.positionCS = positionInputs.positionCS;
    output.normalWS = normalInputs.normalWS;

    return output;
}

void CyberDepthNormalsFragment(
    CyberDepthNormalsVaryings input,
    out half4 outNormalWS : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    float3 normalWS =
        NormalizeNormalPerPixel(input.normalWS);

#if defined(_GBUFFER_NORMALS_OCT)

    // Match URP's optional octahedral camera-normal encoding.
    float2 octNormalWS =
        PackNormalOctQuadEncode(normalWS);

    float2 remappedOctNormalWS =
        saturate(octNormalWS * 0.5 + 0.5);

    half3 packedNormalWS =
        PackFloat2To888(remappedOctNormalWS);

    outNormalWS =
        half4(packedNormalWS, 0.0h);

#else

    // URP's standard non-octahedral camera-normal representation.
    outNormalWS =
        half4(normalWS, 0.0h);

#endif

#ifdef _WRITE_RENDERING_LAYERS

    outRenderingLayers =
        EncodeMeshRenderingLayer();

#endif
}

#endif
