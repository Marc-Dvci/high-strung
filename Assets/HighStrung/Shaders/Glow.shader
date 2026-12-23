// Light in the air around a lamp or a spark: added to whatever is behind it, the real room included.
Shader "High Strung/Glow"
{
    Properties
    {
        [HDR] _Colour ("Colour", Color) = (1, 0.7, 0.4, 1)
        _Fall ("How fast it fades", Range(0.5, 8)) = 2.4
        _Hole ("Ring instead of a disc", Range(0, 1)) = 0
        _Fill ("How much of the ring is drawn", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One, Zero One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Colour;
                half _Fall, _Hole, _Fill;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.clip = TransformObjectToHClip(v.position.xyz);
                o.uv = v.uv * 2 - 1;
                o.tint = v.tint;
                return o;
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float r = length(i.uv);
                half disc = pow(saturate(1 - r), _Fall);
                half edge = fwidth(r) * 1.5;
                half ring = smoothstep(0.74 - edge, 0.74 + edge, r) * smoothstep(0.90 + edge, 0.90 - edge, r);
                half turn = frac(atan2(i.uv.x, i.uv.y) / 6.2831853 + 1);
                ring *= step(turn, _Fill);
                half shape = lerp(disc, ring, _Hole);
                // A little noise hides the steps of the gradient in the dark.
                half noise = frac(sin(dot(i.clip.xy, float2(12.9898, 78.233))) * 43758.5453) - 0.5;
                half3 colour = _Colour.rgb * i.tint.rgb * i.tint.a * shape;
                return half4(max(0, colour + noise / 255 * step(0.001, shape)), 0);
            }
            ENDHLSL
        }
    }
}
