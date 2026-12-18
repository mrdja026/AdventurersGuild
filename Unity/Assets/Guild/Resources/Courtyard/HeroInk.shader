// Depth branch of Triple A Studios' outline technique, adapted from the MIT
// graph for a small camera-facing patch in the orthographic courtyard.
// Use URP's depth copy directly. No full-screen pass or normals camera.
Shader "Guild/HeroInk"
{
    Properties
    {
        _OutlineColor ("Ink", Color) = (.19,.088,.055,.62)
        _OutlineScale ("Pixel width", Float) = 1.25
        _DepthThreshold ("Depth step in metres", Float) = .27
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineScale;
                float _DepthThreshold;
            CBUFFER_END
            struct Pixel { float4 pos : SV_POSITION; float3 offset : TEXCOORD0; };
            Pixel Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Pixel o;
                o.pos=TransformObjectToHClip(positionOS);
                o.offset=float3(uv*2-1,-TransformWorldToView(TransformObjectToWorld(float3(0,0,0))).z);
                return o;
            }
            float Eye(float2 uv) { return LinearDepthToEyeDepth(SampleSceneDepth(uv)); }
            half4 Frag(Pixel i) : SV_Target
            {
                float2 uv=GetNormalizedScreenSpaceUV(i.pos);
                float2 p=.5*_OutlineScale/_ScaledScreenParams.xy;
                float a=Eye(uv+p), b=Eye(uv-p), c=Eye(uv+float2(p.x,-p.y)), d=Eye(uv+float2(-p.x,p.y));
                float roberts=length(float2(a-b,c-d));
                float edge=smoothstep(_DepthThreshold,_DepthThreshold+.5,roberts);
                float front=min(min(a,b),min(c,d));
                float mask=1-smoothstep(.68,1.18,abs(front-i.offset.z));
                mask*=1-smoothstep(.63,1,length(i.offset.xy));
                return half4(_OutlineColor.rgb,_OutlineColor.a*edge*mask);
            }
            ENDHLSL
        }
    }
}
