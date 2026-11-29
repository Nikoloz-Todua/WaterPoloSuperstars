Shader "Water Polo/Coach Polo"
{
    Properties
    {
        [MainTexture] _BaseMap("Base color and polo mask", 2D) = "white" {}
        [MainColor] _BaseColor("Base multiplier", Color) = (1,1,1,1)
        _PoloColor("Polo color and replacement amount", Color) = (0.62,0.72,0.80,0)
        [Normal] _BumpMap("Normal map", 2D) = "bump" {}
        _BumpScale("Normal strength", Float) = 0.48
        _MetallicGlossMap("Metallic and smoothness", 2D) = "black" {}
        _Smoothness("Smoothness", Range(0,1)) = 1
        _Cull("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "UniversalMaterialType"="Lit" }
        Pass
        {
            Name "CoachForward"
            Tags { "LightMode"="UniversalForwardOnly" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex LitPassVertex
            #pragma fragment LitPassFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #define _NORMALMAP 1
            #define _METALLICSPECGLOSSMAP 1
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            half4 _PoloColor;

            inline void InitializeCoachSurfaceData(float2 uv, out SurfaceData surface)
            {
                InitializeStandardLitSurfaceData(uv, surface);
                half mask = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a;
                half value = max(surface.albedo.b, surface.albedo.r);
                // Keep the folds and seams baked into the original navy fabric.
                half cloth = saturate(0.055h + value * 4.7h);
                surface.albedo = lerp(surface.albedo, cloth * _PoloColor.rgb, mask * _PoloColor.a);
                surface.emission = surface.albedo * .085h;
            }

            #define InitializeStandardLitSurfaceData InitializeCoachSurfaceData
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
