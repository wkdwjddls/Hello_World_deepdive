// 떨어지는 불씨. 달아오른 심과 그 둘레로 번지는 빛, 위로 끌리는 불꼬리를 그린다. 심은 그림의 가운데보다 아래에 있다.
Shader "UI/Ember"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _CoreColor ("Core Color", Color) = (1, 0.96, 0.78, 1)
        _MiddleColor ("Middle Color", Color) = (1, 0.66, 0.18, 1)
        _EdgeColor ("Edge Color", Color) = (1, 0.24, 0.04, 1)
        _CoreY ("Core Height", Range(0, 1)) = 0.3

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
            float _CoreY;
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
                // 심이 (0, 0)이고, 위쪽 끝이 약 1이다.
                float2 p = float2(i.uv.x - 0.5, i.uv.y - _CoreY) / (1 - _CoreY);
                // 울퉁불퉁하게 타는 심
                float angle = atan2(p.y, p.x);
                float crust = noise(float2(cos(angle), sin(angle)) * 1.6 + float2(0, -time * 3)) - 0.5;
                float r = length(p) / (0.115 * (1 + 0.35 * crust));
                float core = 1 - smoothstep(0.55, 1.15, r);
                // 위로 끌리는 불꼬리. 멀어질수록 가늘어지고 크게 출렁인다.
                float up = saturate(p.y);
                float wave = (noise(float2(up * 5 - time * 5, time * 0.8)) - 0.5) * 0.34 * up;
                float width = 0.1 * pow(saturate(1 - up / 0.92), 0.85) + 1e-3;
                float tail = (1 - smoothstep(0.1, 1, abs(p.x - wave) / width)) * step(0, p.y) * saturate(1 - up / 0.92);
                tail *= 0.65 + 0.7 * noise(float2(p.x * 14, p.y * 9 - time * 9));
                float pulse = 0.85 + 0.3 * noise(float2(time * 6, 3.7));
                float halo = exp(-length(p * float2(1, 0.82)) * 8.5) * 0.75 * pulse;
                // 그림의 가장자리에서 빛이 잘려 보이지 않게 한다.
                float2 border = min(i.uv, 1 - i.uv);
                halo *= smoothstep(0, 0.16, min(border.x, border.y));

                float heat = saturate(core + tail * 0.85);
                float3 body = lerp(_EdgeColor.rgb, _MiddleColor.rgb, smoothstep(0.1, 0.55, heat));
                body = lerp(body, _CoreColor.rgb, smoothstep(0.55, 1, heat));
                float solid = saturate(max(core, tail));
                // 번지는 빛은 뒤를 덜 가리고 밝기만 더한다.
                float3 glow = lerp(_EdgeColor.rgb, _MiddleColor.rgb, halo) * halo;
                fixed4 result;
                result.rgb = body * solid + glow * (1 - solid);
                result.a = solid + halo * 0.45 * (1 - solid);
                result.rgb *= i.color.rgb;
                return result * i.color.a;
            }
            ENDCG
        }
    }
}
