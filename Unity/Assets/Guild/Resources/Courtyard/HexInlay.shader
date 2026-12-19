Shader "Guild/HexInlay"
{
    Properties { _Study("Study",Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Study;
            struct Pixel { float4 pos:SV_POSITION; float3 cell:TEXCOORD0; };
            Pixel Vert(float3 pos:POSITION, float3 cell:TEXCOORD0)
            {
                Pixel o;
                o.pos=TransformObjectToHClip(pos);
                o.cell=cell;
                return o;
            }
            half4 Frag(Pixel p):SV_Target
            {
                float2 v=abs(p.cell.xy);
                float edge=max(v.x,dot(v,float2(.5,.8660254)));
                float d=.78-edge;
                float pixel=max(fwidth(edge),.003);
                float mark=p.cell.z;
                if (_Study>.5)
                {
                    // Thin bone inlay and inset honey-coloured obstacle
                    // rings at the widths and radii of the Blender curves.
                    float ink=1-smoothstep(.007,.014+pixel*.34,d);
                    float shadow=1-smoothstep(.016,.035+pixel*.6,d);
                    float ring=mark*(1-smoothstep(.014,.024+pixel*.32,abs(d-.052)));
                    half3 bone=lerp(half3(.006,.004,.001),half3(.48,.325,.153),ink);
                    return half4(lerp(bone,half3(.87,.39,.051),ring),max(.89*ring,.79*shadow));
                }
                float groove=1-smoothstep(.004,.041+pixel,d);
                float rim=1-smoothstep(.002,.012+pixel*.58,abs(d-.014));
                float gold=mark*(1-smoothstep(.007,.022+pixel*.35,abs(d-.066)));
                half3 tone=lerp(half3(.009,.005,.002),half3(.62,.45,.245),rim*.74);
                tone=lerp(tone,half3(1,.53,.114),gold);
                return half4(tone,max(.84*gold,max(.74*groove,.73*rim)));
            }
            ENDHLSL
        }
    }
}
