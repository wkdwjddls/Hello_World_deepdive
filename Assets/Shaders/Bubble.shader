// 비눗방울. 그림 두 장(흐린 방울, 또렷한 방울)을 빛나는 정도에 따라 섞는다. 윤곽이 조금씩 출렁이고, 도구의 색과 금빛이 옅게 감돈다.
Shader "UI/Bubble"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _SoftTex ("Soft Bubble", 2D) = "black" {}
        _BrightTex ("Bright Bubble", 2D) = "black" {}
        _Extent ("Quad Size / Bubble Radius", Float) = 3.18
        _BodyColor ("Body Color", Color) = (0.42, 0.5, 0.62, 0.2)
        _TintColor ("Tint Color (A = Strength)", Color) = (1, 1, 1, 0)
        _GoldColor ("Gold Color", Color) = (1, 0.76, 0.3, 1)
        _GlowColor ("Glow Color", Color) = (1, 0.86, 0.5, 1)
        _Glow ("Glow", Range(0, 2)) = 0
        _Gold ("Gold", Range(0, 1)) = 0
        _Phase ("Phase", Float) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            sampler2D _SoftTex;
            sampler2D _BrightTex;
            float _Extent;
            fixed4 _BodyColor;
            fixed4 _TintColor;
            fixed4 _GoldColor;
            fixed4 _GlowColor;
            float _Glow;
            float _Gold;
            float _Phase;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            // 원본(320x315)에서 방울이 그려진 곳의 가운데와 반지름
            static const float2 ArtSize = float2(320, 315);
            static const float2 ArtCenter = float2(157, 158);
            static const float ArtRadius = 156.5;

            fixed4 frag (v2f i) : SV_Target
            {
                float time = _Time.y + _Phase * 7;
                float2 p = (i.uv - 0.5) * _Extent;
                float angle = atan2(p.y, p.x);
                float outline = 1 + 0.014 * sin(angle * 2 + time * 1.9) + 0.01 * sin(angle * 3 - time * 2.6);
                float r = length(p) / outline;
                float edge = fwidth(r) * 1.2;
                float inside = 1 - smoothstep(1 - edge, 1 + edge * 0.3, r);

                float2 uv = (ArtCenter + p / outline * ArtRadius) / ArtSize;
                float brightness = max(smoothstep(0.1, 1, _Glow), _Gold);
                fixed4 art = lerp(tex2D(_SoftTex, uv), tex2D(_BrightTex, uv), brightness);
                float light = dot(art.rgb, float3(0.3, 0.59, 0.11));

                // 그림의 밝고 어두움은 남기고 색조만 물들인다.
                float3 film = lerp(art.rgb, _TintColor.rgb * (0.45 + light), _TintColor.a * 0.7 * (1 - light * 0.6));
                film = lerp(film, _GoldColor.rgb * (0.5 + light), _Gold * 0.75);

                // 글자가 잘 보이도록 그림 뒤에 옅은 색을 깐다.
                float3 body = lerp(_BodyColor.rgb, _TintColor.rgb * 0.75, _TintColor.a);
                body = lerp(body, _GoldColor.rgb * 0.55, _Gold * 0.7);
                float alpha = art.a + _BodyColor.a * (1 - art.a);
                float3 color = lerp(body, film, art.a / max(alpha, 1e-3));

                // 가장자리로 갈수록 빛을 더 받는다.
                float rim = pow(1 - sqrt(saturate(1 - r * r)), 1.7);

                // 방울 둘레로 번지는 빛
                float halo = _Glow * 0.6 * exp(-max(0, r - 1) * 5.5) * saturate((_Extent * 0.5 - length(p)) * 3);
                color += _GlowColor.rgb * _Glow * rim * 0.35;

                fixed4 result;
                result.a = lerp(saturate(halo), alpha, inside);
                result.rgb = lerp(_GlowColor.rgb, color, inside);
                return result * i.color;
            }
            ENDCG
        }
    }
}
