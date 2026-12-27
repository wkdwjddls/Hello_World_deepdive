// 화면 테두리를 따라 차오르는 게이지. 위쪽 가운데에서 시작해 양옆으로 갈라져 내려가고, 가득 차면 아래쪽 가운데에서 만난다.
Shader "UI/EdgeGauge"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _FillColor ("Fill Color", Color) = (0.85, 0.3, 0.25, 1)
        _TrackColor ("Track Color", Color) = (0.05, 0.06, 0.1, 0.6)
        _Fill ("Fill", Range(0, 1)) = 0
        _Alarm ("Alarm", Range(0, 1)) = 0
        _Size ("Rect Size", Vector) = (1920, 1080, 0, 0)
        _Inset ("Inset", Float) = 8
        _Thickness ("Thickness", Float) = 16
        _GlowWidth ("Glow Width", Float) = 70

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
            fixed4 _FillColor;
            fixed4 _TrackColor;
            float _Fill;
            float _Alarm;
            float4 _Size;
            float _Inset;
            float _Thickness;
            float _GlowWidth;
            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }
            // 알파를 곱해 둔 색을 위에 덮는다.
            float4 over (float4 top, float4 bottom) { return top + bottom * (1 - top.a); }
            float4 premultiply (fixed4 color, float alpha) { return float4(color.rgb, 1) * color.a * alpha; }
            fixed4 frag (v2f i) : SV_Target
            {
                float2 half_ = _Size.xy * 0.5;
                float2 p = (i.uv - 0.5) * _Size.xy;
                float x = abs(p.x);
                float2 gap = half_ - abs(p);
                float edge = min(gap.x, gap.y);

                // 위쪽 가운데에서 테두리를 따라 잰 거리 (아래쪽 가운데가 끝)
                float along = gap.x < gap.y ? half_.x + half_.y - p.y : (p.y > 0 ? x : _Size.x + _Size.y - x);
                float total = _Size.x + _Size.y;
                float reach = _Fill * total;
                // 앞머리는 살짝 일렁이고, 다 차거나 비면 정확히 맞는다.
                reach += sin(_Time.y * 5 + edge * 0.25) * 3 * step(0.001, _Fill) * step(_Fill, 0.999);
                float filled = smoothstep(1, -1, along - reach) * step(0.001, _Fill);

                float inner = _Inset + _Thickness;
                float bar = smoothstep(_Inset - 1, _Inset, edge) * smoothstep(inner + 1, inner, edge);

                // 가운데가 도톰해 보이는 결과, 천천히 흐르는 빛
                float middle = 1 - abs((edge - _Inset) / _Thickness * 2 - 1);
                float flow = 0.5 + 0.5 * sin(along * 0.012 - _Time.y * 2.5);
                float tip = exp(-max(0, reach - along) / 40);
                float3 body = _FillColor.rgb * (0.7 + 0.45 * middle + 0.18 * flow + 0.35 * _Alarm) + tip * 0.35;

                float4 result = premultiply(_TrackColor, bar);
                result = over(float4(body, 1) * bar * filled, result);

                // 찬 부분에서 화면 안쪽으로 번지는 빛
                float away = max(0, edge - inner);
                float glow = exp(-away / _GlowWidth * 3.2) * step(inner, edge) * smoothstep(30, -30, along - reach) * step(0.001, _Fill);
                glow *= 0.18 + 0.3 * _Fill + 0.3 * _Alarm;
                result = over(float4(_FillColor.rgb, 1) * saturate(glow), result);
                return result * i.color.a;
            }
            ENDCG
        }
    }
}
