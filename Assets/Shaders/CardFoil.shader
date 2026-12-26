// 카드의 금박에만 빛줄기가 스쳐 지나간다. _Sweep이 0에서 1로 가는 동안 왼쪽 위에서 오른쪽 아래로 훑는다.
Shader "UI/CardFoil"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Sweep ("Sweep", Range(0, 1)) = 0
        _Shine ("Shine", Range(0, 3)) = 1.4
        _Width ("Width", Range(0.01, 0.5)) = 0.16

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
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

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float _Sweep;
            float _Shine;
            float _Width;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 color = tex2D(_MainTex, i.uv) * i.color;
                // 파란 밤하늘은 두고, 노란 금박에만 빛이 닿는다.
                float foil = saturate((color.r - color.b) * 3.0);
                float place = i.uv.x * 0.45 + (1.0 - i.uv.y) * 0.55;
                float center = lerp(-_Width, 1.0 + _Width, _Sweep);
                float band = saturate(1.0 - abs(place - center) / _Width);
                color.rgb += fixed3(1.0, 0.93, 0.74) * (band * band * foil * _Shine);
                return color;
            }
            ENDCG
        }
    }
}
