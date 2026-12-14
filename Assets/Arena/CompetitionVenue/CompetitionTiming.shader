Shader "Water Polo/Competition Timing Segments"
{
    Properties
    {
        [PerRendererData] _Timing ("Possession, period, phase, replay", Vector) = (28,480,0,0)
        _FixedShotThirty ("Fixed poolside shot display", Float) = 0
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
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Timing;
                float _FixedShotThirty;
            CBUFFER_END
            struct V { float4 p:POSITION; float2 uv:TEXCOORD0; };
            struct F { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
            F Vert(V v) { F o; o.p=TransformObjectToHClip(v.p.xyz); o.uv=v.uv; return o; }

            half Strip(float2 p, float2 c, float2 h)
            {
                float2 d=abs(p-c)-h;
                float u=max(d.x,d.y)+.25*max(0,d.x+d.y+.020);
                return 1-smoothstep(-.015,.029,u);
            }

            half Digit(float2 p, int n)
            {
                const uint flags[10]={63,6,91,79,102,109,125,7,127,111};
                uint mask=flags[clamp(n,0,9)];
                half a=(mask&1u)?Strip(p,float2(.50,.95),float2(.31,.041)):0;
                half b=(mask&2u)?Strip(p,float2(.86,.738),float2(.069,.176)):0;
                half c=(mask&4u)?Strip(p,float2(.86,.261),float2(.069,.176)):0;
                half d=(mask&8u)?Strip(p,float2(.50,.05),float2(.31,.041)):0;
                half e=(mask&16u)?Strip(p,float2(.14,.261),float2(.069,.176)):0;
                half f=(mask&32u)?Strip(p,float2(.14,.738),float2(.069,.176)):0;
                half g=(mask&64u)?Strip(p,float2(.50,.50),float2(.31,.041)):0;
                return max(max(max(a,b),max(c,d)),max(max(e,f),g));
            }
            half4 Frag(F i):SV_Target
            {
                float2 uv=i.uv;
                half3 background=half3(.012,.018,.021)*(1.28-uv.y*.5);
                if (_FixedShotThirty > .5)
                {
                    float2 digits = (uv - float2(.17,.14)) / float2(.33,.72);
                    if (digits.x > 0 && digits.x < 2 && digits.y > 0 && digits.y < 1)
                        background += Digit(float2(frac(digits.x),digits.y),digits.x < 1 ? 3 : 0) * half3(1,.32,.058);
                    return half4(background,1);
                }
                if (uv.y>.39 && uv.y<.92 && uv.x>.19 && uv.x<.81)
                {
                    float x=(uv.x-.19)/.31;
                    int value=(int)_Timing.x;
                    half tone=Digit(float2(frac(x),(uv.y-.39)/.53),x<1?value/10:value%10);
                    background+=tone*half3(.96,.25,.042);
                }
                if (uv.y>.102 && uv.y<.32 && uv.x>.20 && uv.x<.80)
                {
                    float x=(uv.x-.20)/.12;
                    int mode=(int)x;
                    int seconds=(int)_Timing.y;
                    int minute=seconds/60;
                    float y=(uv.y-.102)/.218;
                    int n=mode==0?minute/10:mode==1?minute%10:mode==3?(seconds%60)/10:seconds%10;
                    half tone=mode==2?max(Strip(float2(frac(x),y),float2(.5,.68),float2(.08,.07)),
                        Strip(float2(frac(x),y),float2(.5,.32),float2(.08,.07))):Digit(float2(frac(x),y),n);
                    background+=tone*half3(.82,.87,.68)*.78;
                }
                half signal=Strip(uv,float2(.10,.82),float2(.017,.021));
                background+=signal*(_Timing.w>.5?half3(.21,.53,.90):_Timing.z>.5?
                    half3(.16,.64,.35):half3(.86,.62,.22));
                return half4(background,1);
            }
            ENDHLSL
        }
    }
}
