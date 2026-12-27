// 수정구 안에서 소용돌이치는 안개. _MainTex의 빨강 값이 안개의 양(1이면 가득, 0이면 다 걷힘)이다.
Shader "UI/CrystalFog"
{
    Properties
    {
        [PerRendererData] _MainTex ("Fog Amount", 2D) = "white" {}
        _DeepColor ("Deep Color", Color) = (0.36, 0.13, 0.30, 1)
        _MistColor ("Mist Color", Color) = (0.98, 0.80, 0.94, 1)
        _Swirl ("Swirl Speed", Float) = 0.12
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

            sampler2D _MainTex;
            fixed4 _DeepColor;
            fixed4 _MistColor;
            float _Swirl;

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

            float fbm (float2 p)
            {
                float sum = 0;
                float size = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    sum += noise(p) * size;
                    p = p * 2.03 + 17.3;
                    size *= 0.5;
                }
                return sum / 0.9375;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = i.uv * 2 - 1;
                float r = length(p);
                float z = sqrt(saturate(1 - r * r));

                // 둥근 유리를 통해 보는 것처럼 가장자리로 갈수록 무늬를 눌러 준다.
                float2 q = p / (0.55 + z) * 1.7;
                float t = _Time.y * _Swirl;
                float s = sin(t), c = cos(t);
                q = float2(q.x * c - q.y * s, q.x * s + q.y * c);
                float2 warp = float2(fbm(q + t * 1.7), fbm(q + 5.2 - t * 1.3));
                float mist = smoothstep(0.2, 0.85, fbm(q + warp * 1.9 + t));

                // 잔잔한 실뭉치가 천천히 떠다니며 짙기를 조금씩 바꾼다.
                float wisp = fbm(q * 2.4 - warp * 0.8 - t * 1.6);

                // 걷히는 경계가 안개 무늬를 따라 찢어지게 한다. 경계는 부드럽게 번져야 자연스럽다.
                float amount = tex2D(_MainTex, i.uv).r * i.color.a;
                float fog = smoothstep(0.0, 0.95, amount + (mist - 0.5) * 1.8 * amount * (1 - amount));
                fog *= 0.8 + 0.4 * wisp;
                fog = saturate(fog) * 0.94;

                float3 color = lerp(_DeepColor.rgb, _MistColor.rgb, mist) * (0.5 + 0.62 * z);
                color = lerp(color, _MistColor.rgb * 1.2, saturate(wisp - 0.5) * 0.6);

                // 유리의 테두리 빛과 반사광
                float rim = pow(r, 7) * 0.18;
                float shine = exp(-dot((p - float2(-0.42, 0.5)) * float2(4.5, 6.5), (p - float2(-0.42, 0.5)) * float2(4.5, 6.5))) * 0.75;
                float light = saturate(rim + shine);
                float alpha = 1 - (1 - fog) * (1 - light);
                color = lerp(color, float3(1.0, 0.9, 0.96), light / max(alpha, 0.001) * saturate(1 - fog * 0.35));

                // 가장자리는 구슬 몸체 색으로 서서히 녹아들게 한다 (둘레에서 떠 보이지 않도록).
                float edge = smoothstep(0.78, 1.0, r);
                color *= lerp(1.0, 0.72, edge);
                alpha *= 1 - edge;
                return fixed4(color, alpha);
            }
            ENDCG
        }
    }
}
