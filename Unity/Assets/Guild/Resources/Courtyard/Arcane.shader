// Specialization of Excifroge's VFX Essential, MIT. See Credits.txt.
// Retain a single additive diffuse slot. The pose owns time, including pause.
Shader "Guild/Arcane"
{
    Properties
    {
        _DiffuseTex1 ("Light profile", 2D) = "white" {}
        _ColorRGBA ("Aura", Color) = (.78,.49,1,.93)
        _EmissionScaler ("Emission", Float) = 2.4
        _Diff1Angle ("Rotation", Float) = 12
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha One
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_DiffuseTex1);
            SAMPLER(sampler_DiffuseTex1);
            CBUFFER_START(UnityPerMaterial)
                float4 _DiffuseTex1_ST;
                half4 _ColorRGBA;
                float _EmissionScaler;
                float _Diff1Angle;
            CBUFFER_END

            float2 RotateUV(float2 uv, float angleDeg)
            {
                float s, c;
                sincos(radians(angleDeg), s, c);
                float2 p = uv - 0.5;
                return float2(c * p.x - s * p.y, s * p.x + c * p.y) + 0.5;
            }

            float2 SlotUV(float2 uv, float angleDeg, float4 st, float2 offset)
            {
                return RotateUV(uv, angleDeg) * st.xy + st.zw + offset;
            }

            struct Pixel { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            Pixel vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Pixel o;
                o.pos = TransformObjectToHClip(positionOS);
                o.uv = SlotUV(uv,_Diff1Angle,_DiffuseTex1_ST,float2(0,0));
                o.color = color;
                return o;
            }
            half4 frag(Pixel IN) : SV_Target
            {
                half4 mainColor = SAMPLE_TEXTURE2D(_DiffuseTex1,sampler_DiffuseTex1,IN.uv);
                half gate = IN.color.a * _ColorRGBA.a;
                half4 finalColor;
                finalColor.rgb = mainColor.rgb * IN.color.rgb * _ColorRGBA.rgb * (half)_EmissionScaler;
                finalColor.a = saturate(mainColor.a) * gate;
                return finalColor;
            }
            ENDHLSL
        }
    }
}
