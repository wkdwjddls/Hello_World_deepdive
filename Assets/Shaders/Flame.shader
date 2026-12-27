// 촛불. 위로 갈수록 가늘어지며 일렁인다. 그림 대신 셰이더가 모양을 그린다.
Shader "UI/Flame"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _CoreColor ("Core Color", Color) = (1, 0.97, 0.8, 1)
        _MiddleColor ("Middle Color", Color) = (1, 0.76, 0.26, 1)
        _EdgeColor ("Edge Color", Color) = (1, 0.38, 0.08, 1)
        _BaseColor ("Base Color", Color) = (0.32, 0.42, 1, 1)
        _Sway ("Sway", Range(0, 1)) = 0.5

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
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float seed : TEXCOORD1; };
            fixed4 _CoreColor;
            fixed4 _MiddleColor;
            fixed4 _EdgeColor;
            fixed4 _BaseColor;
            float _Sway;
            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                // 서 있는 자리에 따라 저마다 다르게 일렁인다.
                o.seed = v.vertex.x * 0.004;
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
                // 끝이 살짝 길어졌다 짧아진다.
                float y = i.uv.y * (1.04 + 0.12 * noise(float2(i.seed * 3, time * 3.1)));
                float lean = noise(float2(i.seed, time * 1.1)) - 0.5;
                float ripple = noise(float2(i.seed + i.uv.y * 2.4 - time * 2.8, time * 0.6)) - 0.5;
                float x = (i.uv.x - 0.5) * 2 - (lean * 0.9 + ripple) * _Sway * y * y;
                float inY = step(0, 1 - y);
                float width = 0.92 * sqrt(saturate(y)) * pow(saturate(1 - y), 0.8) + 1e-3;
                float distance = abs(x) / width;
                float alpha = (1 - smoothstep(0.62, 1, distance)) * smoothstep(0, 0.05, y) * inY;
                float heat = saturate(1 - distance) * (1.15 - y * 0.75);
                float3 color = lerp(_EdgeColor.rgb, _MiddleColor.rgb, smoothstep(0.02, 0.32, heat));
                color = lerp(color, _CoreColor.rgb, smoothstep(0.3, 0.68, heat));
                color = lerp(color, _BaseColor.rgb, (1 - smoothstep(0.02, 0.16, y)) * 0.7);
                return fixed4(color, alpha) * i.color;
            }
            ENDCG
        }
    }
}
