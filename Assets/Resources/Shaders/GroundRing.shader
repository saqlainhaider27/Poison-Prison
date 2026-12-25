Shader "PoisonPrison/GroundRing" {
    Properties {
        [HDR] _Color ("Color", Color) = (0.4, 1, 0.3, 0.5)
        _RingWidth ("Ring Width", Range(0.01, 0.5)) = 0.08
        _Fill ("Fill", Range(0, 1)) = 0.3
        _Dashes ("Dashes", Float) = 0
        _Spin ("Spin", Float) = 0.3
        _Pulse ("Pulse Speed", Float) = 2
        _Swirl ("Swirl", Range(0, 1)) = 0.5
        _Glow ("Ring Glow", Float) = 1.5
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
                float _RingWidth;
                float _Fill;
                float _Dashes;
                float _Spin;
                float _Pulse;
                float _Swirl;
                float _Glow;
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
                float t = _Time.y;
                float ang = atan2(i.p.y, i.p.x) / 6.2831853;

                float edge = 1.0 - _RingWidth;
                float ring = smoothstep(edge - 0.05, edge, r) * (1.0 - smoothstep(0.97, 1.0, r));

                float d = frac(ang * max(_Dashes, 1.0) + t * _Spin);
                float dash = smoothstep(0.0, 0.06, d) * (1.0 - smoothstep(0.52, 0.58, d));
                dash = lerp(1.0, dash, step(0.5, _Dashes));

                float2 q = PPRotate(i.p, t * 0.25) * 2.6;
                float n = PPFbm(q + float2(t * 0.35, -t * 0.2));
                float inner = pow(saturate(r / edge), 2.2) * _Fill;
                inner *= lerp(1.0, saturate(n * 1.8 - 0.2), _Swirl);

                float pulse = 0.82 + 0.18 * sin(t * _Pulse);
                float ringA = ring * dash;
                float alpha = saturate(ringA + inner) * _Color.a * pulse;
                half3 col = _Color.rgb * (1.0 + ringA * _Glow + n * _Swirl * 0.15);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
