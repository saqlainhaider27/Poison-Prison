Shader "PoisonPrison/InfectedGlow" {
    Properties {
        [HDR] _GlowColor ("Glow Color", Color) = (0.35, 1, 0.25, 1)
        _Power ("Rim Power", Range(0.5, 8)) = 2.6
        _Pulse ("Pulse Speed", Float) = 3
        _Strength ("Strength", Range(0, 3)) = 1
    }
    SubShader {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PPNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _GlowColor;
                float _Power;
                float _Pulse;
                float _Strength;
            CBUFFER_END

            struct Attributes {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes i) {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target {
                float3 n = normalize(i.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                float rim = pow(1.0 - saturate(dot(n, v)), _Power);
                float t = _Time.y;
                float veins = PPFbm(float2(i.positionWS.x + i.positionWS.z, i.positionWS.y * 2.0) * 2.5 - float2(0.0, t * 1.2));
                veins = smoothstep(0.45, 0.8, veins);
                float pulse = 0.7 + 0.3 * sin(t * _Pulse + i.positionWS.x * 0.7);
                float glow = (rim + veins * 0.12) * pulse * _Strength;
                return half4(_GlowColor.rgb * glow, 1.0);
            }
            ENDHLSL
        }
    }
}
