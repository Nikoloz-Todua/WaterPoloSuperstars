Shader "ToduStudios/Pool Contact Water"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+8" "RenderType"="Transparent" }
        Pass
        {
            Name "Contact droplets and aeration"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 shape : TEXCOORD1;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                half2 uv : TEXCOORD0;
                half2 shape : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                o.shape = v.shape;
                return o;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);
            }

            float Noise(float2 p)
            {
                float2 cell=floor(p), f=frac(p);
                f=f*f*(3.0-2.0*f);
                return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),f.x),
                    lerp(Hash(cell+float2(0,1)),Hash(cell+float2(1,1)),f.x),f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half2 p = i.uv;
                half r = length(p);
                half edge = 1.0h-smoothstep(.76h,1.0h,r);
                if (i.shape.x > 2.5h)
                {
                    // Liquid drops have a translucent core and a small specular
                    // facet. The sprite only supplements the displaced surface.
                                        half glint = 1.0h-smoothstep(.05h,.38h,length(p-half2(-.21h,.29h)));
                    half3 liquid = lerp(half3(.20h,.53h,.68h),i.color.rgb,glint);
                    half alpha = edge*(.24h+.62h*glint);
                    if(i.shape.x>3.5h) alpha *= .5h;
                    return half4(liquid,saturate(alpha*i.color.a));
                }
                // Short aeration only at a physical impact. World-space noise
                // prevents identical patterns at repeated contact locations.
                float2 world = i.positionWS.xz;
                half irregular = Noise(world*27.0) * .66h + Noise(world*61.0)*.34h;
                half alpha = (1.0h-smoothstep(.12h,1.0h,r))*smoothstep(.30h,.67h,irregular);
                return half4(i.color.rgb,saturate(alpha*i.color.a));
            }
            ENDHLSL
        }
    }
}

