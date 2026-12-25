Shader "PoisonPrison/ToxicSplash" {
    Properties {
        [HDR] _Color ("Color", Color) = (0.4, 1, 0.45, 1)
        _Progress ("Progress", Range(0, 1)) = 0
        _Seed ("Seed", Float) = 0
    }
    SubShader {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PPNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Progress;
                float _Seed;
            CBUFFER_END

            struct Attributes {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings {
                float4 positionCS : SV_POSITION;
                float2 p : TEXCOORD0;
                float up : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes i) {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.p = i.positionOS.xz * 2.0;
                o.up = i.normalOS.y;
                return o;
            }

            half4 frag(Varyings i) : SV_Target {
                clip(i.up - 0.5);
                float r = length(i.p);
                clip(1.0 - r);
                float pr = saturate(_Progress);
                float2 seed = float2(_Seed * 13.7, _Seed * 7.3);

                float wobble = (PPNoise(normalize(i.p + 1e-4) * 3.0 + seed) - 0.5) * 0.12;
                float front = sqrt(pr) * 0.96 + wobble;
                float ring = exp(-pow((r - front) / 0.06, 2.0)) * (1.0 - pr * 0.7);

                float blob = PPFbm(i.p * 3.2 + seed);
                float splat = PPFbm(i.p * 7.5 + seed * 1.7);
                float inside = 1.0 - smoothstep(front - 0.04, front + 0.02, r);
                float liquid = smoothstep(pr * 0.95 - 0.05, pr * 0.95 + 0.08, blob * 0.75 + splat * 0.35) * inside;

                float bubbles = smoothstep(0.78, 0.92, PPNoise(i.p * 16.0 + seed + _Time.y * 0.5)) * liquid;
                float fade = 1.0 - smoothstep(0.82, 1.0, pr);

                float alpha = saturate(ring + liquid * 0.6 + bubbles * 0.3) * fade * _Color.a;
                half3 col = _Color.rgb * (0.7 + ring * 0.9 + bubbles * 0.6 + splat * 0.2);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
