Shader "Guild/HearthFlame"
{
    Properties { _Seconds("Fire time",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Seconds;
            CBUFFER_END
            struct Pixel { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float phase:TEXCOORD1; };
            Pixel Vert(float3 position:POSITION, float2 uv:TEXCOORD0)
            {
                Pixel p;
                p.pos=TransformObjectToHClip(position);
                p.uv=uv;
                p.phase=TransformObjectToWorld(float3(0,0,0)).x*23;
                return p;
            }
            half4 Frag(Pixel p):SV_Target
            {
                float y=p.uv.y;
                float t=y*9-_Seconds*7+p.phase;
                float x=p.uv.x*2-1+y*(.34*sin(t)+.13*sin(2.71*t));
                float edge=abs(x)+pow(y,1.45)+.09*sin(t*2+x*6);
                float shape=(1-smoothstep(.52,.95,edge))*smoothstep(0,.23,y);
                float heat=1-smoothstep(.12,.65,edge+y*.34);
                return half4(lerp(half3(1.5,.155,.009),half3(2.6,1.35,.21),heat),shape*.79);
            }
            ENDHLSL
        }
    }
}
