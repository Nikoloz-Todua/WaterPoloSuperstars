Shader "Water Polo/Ceremony Deck Contact"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float3 position : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 clip : SV_POSITION; half opacity : TEXCOORD0; half2 uv : TEXCOORD1; };
            Varyings Vertex(Attributes input)
            {
                Varyings result;
                result.clip = TransformObjectToHClip(input.position);
                result.opacity = input.color.a;
                result.uv = input.uv * 2 - 1;
                return result;
            }
            half4 Fragment(Varyings input) : SV_Target
            {
                half shape = 1 - smoothstep(.05h, 1.0h, dot(input.uv,input.uv));
                return half4(.015h,.024h,.036h, shape * input.opacity);
            }
            ENDHLSL
        }
    }
}
