// Brass, iron and enamel: anything hard that the lamps light.
Shader "High Strung/Solid"
{
    Properties
    {
        _Colour ("Colour", Color) = (0.83, 0.61, 0.28, 1)
        _Metal ("Metal", Range(0, 1)) = 1
        _Gloss ("Gloss", Range(0, 1)) = 0.6
        [HDR] _Lit ("Light of its own", Color) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #pragma target 3.5
        #pragma multi_compile_instancing
        #include "Strung.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Colour, _Lit;
            half _Metal, _Gloss;
        CBUFFER_END

        struct Attributes
        {
            float4 position : POSITION;
            float3 normal : NORMAL;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One Zero

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world = TransformObjectToWorld(v.position.xyz);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.clip = TransformWorldToHClip(o.world);
                return o;
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 view = normalize(GetWorldSpaceViewDir(i.world));
                return half4(Shade(i.world, normalize(i.normal), view, _Colour.rgb, _Metal, _Gloss) + _Lit.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            float4 Vertex(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                return ShadowClip(TransformObjectToWorld(v.position.xyz), TransformObjectToWorldNormal(v.normal));
            }

            half4 Fragment() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            struct Varyings
            {
                float4 clip : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.clip = TransformObjectToHClip(v.position.xyz);
                return o;
            }

            half4 Fragment(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
