// Drawn over the walls and furniture the headset has scanned. The room is dimmed, and wherever a lamp shines the dimming goes
// away, so the light seems to fall on the real room. Colour is premultiplied: alpha is how much of the real room is hidden.
Shader "High Strung/Room Light"
{
    Properties
    {
        _Warm ("Colour of the light", Color) = (1, 0.95, 0.86, 1)
        _Glow ("Light added on the surface", Range(0, 1)) = 0.125
        _Reveal ("How fast light clears the dark", Range(0, 8)) = 1.9
        _Plaster ("Colour of the surface when there is no camera image", Color) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry-10" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On
            Blend One Zero

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Warm;
                half4 _Plaster;
                half _Glow;
                half _Reveal;
            CBUFFER_END
            half _HS_Dark;
            half4 _HS_Night;

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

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
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                return o;
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 normal = normalize(i.normal);
                half3 sum = 0;
                uint count = GetAdditionalLightsCount();
                for (uint k = 0; k < count; k++)
                {
                    Light light = GetAdditionalLight(k, i.world, half4(1, 1, 1, 1));
                    half facing = saturate(abs(dot(normal, light.direction)) * 0.85 + 0.15);
                    sum += light.color * (light.distanceAttenuation * light.shadowAttenuation * facing);
                }
                half bright = dot(sum, half3(0.3, 0.6, 0.1));
                half clear = 1 - exp(-bright * _Reveal);
                half dark = _HS_Dark * (1 - clear);
                // Right under a lamp the light would burn out.
                sum *= rcp(1 + 0.16 * dot(sum, half3(0.3, 0.6, 0.1)));
                // Night is blue rather than black.
                half3 colour = _Warm.rgb * sum * _Glow + _HS_Night.rgb * dark;
                // Without a camera image the surface carries its own colour.
                colour += _Plaster.rgb * _Plaster.a * (sum * 0.9 + 0.012);
                half hide = max(dark, _Plaster.a);
                return half4(colour, saturate(hide));
            }
            ENDHLSL
        }
    }
}
