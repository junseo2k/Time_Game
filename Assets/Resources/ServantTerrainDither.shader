Shader "Game/ServantTerrainDither"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [PerRendererData] _Coverage ("Coverage", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Coverage;

            struct VertexInput
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct FragmentInput
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD1;
                float4 color : COLOR;
            };

            FragmentInput Vertex(VertexInput input)
            {
                FragmentInput output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                output.world = mul(unity_ObjectToWorld, input.position).xy;
                output.color = input.color;
                return output;
            }

            float Bayer2(float2 bit)
            {
                return 2.0 * bit.x + 3.0 * bit.y - 4.0 * bit.x * bit.y;
            }

            float4 Fragment(FragmentInput input) : SV_Target
            {
                float2 pixel = floor(input.world * 32.0);
                float2 low = pixel - 2.0 * floor(pixel / 2.0);
                float2 high = floor(pixel / 2.0) - 2.0 * floor(pixel / 4.0);
                float threshold = (4.0 * Bayer2(low) + Bayer2(high) + 0.5) / 16.0;
                clip(_Coverage - threshold);
                return tex2D(_MainTex, input.uv) * input.color;
            }
            ENDHLSL
        }
    }
}
