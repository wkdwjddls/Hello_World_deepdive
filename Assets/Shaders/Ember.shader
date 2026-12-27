// 떨어지는 불씨. 촛불의 불꽃과 닮은 작고 둥근 불방울과, 주위를 은은하게 비추는 빛을 그린다. 알파가 낮을수록 식어서 붉어진다.
Shader "UI/Ember"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _CoreColor ("Core Color", Color) = (1, 0.93, 0.7, 1)
        _MiddleColor ("Middle Color", Color) = (1, 0.7, 0.28, 1)
        _EdgeColor ("Edge Color", Color) = (0.95, 0.4, 0.12, 1)
        _LightColor ("Light Color", Color) = (1, 0.58, 0.24, 1)
        _CoreY ("Core Height", Range(0, 1)) = 0.45
        _Extent ("Quad Size / Ember Size", Float) = 5.2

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
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            fixed4 _CoreColor;
            fixed4 _MiddleColor;
            fixed4 _EdgeColor;
            fixed4 _LightColor;
            float _CoreY;
            float _Extent;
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
            fixed4 frag (v2f i) : SV_Target
            {
                float time = _Time.y;
                // 불방울의 크기를 1로 본 좌표. 불방울의 통통한 아랫부분이 (0, 0)이다.
                float2 p = (i.uv - float2(0.5, _CoreY)) * _Extent;
                float warmth = i.color.a;
                float breath = noise(float2(time * 3.2, 3.7));

                // 아래는 둥글고 위로 갈수록 가늘어지며, 끝만 하늘거린다.
                float y = (p.y + 0.3) / (0.92 + 0.16 * breath);
                float up = saturate(y);
                float x = p.x - (noise(float2(up * 1.6 - time * 2.2, time * 0.7)) - 0.5) * 0.42 * up * up;
                float width = 0.62 * sqrt(up) * pow(1 - up, 0.85) + 1e-3;
                float distance = abs(x) / width;
                float inside = step(0, y) * step(y, 1);
                // 윤곽을 풀어 빛 속에 녹아들게 한다.
                float drop = (1 - smoothstep(0.35, 1.05, distance)) * smoothstep(0, 0.12, y) * inside;
                float heat = saturate(1 - distance) * (1.2 - up * 0.8) * lerp(0.35, 1, warmth);
                float3 body = lerp(_EdgeColor.rgb, _MiddleColor.rgb, smoothstep(0.02, 0.4, heat));
                body = lerp(body, _CoreColor.rgb, smoothstep(0.35, 0.8, heat));

                // 뒤를 가리지 않고 밝히기만 하는 빛. 가까운 빛과 멀리 퍼지는 빛을 겹친다.
                float r = length(p - float2(0, 0.05));
                float light = 0.5 * exp(-r * r * 2.6) + 0.2 * exp(-r * 1.5);
                light *= 0.85 + 0.3 * breath;
                float2 border = min(i.uv, 1 - i.uv);
                light *= smoothstep(0, 0.25, min(border.x, border.y));

                fixed4 result;
                result.rgb = body * drop + _LightColor.rgb * light * (1 - drop);
                result.a = drop;
                result.rgb *= i.color.rgb;
                return result * i.color.a;
            }
            ENDCG
        }
    }
}
