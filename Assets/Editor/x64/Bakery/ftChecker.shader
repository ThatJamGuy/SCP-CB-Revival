Shader "Hidden/ftChecker"
{
	Properties
	{
		_MainTex ("Texture", 2D) = "white" {}
	}

    SubShader
    {

        Pass
        {
            Tags { "RenderType"="Opaque" "LightMode"="ForwardBase" }
            LOD 200

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            // Use shader model 3.0 target, to get nicer looking lighting
            #pragma target 3.0

            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float bakeryLightmapSize;
            float3 bakeryLightmapID;

            struct Input
            {
                float4 vertex : SV_POSITION;
                float2 texcoord1 : TEXCOORD0;
            };

            half _Glossiness;
            half _Metallic;
            float4 _Color;

            float2 pri( in float2 x )
            {
                // see https://www.shadertoy.com/view/MtffWs
                float2 h = frac(x/2.0)-0.5;
                return x*0.5 + h*(1.0-2.0*abs(h));
            }

            float2 tri( in float2 x )
            {
                float2 h = frac(x/2.0)-0.5;
                return 1.0-2.0*abs(h);
            }

            struct vinput
            {
                float4 vertex : POSITION;
                float2 texcoord1 : TEXCOORD1;
            };

            void vert (in vinput v, out Input o)
            {
                o.vertex = mul(unity_MatrixVP, mul(unity_ObjectToWorld, v.vertex));
                o.texcoord1 = v.texcoord1 * unity_LightmapST.xy + unity_LightmapST.zw;
            }

            float4 frag (Input IN) : SV_Target0
            {
                // Filtered checker from https://www.shadertoy.com/view/llffWs
                float2 uv = IN.texcoord1 * bakeryLightmapSize;// * 0.5f;
                float2 uvDx = ddx(uv);
                float2 uvDy = ddy(uv);

                float2 w = max(abs(uvDx), abs(uvDy)) + 0.01;   // filter kernel
                float2 i = (tri(uv+0.5*w)-tri(uv-0.5*w))/w;    // analytical integral (box filter)
                float checker = 0.5 - 0.5*i.x*i.y;              // xor pattern

                float3 color = DecodeLightmap(UNITY_SAMPLE_TEX2D(unity_Lightmap, IN.texcoord1));
                color = lerp(saturate(color), checker * bakeryLightmapID, 0.5f);

                return float4(color,1);
            }
            ENDHLSL
        }
    }
    FallBack "Diffuse"
}
