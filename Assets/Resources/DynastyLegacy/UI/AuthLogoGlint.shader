Shader "DynastyLegacy/UI/AuthLogoGlint"
{
    Properties
    {
        [PerRendererData] _MainTex ("Logo", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct Attributes
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _Color;
            float4 _ClipRect;

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.vertex);
                output.local = input.vertex.xy;
                output.uv = input.uv;
                output.color = input.color * _Color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 logo = tex2D(_MainTex, input.uv);
                // Let the metallic highlight rest between passes.
                float cycle = frac((_Time.y + 4.1) / 4.8);
                float sweep = lerp(-0.32, 1.32, saturate(cycle * 4.2));
                float distanceToSweep = abs(input.uv.x - 0.24 * (input.uv.y - 0.5) - sweep);
                half highlight = 1.0 - smoothstep(0.003, 0.064, distanceToSweep);
                half luma = dot(logo.rgb, half3(0.2126, 0.7152, 0.0722));
                logo.rgb = lerp(logo.rgb, half3(0.92, 0.97, 1.0),
                    highlight * (0.17 + 0.55 * smoothstep(0.17, 0.82, luma)));
                logo *= input.color;
                #ifdef UNITY_UI_CLIP_RECT
                logo.a *= UnityGet2DClipping(input.local, _ClipRect);
                #endif
                return logo;
            }
            ENDCG
        }
    }
}
