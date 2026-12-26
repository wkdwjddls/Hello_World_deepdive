// 그림을 한 방향으로 부드럽게 번지게 한다. 가로와 세로로 번갈아 여러 번 쓴다.
Shader "Hidden/SoftBlur"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Direction ("Direction", Vector) = (1, 0, 0, 0)
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _Direction;

            fixed4 frag (v2f_img i) : SV_Target
            {
                float2 texel = _Direction.xy * _MainTex_TexelSize.xy;
                // 두 칸 사이를 읽어 적은 횟수로 넓게 번지게 한다.
                fixed3 color = tex2D(_MainTex, i.uv).rgb * 0.227027;
                color += (tex2D(_MainTex, i.uv + texel * 1.384615).rgb + tex2D(_MainTex, i.uv - texel * 1.384615).rgb) * 0.316216;
                color += (tex2D(_MainTex, i.uv + texel * 3.230769).rgb + tex2D(_MainTex, i.uv - texel * 3.230769).rgb) * 0.070270;
                return fixed4(color, 1);
            }
            ENDCG
        }
    }
}
