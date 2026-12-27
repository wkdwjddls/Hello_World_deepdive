// 가로로 긴 지도 그림을 둥근 지구본처럼 보여주는 UI 셰이더. _Rotation이 1 늘어나면 한 바퀴 돈다.
Shader "UI/Globe"
{
    Properties
    {
        [PerRendererData] _MainTex ("Map", 2D) = "white" {}
        _Rotation ("Rotation", Float) = 0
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
            float _Rotation;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = i.uv * 2 - 1;
                float r = length(p);
                float3 n = float3(p, sqrt(saturate(1 - r * r)));
                float2 map = float2(frac(atan2(n.x, n.z) / UNITY_TWO_PI + _Rotation), asin(clamp(n.y, -1, 1)) / UNITY_PI + 0.5);
                // 좌우 이음매에서 밉맵이 튀지 않도록 원본 해상도로 읽는다.
                fixed4 color = tex2Dlod(_MainTex, float4(map, 0, 0)) * i.color;
                // 납작한 그림체에 맞춰 왼쪽 아래만 살짝 어둡게 하고, 테두리에 먹선을 두른다.
                float light = smoothstep(-0.25, 0.35, dot(n, normalize(float3(0.6, 0.6, 0.35))));
                color.rgb *= lerp(0.8, 1, light) * lerp(1, 0.06, smoothstep(0.982, 0.99, r));
                color.a *= 1 - smoothstep(1 - 2 * fwidth(r), 1, r);
                return color;
            }
            ENDCG
        }
    }
}
