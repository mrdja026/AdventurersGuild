Shader "Guild/Selection"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Pixel { float4 pos:SV_POSITION; half4 tint:COLOR; };
            float _Ward;
            Pixel Vert(float3 positionOS:POSITION,half4 tint:COLOR)
            {
                Pixel p;
                p.pos=TransformObjectToHClip(positionOS);
                p.tint=lerp(half4(1,.72,.12,1),tint,_Ward);
                return p;
            }
            half4 Frag(Pixel p) : SV_Target { return p.tint; }
            ENDHLSL
        }
    }
}
