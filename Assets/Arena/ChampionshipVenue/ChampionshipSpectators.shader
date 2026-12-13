Shader "Water Polo/Championship Spectators"
{
    Properties
    {
        [HideInInspector] _CrowdTime ("Crowd time", Float) = 0
        [HideInInspector] _Motion ("Motion scale", Float) = 1
        [HideInInspector] _BlueCue ("Blue cue", Vector) = (0,0,0,0)
        [HideInInspector] _WhiteCue ("White cue", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _CrowdTime;
                float _Motion;
                float4 _BlueCue;
                float4 _WhiteCue;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                half4 normal : NORMAL;
                half4 color : COLOR;
                float4 localPart : TEXCOORD0;
                float4 orientation : TEXCOORD1;
                float4 profile : TEXCOORD2;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 colorFog : TEXCOORD0;
            };

            float Pulse(float4 cue, float delay)
            {
                float age = _CrowdTime - cue.x - delay;
                return smoothstep(0, .27, age) * (1 - smoothstep(cue.y * .48, max(.57, cue.y), age)) * cue.z;
            }

            Varyings Vert(Attributes a)
            {
                float3 p = a.localPart.xyz * float3(1, 2, 1) - float3(.5, 0, .5);
                float part = round(a.localPart.w * 5);
                float seed = a.orientation.z;
                float side = a.orientation.w;
                float nearTier = a.profile.x;
                float standAlready = a.profile.y * .41;
                float gesture = a.profile.z;
                float scale = .83 + a.profile.w * .32;
                float4 cue = lerp(_BlueCue, _WhiteCue, side);
                float delay = .09 + frac(seed * 7.137) * .63;
                float localAge = _CrowdTime - cue.x - delay;
                float response = Pulse(cue, delay) * _Motion;
                float idle = sin(_CrowdTime * (1.35 + seed) + seed * 31);
                float weight = smoothstep(.28, .85, p.y - standAlready);
                float stand = smoothstep(.43, .87, response) * (1 - step(.20, standAlready));
                float3 move = float3(idle * .019 * weight, weight * (.013 * idle + .39 * stand),
                    weight * (.015 * idle + .15 * stand + .092 * response));
                // Feet stay planted and the knees unfold toward the support line.
                if (part == 1 || part == 2)
                    move += float3(0, stand * .35 * weight, -stand * (part == 1 ? .15 : .06));

                if (part >= 3 && nearTier > .5)
                {
                    float signArm = part == 4 ? -1 : 1;
                    float clap = .5 + .5 * sin(localAge * 16 + seed * 11);
                    float wave = sin(localAge * 8 + seed * 13);
                    float raise = response * .96;
                    float inward = 0;
                    if (gesture < .36 || cue.w == 3)
                    {
                        raise *= .53 + .16 * clap;
                        inward = .235 * clap * response;
                    }
                    else if (gesture > .68 || part == 5)
                    {
                        raise *= .83;
                        inward = wave * .075 * response;
                    }
                    float armWeight = smoothstep(.015, .32, .98 + standAlready - p.y + max(0, p.z) * .42);
                    if (part == 5) armWeight = 1;
                    move += float3(-signArm * inward, raise, response * (.15 - .27 * armWeight)) * armWeight;
                }

                float2 right = a.orientation.xy * 2 - 1;
                float3 position = a.position.xyz + scale * float3(
                    right.x * move.x - right.y * move.z, move.y, right.y * move.x + right.x * move.z);
                half3 worldNormal = TransformObjectToWorldNormal(a.normal.xyz * 2 - 1);
                half key = saturate(dot(worldNormal, normalize(half3(-.35, .84, .40))));
                half fill = saturate(dot(worldNormal, normalize(half3(.66, .25, -.51))));
                half hemisphere = max(0, worldNormal.y);
                half3 illumination = half3(.55, .59, .65) + key * half3(.37, .34, .29) + fill * .14 + hemisphere * .10;
                Varyings output;
                output.position = TransformObjectToHClip(position);
                output.colorFog = half4(a.color.rgb * illumination, ComputeFogFactor(output.position.z));
                return output;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                return half4(MixFog(i.colorFog.rgb, i.colorFog.a), 1);
            }
            ENDHLSL
        }
    }
}
