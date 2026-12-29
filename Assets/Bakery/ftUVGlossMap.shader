Shader "Hidden/ftUVGlossMap"
{
    Properties
    {
        _MainTex ("Base map (gloss is alpha)", 2D) = "white" { }
        //_Metallic ("Metalness", Range(0.0, 1.0)) = 0.0
        _SpecularTint ("Specular tint", Vector) = (1,1,1,1)
    }
    SubShader
    {
        Pass
        {
            //Name "META"
            //Tags {"LightMode"="Meta"}
            Cull Off
            CGPROGRAM

            #define UNITY_PASS_META
            #include "UnityStandardMeta.cginc"

            //float4 _MainTex_scaleOffset;
            
            float4 _SpecularTint;

            struct v2f_meta2
            {
                float4 pos      : SV_POSITION;
                float2 uv       : TEXCOORD0;
            };

            v2f_meta2 vert_meta2 (VertexInput v)
            {
                v2f_meta2 o;
                o.pos = float4(((v.uv1.xy * unity_LightmapST.xy + unity_LightmapST.zw)*2-1) * float2(1,-1), 0.5, 1);
                o.uv = v.uv0;// * _MainTex_scaleOffset.xy + _MainTex_scaleOffset.zw;
                return o;
            }

            float4 frag_meta2 (v2f_meta2 i): SV_Target
            {
                float4 tex = tex2D(_MainTex, i.uv);
                float roughness = 1-tex.a * _SpecularTint.a;

                //float metallic = _Metallic;
                //float3 specularColor = lerp(unity_ColorSpaceDielectricSpec.rgb, tex.rgb, metallic);

                float3 specularColor = tex.rgb * _SpecularTint.rgb;

                return float4(specularColor, roughness);
            }

            #pragma vertex vert_meta2
            #pragma fragment frag_meta2
            ENDCG
        }
    }
}
