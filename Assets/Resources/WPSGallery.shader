Shader "Water Polo/Gallery inks"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Output { float4 pos:SV_POSITION; half4 color:COLOR; };
            Output Vert(float3 pos:POSITION, half4 color:COLOR)
            {
                Output o;
                o.pos=TransformObjectToHClip(pos);
                o.color=color;
                return o;
            }
            half4 Frag(Output i):SV_Target { return i.color; }
            ENDHLSL
        }
    }
}