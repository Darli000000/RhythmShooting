#ifndef CYBER_STYLIZED_COMMON_INCLUDED
#define CYBER_STYLIZED_COMMON_INCLUDED

// Prevent a zero-width smoothstep interval.
// A tiny minimum feather also avoids numerical instability.
inline half CyberSafeFeather(half feather)
{
    return max(feather, 1.0e-4h);
}

// Converts a continuous lighting grade into a shadow-side mask.
//
// lightingGrade > step  -> approximately 0 (brighter side)
// lightingGrade < step  -> approximately 1 (darker side)
//
// feather controls the width of the transition around the step.
inline half CyberComputeShadeMask(
    half lightingGrade,
    half stepValue,
    half feather)
{
    half safeFeather = CyberSafeFeather(feather);

    return 1.0h - smoothstep(
        stepValue - safeFeather,
        stepValue + safeFeather,
        lightingGrade);
}

#endif
