Shader "Water Polo/Aquatic Series Graphics"
{
    Properties
    {
        _BaseColor ("Field", Color) = (.024,.095,.20,1)
        _Royal ("Royal", Color) = (.04,.28,.67,1)
        _Aqua ("Aqua", Color) = (.12,.65,.74,1)
        _Sand ("Accent", Color) = (.94,.80,.56,1)
        _Speed ("Translation", Float) = .034
        _Tiling ("Artwork repeats", Float) = 1
        _Strength ("Display intensity", Range(0,1)) = .82
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _Royal, _Aqua, _Sand;
                float _Speed, _Tiling, _Strength;
            CBUFFER_END
            float _WpsVenuePresentation;
            struct VertIn { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct VertOut { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; half fog:TEXCOORD1; };

            VertOut Vert(VertIn v)
            {
                VertOut o;
                o.positionCS=TransformObjectToHClip(v.positionOS.xyz);
                o.uv=v.uv;
                o.fog=ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half Arc(float2 p, float2 center, float r, float width)
            {
                float distanceToInk = abs(length(p-center)-r)-width;
                float edge = max(.002, fwidth(distanceToInk));
                return 1-smoothstep(-edge,edge,distanceToInk);
            }

            half4 Frag(VertOut i):SV_Target
            {
                // The three compositions repeat as a coordinated frieze, with room for physical wordmarks.
                float x=i.uv.x*_Tiling-_WpsVenuePresentation*_Speed;
                float2 p=float2(frac(x)*5.1,i.uv.y);
                float block=fmod(floor(x)+3000,3);
                half split=smoothstep(.025,.04,abs(p.x-3.67+p.y*.82));
                half3 col=lerp(_Royal.rgb*.74,_BaseColor.rgb,step(3.67,p.x+p.y*.82)*split);
                float rail=p.y-(.14+.11*p.x);
                col=lerp(col,_Royal.rgb,smoothstep(.01,.024,rail)*(1-smoothstep(.20,.23,rail)));
                float offset=block*.23;
                half surf=Arc(p,float2(1.26+offset,-.12),1.02,.24);
                col=lerp(col,_Aqua.rgb,surf*.93);
                col=lerp(col,_Royal.rgb*.72,Arc(p,float2(1.26+offset,-.12),.63,.048));
                col=lerp(col,_Sand.rgb,Arc(p,float2(4.55-offset,1.01),.69,.059)*.87);
                col=lerp(col,_Aqua.rgb*.70,Arc(p,float2(4.55-offset,1.01),.92,.035));
                half fin=(1-smoothstep(.08,.10,abs(p.x-(2.97+.41*p.y))))*step(.46,p.y)*step(p.y,.93);
                col=lerp(col,_Sand.rgb,fin*.86);
                col*=lerp(.83,1.04,saturate(p.y))*_Strength;
                return half4(MixFog(col,i.fog),1);
            }
            ENDHLSL
        }
    }
}
