// 3D TextMesh text that is hidden behind walls. The built-in font material uses
// ZTest [unity_GUIZTestMode], which a Screen Space Overlay canvas leaves at "always",
// so world labels drew through geometry. This one always depth-tests.
Shader "Jam/WorldText"
{
    Properties
    {
        _MainTex("Font texture", 2D) = "white" {}
        _Color("Text color", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Pass
        {
            Name "JamWorldText"
            Cull Back // seen from behind, a sign is not drawn mirrored
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex TextVertex
            #pragma fragment TextFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
            CBUFFER_END

            struct TextAttributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct TextVaryings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            TextVaryings TextVertex(TextAttributes input)
            {
                TextVaryings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color * _Color;
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                return output;
            }

            half4 TextFragment(TextVaryings input) : SV_Target
            {
                half4 color = input.color;
                // Dynamic font atlases are alpha-only: coverage lives in the alpha channel.
                color.a *= SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                return color;
            }
            ENDHLSL
        }
    }
}
