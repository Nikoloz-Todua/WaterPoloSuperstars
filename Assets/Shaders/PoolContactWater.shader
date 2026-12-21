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
                if (i.shape.x > 4.5h)
                {
                    // The fragment is a thin water sheet with a torn upper lip
                    // and bright edge, not a soft billboard cloud.
                    // The continuous lower sheet fragments along its irregular
                    // lip. Broad transparent liquid faces retain scattered white
                    // edges instead of repeated decorative stripes.
                    half ragged = Noise(float2(p.x*4.0h+i.shape.y*21.0h, i.shape.y*7.0h));
                    half lip = .52h + .45h*ragged;
                    half shape = 1.0h-smoothstep(lip,lip+.10h,p.y);
                    half breakup = Noise(float2(p.x*5.0h+i.shape.y*12.0h,p.y*4.0h));
                    shape *= lerp(1.0h,smoothstep(.20h,.49h,breakup),smoothstep(.18h,.84h,p.y));
                    half rim = (1.0h-smoothstep(.025h,.14h,abs(p.y-lip))) * smoothstep(.30h,.66h,breakup);
                    half facets = smoothstep(.60h,.86h,Noise(i.positionWS.xz*30.0h+i.positionWS.y*13.0h));
                    half aeration = (1.0h-smoothstep(-1.0h,-.14h,p.y))*.72h;
                    half gleam = saturate(rim*.94h+facets*.70h+aeration);
                    half3 liquid = lerp(half3(.17h,.56h,.71h),half3(.94h,.99h,1.0h),gleam);
                    return half4(liquid,shape*i.color.a*(.37h+.60h*gleam));
                }
                if (i.shape.x > 2.5h)
                {
                    // A liquid lens with a bright edge and a darker transmitted core.
                    half rim = smoothstep(.40h,.72h,r)*(1.0h-smoothstep(.77h,1.0h,r))*smoothstep(-.20h,.8h,-p.x+p.y);
                    half glint = 1.0h-smoothstep(.09h,.44h,length(p-half2(-.23h,.27h)));
                    half3 liquid = lerp(half3(.15h,.49h,.64h),i.color.rgb,saturate(rim*.75h+glint));
                    half alpha = edge*(.67h+.30h*saturate(rim+glint));
                    if(i.shape.x>3.5h) alpha *= .55h;
                    return half4(liquid,saturate(alpha*i.color.a));
                }
                // Short aeration only at a physical impact. World-space noise
                // prevents identical patterns at repeated contact locations.
                float2 world = i.positionWS.xz;
                half irregular = Noise(world*27.0) * .66h + Noise(world*61.0)*.34h;
                half alpha = (1.0h-smoothstep(.12h,1.0h,r))*smoothstep(.37h,.69h,irregular);
                return half4(i.color.rgb,saturate(alpha*i.color.a));
            }
            ENDHLSL
        }
    }
}

