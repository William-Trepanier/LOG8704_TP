Shader "Ship/HUD Sphere Highlight"
{
    Properties
    {
        [HDR] _Color ("Highlight color", Color) = (0.12, 1.1, 1.5, 0.35)
        _SurfaceOffset ("Surface offset in metres", Float) = 0.0008
        _ClipRadius ("Dome radius in mesh space", Float) = 0.046
        _MinHeight ("Dome bottom in mesh space", Float) = -0.0068
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+15" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _SurfaceOffset;
                float _ClipRadius;
                float _MinHeight;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionOS = input.positionOS.xyz;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                positionWS += TransformObjectToWorldNormal(input.normalOS) * _SurfaceOffset;
                output.positionCS = TransformWorldToHClip(positionWS);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                // The source mesh also contains the projector bezel. Highlight only
                // its central dome and leave the surrounding equipment unchanged.
                clip(_ClipRadius - length(input.positionOS.xz));
                clip(input.positionOS.y - _MinHeight);
                return _Color;
            }
            ENDHLSL
        }
    }
}
