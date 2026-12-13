Shader "Water Polo/Aquatic Series Graphics"
{
    Properties
    {
        _BaseColor ("Midnight", Color) = (.012,.038,.28,1)
        _Royal ("Cobalt", Color) = (.028,.31,.88,1)
        _Aqua ("Aquatic", Color) = (.15,.76,1,1)
        _Artwork ("Geometric atlas", 2D) = "black" {}
        _Tiling ("Artwork repeats", Float) = 1
        _Strength ("Display intensity", Range(0,1)) = .82
        _Motion ("Transition type", Float) = 0
        _Schedule ("Hold / transition / offset / first artwork", Vector) = (7,1.2,0,0)
        _Goal ("Goal presentation", Float) = 0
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
                half4 _BaseColor, _Royal, _Aqua;
                float4 _Schedule;
                float _Tiling, _Strength, _Motion, _Goal;
            CBUFFER_END
            TEXTURE2D(_Artwork);
            SAMPLER(sampler_Artwork);
            float _WpsVenuePresentation, _WpsVenueReducedMotion, _WpsVenueGoal;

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

            half3 Art(float2 uv, float design, float4 gradient)
            {
                float2 cell=float2(fmod(design,4),floor(design*.25));
                float2 atlas=(cell+lerp(float2(.017,.039),float2(.983,.961),saturate(uv)))*float2(.25,.5);
                // Explicit gradients avoid coarse mip selection at UV wrap and changing segment boundaries.
                half2 ink=SAMPLE_TEXTURE2D_GRAD(_Artwork,sampler_Artwork,atlas,
                    gradient.xy,gradient.zw).rg;
                return lerp(lerp(_BaseColor.rgb,_Royal.rgb,ink.r),_Aqua.rgb,ink.g);
            }

            float Ease(float value)
            {
                return value*value*value*(value*(value*6-15)+10);
            }

            half3 Push(float2 uv,float coordinate,float design,float next,float4 gradient,bool vertical,bool reverse)
            {
                float blend=smoothstep(.989,1.011,coordinate);
                float current=saturate(coordinate);
                float incoming=saturate(coordinate-1);
                if(reverse) { current=1-current; incoming=1-incoming; }
                float2 oldUV=vertical ? float2(uv.x,current) : float2(current,uv.y);
                float2 newUV=vertical ? float2(uv.x,incoming) : float2(incoming,uv.y);
                if(blend<=0) return Art(oldUV,design,gradient);
                if(blend>=1) return Art(newUV,next,gradient);
                return lerp(Art(oldUV,design,gradient),Art(newUV,next,gradient),blend);
            }

            half4 Frag(VertOut i):SV_Target
            {
                float2 coords=float2(i.uv.x*_Tiling,i.uv.y);
                float x=coords.x;
                float2 uv=float2(frac(x),saturate(coords.y));
                float clock=_WpsVenuePresentation+_Schedule.z;
                float cycle=max(1,_Schedule.x+_Schedule.y);
                float turn=floor(clock/cycle);
                float elapsed=clock-turn*cycle;
                float tile=floor(x);
                float design=fmod(max(0,_Schedule.w)+tile+6000,6);
                if(_Motion>=.5) design=fmod(design+turn,6);
                float next=fmod(design+1,6);
                float phase=saturate((elapsed-_Schedule.x)/max(.01,_Schedule.y));
                float mix=Ease(phase);
                float2 gradientScale=float2(.2415,.461);
                float4 gradient=float4(ddx(coords)*gradientScale,ddy(coords)*gradientScale);
                half3 color;

                if(_Motion<.5 || phase<=0)
                    color=Art(uv,design,gradient);
                else if(_WpsVenueReducedMotion>.5 || _Motion>4.5)
                    color=lerp(Art(uv,design,gradient),Art(uv,next,gradient),mix);
                else if(_Motion<1.5) // Horizontal push across the repeating artwork cell.
                {
                    color=Push(uv,uv.x+mix,design,next,gradient,false,false);
                }
                else if(_Motion<2.5) // Counter-facing vertical push, limited to the display plane.
                {
                    bool reverse=tile!=2*floor(tile*.5);
                    float y=reverse ? 1-uv.y : uv.y;
                    color=Push(uv,y+mix,design,next,gradient,true,reverse);
                }
                else if(_Motion<3.5) // The leading edge follows the same arch profile as the artwork.
                {
                    float shoulder=saturate(abs(uv.y-.5)*2);
                    float cut=uv.x*.66+(1-sqrt(1-shoulder*shoulder))*.20;
                    color=lerp(Art(uv,design,gradient),Art(uv,next,gradient),smoothstep(cut-.04,cut+.04,lerp(-.05,.91,mix)));
                }
                else
                {
                    float delay=fmod(tile+6000,4)*.12;
                    float local=smoothstep(0,.64,saturate(phase-delay));
                    float cut=uv.x*.82+uv.y*.10;
                    color=lerp(Art(uv,design,gradient),Art(uv,next,gradient),smoothstep(cut-.035,cut+.035,lerp(-.05,1,local)));
                }

                if(_Goal>.5 && _WpsVenueGoal>.001)
                    color=lerp(color,Art(uv,7,gradient),_WpsVenueGoal);
                return half4(MixFog(color*_Strength,i.fog),1);
            }
            ENDHLSL
        }
    }
}
