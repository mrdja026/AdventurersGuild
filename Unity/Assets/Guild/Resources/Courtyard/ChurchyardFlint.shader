Shader "Guild/ChurchyardFlint"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Vertex { float4 position : POSITION; float3 normal : NORMAL; };
            struct Pixel { float4 position : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; };
            Pixel Vert(Vertex v)
            {
                Pixel p;
                p.world=TransformObjectToWorld(v.position.xyz);
                p.position=TransformWorldToHClip(p.world);
                p.normal=TransformObjectToWorldNormal(v.normal);
                return p;
            }
            float Hash(float3 p) { return frac(sin(dot(p,float3(127.1,311.7,74.7)))*43758.5453); }
            float Noise(float3 p)
            {
                float3 i=floor(p), f=frac(p); f=f*f*(3-2*f);
                float a=lerp(Hash(i),Hash(i+float3(1,0,0)),f.x);
                float b=lerp(Hash(i+float3(0,1,0)),Hash(i+float3(1,1,0)),f.x);
                float c=lerp(Hash(i+float3(0,0,1)),Hash(i+float3(1,0,1)),f.x);
                float d=lerp(Hash(i+float3(0,1,1)),Hash(i+float3(1,1,1)),f.x);
                return lerp(lerp(a,b,f.y),lerp(c,d,f.y),f.z);
            }
            half4 Frag(Pixel p) : SV_Target
            {
                half coarse=Noise(p.world*3.7), fine=Noise(p.world*14.5);
                half grit=Noise(p.world*34);
                half3 pigment=lerp(half3(.057,.055,.043),half3(.295,.26,.207),smoothstep(.19,.81,.43*coarse+.33*fine+.24*grit));
                half lichen=smoothstep(.64,.82,Noise(p.world*5.2))*saturate(p.normal.y+.3);
                pigment=lerp(pigment,half3(.33,.34,.23),lichen*.45);
                Light sun=GetMainLight(TransformWorldToShadowCoord(p.world));
                half3 face=normalize(cross(ddy(p.world),ddx(p.world)));
                if (dot(face,p.normal)<0) face=-face;
                half direct=saturate(dot(normalize(p.normal+.75*face),sun.direction));
                half contact=lerp(.50,1,smoothstep(0,.4,p.world.y));
                return half4(pigment*contact*(half3(.16,.17,.19)+sun.color*sun.shadowAttenuation*(.025+.47*direct)),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
