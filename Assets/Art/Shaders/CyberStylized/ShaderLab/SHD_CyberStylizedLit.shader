Shader "CyberStylized/Cyber Stylized Lit"
{
    Properties
    {
        [Header(Surface Textures)]

        [MainTexture] _BaseMap
            ("Base Map", 2D) = "white" {}

        _GradeMap
            ("Shading Grade Map", 2D) = "white" {}

        _GradeMapStrength
            ("Grade Map Strength", Range(0, 1)) = 1

        [Header(Three Color Toon Shading)]

        [MainColor] _BaseColor
            ("Base Color", Color) = (0.28, 0.34, 0.42, 1)

        _FirstShadeColor
            ("1st Shading Color", Color) = (0.12, 0.17, 0.24, 1)

        _SecondShadeColor
            ("2nd Shading Color", Color) = (0.035, 0.055, 0.085, 1)

        [Header(Base to First Shade)]

        // "Step" is a threshold on the continuous lighting grade. 
        // The grade is derived from surface orientation and shadow attenuation,
        // not directly from the Unity light intensity.
        _BaseToFirstStep
            ("Step", Range(0, 1)) = 0.58

        _BaseToFirstFeather
            ("Feather", Range(0.001, 0.25)) = 0.045

        [Header(First to Second Shade)]

        _FirstToSecondStep
            ("Step", Range(0, 1)) = 0.28

        _FirstToSecondFeather
            ("Feather", Range(0.001, 0.25)) = 0.045

        [Header(Scene Light)]

        _SceneLightColorInfluence
            ("Main Light Color Influence", Range(0, 1)) = 0

        [Header(System Shadow)]

        _SystemShadowStrength
            ("System Shadow Strength", Range(0, 1)) = 1

        [Header(SSAO)]
        
        _AOStrength
            ("SSAO Influence", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        // ------------------------------------------------------------
        // Forward surface pass
        // ------------------------------------------------------------
        Pass
        {
            Name "ForwardLit"

            Tags
            {
                "LightMode" = "UniversalForward"
            }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM

            #pragma target 3.5

            #pragma vertex CyberStylizedVertex
            #pragma fragment CyberStylizedFragment

            // Main-light realtime shadow variants.
            #pragma multi_compile _ \
                _MAIN_LIGHT_SHADOWS \
                _MAIN_LIGHT_SHADOWS_CASCADE \
                _MAIN_LIGHT_SHADOWS_SCREEN

            // Keep compatibility with URP soft-shadow quality modes.
            // The current project can still use Hard Shadows.
            #pragma multi_compile_fragment _ \
                _SHADOWS_SOFT \
                _SHADOWS_SOFT_LOW \
                _SHADOWS_SOFT_MEDIUM \
                _SHADOWS_SOFT_HIGH \
            
            // Required when SSAO is on
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION

            // Required if the material is used with GPU instancing.
            #pragma multi_compile_instancing

            #include "../HLSL/CyberStylizedForwardPass.hlsl"

            ENDHLSL
        }

        // ------------------------------------------------------------
        // Shadow-map writing pass
        // ------------------------------------------------------------
        Pass
        {
            Name "ShadowCaster"

            Tags
            {
                "LightMode" = "ShadowCaster"
            }

            Cull Back
            ZWrite On
            ZTest LEqual

            // The shadow pass writes depth, not visible surface color.
            ColorMask 0

            HLSLPROGRAM

            #pragma target 3.5

            #pragma vertex CyberShadowCasterVertex
            #pragma fragment CyberShadowCasterFragment

            #pragma multi_compile_instancing

            // Directional and punctual lights require different
            // shadow-bias direction calculations.
            #pragma multi_compile_vertex _ \
                _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "../HLSL/CyberStylizedShadowCasterPass.hlsl"

            ENDHLSL
        }

        // ------------------------------------------------------------
        // Camera depth prepass
        // ------------------------------------------------------------
        Pass
        {
            Name "DepthOnly"

            Tags
            {
                "LightMode" = "DepthOnly"
            }

            Cull Back
            ZWrite On
            ZTest LEqual
            ColorMask R

            HLSLPROGRAM

            #pragma target 3.5

            #pragma vertex CyberDepthOnlyVertex
            #pragma fragment CyberDepthOnlyFragment

            #pragma multi_compile_instancing

            #include "../HLSL/CyberStylizedDepthOnlyPass.hlsl"

            ENDHLSL
        }

        // ------------------------------------------------------------
        // Camera depth-and-normal prepass
        // ------------------------------------------------------------
        Pass
        {
            Name "DepthNormals"

            Tags
            {
                "LightMode" = "DepthNormals"
            }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM

            #pragma target 3.5

            #pragma vertex CyberDepthNormalsVertex
            #pragma fragment CyberDepthNormalsFragment

            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "../HLSL/CyberStylizedDepthNormalsPass.hlsl"

            ENDHLSL
        }
    }

    Fallback Off
}
