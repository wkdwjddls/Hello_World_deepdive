// 화면을 어둡게 덮되, 모서리가 둥근 자리 하나만 밝게 남긴다.
Shader "UI/Spotlight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Size ("Rect Size", Vector) = (1920, 1080, 0, 0)
        _Center ("Center", Vector) = (0, 0, 0, 0)
        _Half ("Half Size", Vector) = (100, 100, 0, 0)
        _Corner ("Corner Radius", Float) = 100
        _Angle ("Angle (radians)", Float) = 0
        _Softness ("Softness", Float) = 26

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
            float4 _Size;
            float4 _Center;
            float4 _Half;
            float _Corner;
            float _Angle;
            float _Softness;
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
                float2 p = (i.uv - 0.5) * _Size.xy - _Center.xy;
                float s, c;
                sincos(_Angle, s, c);
                p = float2(c * p.x + s * p.y, c * p.y - s * p.x);
                float corner = min(_Corner, min(_Half.x, _Half.y));
                float2 q = abs(p) - _Half.xy + corner;
                float distance = length(max(q, 0)) + min(max(q.x, q.y), 0) - corner;
                fixed4 color = i.color;
                color.a *= smoothstep(0, _Softness, distance);
                return color;
            }
            ENDCG
        }
    }
}
