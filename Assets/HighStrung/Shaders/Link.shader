// Every cord and spring. The mesh is a straight strip; this shader bends it along a curve through four points, winds it into a
// coil if it is a spring, and shivers it when it has been plucked. Moving a link costs a few numbers and no new mesh.
Shader "High Strung/Link"
{
    Properties
    {
        _Colour ("Colour", Color) = (0.7, 0.1, 0.06, 1)
        _Second ("Second colour of the braid", Color) = (0.9, 0.86, 0.8, 1)
        _Metal ("Metal", Range(0, 1)) = 0
        _Gloss ("Gloss", Range(0, 1)) = 0.2
        _Radius ("Thickness", Float) = 0.004
        _Coil ("Coil radius, 0 for a cord", Float) = 0
        _Turns ("Turns", Float) = 26
        _Braid ("Braid repeats", Float) = 120
        [HDR] _Lit ("Highlight", Color) = (0, 0, 0, 0)
        _P0 ("Start", Vector) = (0, 0, 0, 0)
        _P1 ("First handle", Vector) = (0, 0, 0, 0)
        _P2 ("Second handle", Vector) = (0, 0, 0, 0)
        _P3 ("End", Vector) = (0, -1, 0, 0)
        _Shiver ("Shiver, w is how many waves", Vector) = (0, 0, 0, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #pragma target 3.5
        #pragma multi_compile_instancing
        #include "Strung.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Colour, _Second, _Lit;
            half _Metal, _Gloss;
            float _Radius, _Coil, _Turns, _Braid;
            float4 _P0, _P1, _P2, _P3, _Shiver;
        CBUFFER_END

        struct Attributes
        {
            float2 place : TEXCOORD0; // x around the strand, y along it
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        void Bend(float2 place, out float3 world, out float3 normal)
        {
            float t = place.y, s = 1 - t;
            float3 centre = _P0.xyz * (s * s * s) + _P1.xyz * (3 * s * s * t) + _P2.xyz * (3 * s * t * t) + _P3.xyz * (t * t * t);
            float3 along = 3 * (s * s * (_P1.xyz - _P0.xyz) + 2 * s * t * (_P2.xyz - _P1.xyz) + t * t * (_P3.xyz - _P2.xyz));
            centre += _Shiver.xyz * sin(3.14159265 * t * _Shiver.w);
            float3 whole = _P3.xyz - _P0.xyz;
            along = dot(along, along) > 1e-8 ? along : whole + float3(0, 1e-5, 0);
            float3 u = normalize(along);
            // The viewer faces the rig along z, so z is never close to the direction of a link.
            float3 side = normalize(cross(u, abs(u.z) < 0.9 ? float3(0, 0, 1) : float3(1, 0, 0)));
            float3 out_ = cross(u, side);
            float around = place.x * 6.2831853;
            if (_Coil > 0)
            {
                float phase = t * _Turns * 6.2831853;
                // The coil narrows to an eye at both ends.
                float ends = smoothstep(0, 0.045, t) * smoothstep(0, 0.045, s);
                float radius = _Coil * lerp(0.12, 1, ends);
                float3 spoke = side * cos(phase) + out_ * sin(phase);
                float3 turn = side * -sin(phase) + out_ * cos(phase);
                float3 wire = normalize(along + turn * radius * _Turns * 6.2831853);
                float3 lift = cross(wire, spoke);
                centre += spoke * radius;
                normal = spoke * cos(around) + lift * sin(around);
            }
            else normal = side * cos(around) + out_ * sin(around);
            world = centre + normal * _Radius;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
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
                float2 place : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 normal;
                Bend(v.place, o.world, normal);
                o.normal = normal;
                o.clip = TransformWorldToHClip(o.world);
                o.place = v.place;
                return o;
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 colour = _Colour.rgb;
                half3 normal = normalize(i.normal);
                if (_Coil <= 0)
                {
                    // Two sets of strands crossing, with a fleck of the second colour, fading out before it can shimmer.
                    float2 p = float2(i.place.x * 4, i.place.y * _Braid);
                    float a = abs(frac(p.x + p.y) - 0.5) * 2, b = abs(frac(p.x - p.y) - 0.5) * 2;
                    float fine = saturate(1.4 - max(fwidth(p.x), fwidth(p.y)) * 2.2);
                    float strand = lerp(0.72, max(a, b), fine);
                    float fleck = lerp(0.08, step(0.80, frac(p.x * 0.5 + p.y * 0.5)), fine);
                    colour = lerp(colour, _Second.rgb, fleck * _Second.a) * lerp(0.55, 1.12, strand);
                }
                half3 view = normalize(GetWorldSpaceViewDir(i.world));
                half3 lit = Shade(i.world, normal, view, colour, _Metal, _Gloss);
                return half4(lit + _Lit.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            float4 Vertex(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 world, normal;
                Bend(v.place, world, normal);
                return ShadowClip(world, normal);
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
                float3 world, normal;
                Bend(v.place, world, normal);
                o.clip = TransformWorldToHClip(world);
                return o;
            }

            half4 Fragment(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
