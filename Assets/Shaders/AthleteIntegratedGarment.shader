Shader "Water Polo/Athlete Integrated Garment"
{
    Properties
    {
        _BaseMap("Original Albedo", 2D) = "white" {}
        _BaseColor("Base Color", Color) = (1,1,1,1)
        _BumpMap("Original Normal", 2D) = "bump" {}
        _BumpScale("Normal Strength", Range(0,2)) = .30
        _MetallicGlossMap("Smoothness", 2D) = "black" {}
        _Smoothness("Smoothness strength", Range(0,1)) = 1
        _GarmentMask("Garment and side stripe masks", 2D) = "black" {}
        _GarmentColor("Primary", Color) = (.2,.3,.5,1)
        _GarmentSecondary("Secondary", Color) = (1,1,1,1)
        _GarmentOptions("Recolor and stripe toggles", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex LitPassVertex
            #pragma fragment LitPassFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fog
            #define _NORMALMAP
            #define _METALLICSPECGLOSSMAP
            #define InitializeStandardLitSurfaceData InitializeOriginalSkin
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #undef InitializeStandardLitSurfaceData
            TEXTURE2D(_GarmentMask); SAMPLER(sampler_GarmentMask);
            half4 _GarmentColor, _GarmentSecondary, _GarmentOptions;

            inline void InitializeStandardLitSurfaceData(float2 uv, out SurfaceData surface)
            {
                InitializeOriginalSkin(uv, surface);
                half2 regions = SAMPLE_TEXTURE2D(_GarmentMask, sampler_GarmentMask, uv).rg;
                half chroma = (surface.albedo.r - surface.albedo.b) / max(.01h, surface.albedo.r + surface.albedo.b);
                half mask = regions.r * _GarmentOptions.x * (1.h - smoothstep(.15h, .30h, chroma));
                half detail = clamp(.77h + dot(surface.albedo, half3(.2126h, .7152h, .0722h)) * .86h, .78h, 1.14h);
                half3 textile = lerp(_GarmentColor.rgb, _GarmentSecondary.rgb, regions.g * _GarmentOptions.y);
                surface.albedo = lerp(surface.albedo, textile * detail, mask);
                surface.emission += surface.albedo * _GarmentOptions.z;
                surface.metallic = 0;
                surface.smoothness = lerp(surface.smoothness, .22h, mask);
                // A restrained skin highlight on live pool instances, using the existing kit property block.
                half wet = _GarmentOptions.w * (1.h - regions.r);
                surface.smoothness += (1.h - surface.smoothness) * (.11h + .065h * saturate(surface.normalTS.y + .35h)) * wet;
            }

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
