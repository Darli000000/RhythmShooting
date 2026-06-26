#ifndef CYBER_TOON_LIGHTING_INCLUDED
#define CYBER_TOON_LIGHTING_INCLUDED

#include "CyberStylizedCommon.hlsl"

// Evaluates the project's initial three-color toon model:
//
// Base Color
//     Brightest lighting band.
//
// First Shade Color
//     Intermediate shadow band.
//
// Second Shade Color
//     Deepest shadow band.
//
// The function expects FirstToSecondStep to be lower than BaseToFirstStep.
inline half3 CyberEvaluateThreeColorToon(
    half lightingGrade,
    half3 baseColor,
    half3 firstShadeColor,
    half3 secondShadeColor,
    half baseToFirstStep,
    half baseToFirstFeather,
    half firstToSecondStep,
    half firstToSecondFeather)
{
    half firstShadeMask = CyberComputeShadeMask(
        lightingGrade,
        baseToFirstStep,
        baseToFirstFeather);

    half secondShadeMask = CyberComputeShadeMask(
        lightingGrade,
        firstToSecondStep,
        firstToSecondFeather);

    // First select between the two shadow colors.
    // ShadeMask is between 0 and 1:
    // 0 means the brighter color and 1 means the darker color.
    half3 shadowColor = lerp(
        firstShadeColor,
        secondShadeColor,
        secondShadeMask);

    // Then select between the bright base color and the shadow result.
    return lerp(
        baseColor,
        shadowColor,
        firstShadeMask);
}

// Applies the main-light shadow map to the continuous lighting grade.
//
// shadowAttenuation:
//     1 = fully lit by the main light.
//     0 = fully shadowed by the main light.
//
// The shadow changes the lighting grade before toon band classification.
// It does not directly multiply the final RGB color.
inline half CyberApplySystemShadowToLightingGrade(
    half lightingGrade,
    half shadowAttenuation,
    half systemShadowStrength)
{
    half shadowFactor = lerp(
        1.0h,
        saturate(shadowAttenuation),
        saturate(systemShadowStrength));

    return saturate(lightingGrade * shadowFactor);
}

// Applies the sampled shading grade map to the continuous lighting grade.
//
// gradeMapValue:
//     1 = preserve the current lighting grade.
//     0 = push the surface strongly toward the darkest toon band.
//
// The strength parameter allows the material to blend continuously between
// no grade-map influence and full grade-map influence.
inline half CyberApplyGradeMapToLightingGrade(
    half lightingGrade,
    half gradeMapValue,
    half gradeMapStrength)
{
    half gradeFactor = lerp(
        1.0h,
        saturate(gradeMapValue),
        saturate(gradeMapStrength));

    return saturate(lightingGrade * gradeFactor);
}

// Optionally applies the Unity main light color and intensity.
//
// An influence of 0 keeps the authored colors unchanged.
// An influence of 1 applies the complete main-light multiplier.
inline half3 CyberApplyMainLightColor(
    half3 toonColor,
    half3 mainLightColor,
    half influence)
{
    half3 lightMultiplier = lerp(
        half3(1.0h, 1.0h, 1.0h),
        mainLightColor,
        saturate(influence));

    return toonColor * lightMultiplier;
}

// Optionally applies the SSAO ambient occlusion factor to the continuous lighting grade.
inline half CyberApplyAOToLightingGrade(
    half lightingGrade,
    half ambientOcclusion,
    half aoStrength)
{
    half aoFactor = lerp(
        1.0h,
        saturate(ambientOcclusion),
        saturate(aoStrength));

    return saturate(
        lightingGrade * aoFactor);
}

#endif