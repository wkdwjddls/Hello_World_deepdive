// 지구본을 두른 고리. 그림에 그려진 붉은 칸을 지우고, 스킬 체크가 정한 자리와 크기에 같은 모양의 칸을 칠한다. (SkillCheck)
Shader "UI/GlobeRing"
{
    Properties
    {
        [PerRendererData] _MainTex ("Ring", 2D) = "white" {}
        _Area ("고리의 가운데(xy)와 반지름(zw), UV", Vector) = (0.5, 0.5, 0.5, 0.5)
        _Aspect ("고리의 가로 / 세로", Float) = 1
        _Painted ("그림에 칠해진 칸의 각도 (시작, 끝)", Vector) = (231, 269, 0, 0)
        _PaintedScale ("반대쪽 고리와의 반지름 차이", Float) = 1.007
        _Zone ("칸의 가운데와 절반 크기 (위에서 시계 방향 각도)", Vector) = (0, 0, 0, 0)
        _ZoneColor ("칸의 색", Color) = (0.63, 0.31, 0.41, 1)
        _Decoy ("틀린 칸의 가운데와 절반 크기", Vector) = (0, 0, 0, 0)
        _DecoyColor ("틀린 칸의 색", Color) = (0.36, 0.46, 0.68, 1)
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
            float4 _Area, _Painted, _Zone, _Decoy;
            float _Aspect, _PaintedScale;
            fixed4 _ZoneColor, _DecoyColor;

            // 칸 하나를 칠하고 양 끝에 먹선을 긋는다.
            fixed3 paint (fixed3 rgb, float angle, float4 zone, fixed4 tint)
            {
                float inside = zone.y - abs(frac((angle - zone.x) / 360 + 0.5) * 360 - 180);
                float visible = zone.y > 0 ? tint.a : 0;
                rgb *= lerp(1, tint.rgb, visible * smoothstep(-0.2, 0.2, inside));
                return rgb * (1 - 0.95 * visible * (1 - smoothstep(0.35, 0.75, abs(inside))));
            }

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
                float2 p = (i.uv - _Area.xy) / _Area.zw;
                float angle = degrees(atan2(p.x * _Aspect, p.y));
                angle = angle < 0 ? angle + 360 : angle;

                // 칠해진 칸 자리에는 고리의 반대쪽을 가져온다.
                bool isPainted = angle > _Painted.x && angle < _Painted.y;
                float2 uv = isPainted ? _Area.xy - p * _PaintedScale * _Area.zw : i.uv;
                fixed4 color = tex2Dlod(_MainTex, float4(uv, 0, 0)) * i.color;

                color.rgb = paint(color.rgb, angle, _Zone, _ZoneColor);
                color.rgb = paint(color.rgb, angle, _Decoy, _DecoyColor);
                return color;
            }
            ENDCG
        }
    }
}
