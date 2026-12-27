// 비눗방울. 얇은 막 위로 무지갯빛이 흐르고 윤곽이 조금씩 출렁인다. 그림 대신 셰이더가 모양을 그린다.
Shader "UI/Bubble"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Extent ("Quad Size / Bubble Radius", Float) = 3.18
        _BodyColor ("Body Color", Color) = (0.42, 0.62, 0.7, 0.42)
        _RimColor ("Rim Color", Color) = (0.86, 0.96, 1, 0.95)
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

            float _Extent;
            fixed4 _BodyColor;
            fixed4 _RimColor;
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

            float hash (float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float noise (float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y);
            }

            // 방향이 angle인 곳을 중심으로 한 활 모양의 반사광
            float arc (float2 p, float angle, float radius, float thickness, float span)
            {
                float2 axis = float2(cos(angle), sin(angle));
                float along = dot(normalize(p + 1e-4), axis);
                float band = 1 - smoothstep(0, thickness, abs(length(p) - radius));
                return band * smoothstep(cos(span), lerp(cos(span), 1, 0.6), along);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float time = _Time.y + _Phase * 7;
                float2 p = (i.uv - 0.5) * _Extent;
                float angle = atan2(p.y, p.x);
                float outline = 1 + 0.014 * sin(angle * 2 + time * 1.9) + 0.01 * sin(angle * 3 - time * 2.6);
                float r = length(p) / outline;
                float edge = fwidth(r) * 1.2;
                float inside = 1 - smoothstep(1 - edge, 1 + edge * 0.3, r);

                // 가장자리로 갈수록 막이 두껍게 보인다.
                float depth = sqrt(saturate(1 - r * r));
                float rim = pow(1 - depth, 1.7);

                // 막의 두께에 따라 색이 달라지는 무지갯빛이 천천히 흘러내린다.
                float2 flow = p * 1.5 + float2(time * 0.09, time * 0.16);
                float swirl = noise(flow + noise(flow * 1.7 - time * 0.13) * 1.6);
                float film = swirl * 1.5 + r * 1.3 + p.y * 0.35 + time * 0.05;
                float3 rainbow = 0.5 + 0.5 * cos(6.2832 * (film + float3(0, 0.33, 0.67)));
                rainbow = lerp(float3(1, 1, 1), rainbow, 0.62);
                float3 gold = _GoldColor.rgb * (0.75 + 0.45 * swirl);

                // 무지갯빛의 밝고 어두움은 남기고 색조만 물들인다.
                float3 tintedRim = lerp(_RimColor.rgb * rainbow, _TintColor.rgb * (0.7 + 0.5 * rainbow), _TintColor.a);
                float3 tintedBody = lerp(_BodyColor.rgb, _TintColor.rgb * 0.75, _TintColor.a);
                float3 shell = lerp(tintedRim, gold, _Gold * 0.8);
                float3 color = lerp(lerp(tintedBody, gold * 0.55, _Gold * 0.6), shell, saturate(rim * 1.15 + 0.1 * swirl));
                float alpha = lerp(_BodyColor.a, _RimColor.a, saturate(rim * 1.3));

                // 빛이 비치는 창과 바닥의 반사
                float drift = sin(time * 0.7) * 0.08;
                float shine = arc(p, 2.1 + drift, 0.79, 0.075, 0.55);
                shine += 1 - smoothstep(0.03, 0.075, length(p - 0.79 * float2(cos(2.78 + drift), sin(2.78 + drift))));
                shine += 0.4 * arc(p, -0.75 + drift, 0.83, 0.06, 0.5);
                shine = saturate(shine);
                color = lerp(color, float3(1, 1, 1), shine);
                alpha = max(alpha, shine * 0.95);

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
