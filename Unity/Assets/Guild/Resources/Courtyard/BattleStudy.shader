Shader "Guild/BattleStudy"
{
    Properties { _LightMap("Cycles surface lighting",2D)="white"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_LightMap); SAMPLER(sampler_LightMap);
            struct Pixel {float4 position:SV_POSITION; float3 world:TEXCOORD0; float2 uv:TEXCOORD1;};
            Pixel Vert(float3 p:POSITION)
            {
                Pixel o;
                o.world=TransformObjectToWorld(p);
                o.position=TransformWorldToHClip(o.world);
                // Project along the study's fixed orthographic view. UVs stay
                // on the 3D objects as Track action pans and zooms the camera.
                float up=dot(float2(p.y,p.z-.81),normalize(float2(18.81,25)));
                o.uv=.5+float2(p.x,up)/float2(28.8,18);
                return o;
            }
            half4 Frag(Pixel p):SV_Target
            {
                half3 baked=SAMPLE_TEXTURE2D(_LightMap,sampler_LightMap,p.uv).rgb;
                Light sun=GetMainLight(TransformWorldToShadowCoord(p.world));
                half3 shade=lerp(half3(.20,.21,.23),half3(1,1,1),sun.shadowAttenuation);
                float2 edge=min(p.uv,1-p.uv);
                return half4(baked*shade*smoothstep(0,.046,min(edge.x,edge.y)),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
