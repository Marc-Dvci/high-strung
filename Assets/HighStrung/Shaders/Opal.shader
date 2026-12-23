// The glass globe of a lamp. It glows from inside, brightest around the filament, and goes grey when the lamp is out.
Shader "High Strung/Opal"
{
    Properties
    {
        _Colour ("Colour of the light", Color) = (1, 0.80, 0.55, 1)
        _On ("How bright", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One Zero

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #include "Strung.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Colour;
                half _On;
            CBUFFER_END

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
                float height : TEXCOORD2;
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
                o.height = v.position.y;
                return o;
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 view = normalize(GetWorldSpaceViewDir(i.world));
                half facing = saturate(dot(normalize(i.normal), view));
                half core = pow(facing, 2.2);
                half3 glass = lerp(half3(0.022, 0.027, 0.040), half3(0.26, 0.25, 0.24), _HS_Awake) * (0.45 + 0.55 * facing);
                half3 warm = lerp(_Colour.rgb * half3(0.95, 0.62, 0.38), half3(1.0, 0.95, 0.86), core);
                half shape = 0.52 + 0.62 * core - 0.22 * saturate(i.height * 6);
                half3 colour = lerp(glass, warm * shape * 1.25, saturate(_On));
                colour += Surroundings(reflect(-view, normalize(i.normal))) * pow(1 - facing, 3) * 0.7;
                return half4(saturate(colour), 1);
            }
            ENDHLSL
        }
    }
}
