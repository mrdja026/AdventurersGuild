Shader "Guild/Remedy"
{
    Properties
    {
        _Tint ("Glow", Color) = (.2,1,.74,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            struct Pixel { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Pixel Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Pixel o;
                o.pos = TransformObjectToHClip(positionOS);
                o.uv = uv * 2 - 1;
                return o;
            }
            half4 Frag(Pixel i) : SV_Target
            {
                float d = length(i.uv);
                float2 p = abs(i.uv);
                float star = saturate(1 - min(p.x,p.y)*14 - max(p.x,p.y)*1.4);
                float glow = pow(saturate(1 - d),3);
                return half4(_Tint.rgb, _Tint.a * saturate(.9*star + .8*glow));
            }
            ENDHLSL
        }
    }
}
