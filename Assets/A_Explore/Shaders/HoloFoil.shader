// 포켓몬 카드식 홀로그램 UI 셰이더. 그림 위에 흰 빛 띠를 640×360 기준 픽셀 단위로, 밝기를 몇 단계로 끊어 얹는다.
// _Tilt(카드 기울기)가 바뀌면 빛 띠가 대각선으로 흐른다. UI/Default처럼 마스크·RectMask2D를 지원한다.
Shader "Jam/HoloFoil"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Shine ("Band Brightness", Range(0, 1)) = 0.28
        _Gloss ("Base Gloss", Range(0, 1)) = 0.04
        _Period ("Band Period (px)", Float) = 220
        _Width ("Band Width (0~1 of period)", Range(0.02, 0.5)) = 0.16
        _Steps ("Brightness Steps", Float) = 3
        _Flow ("Tilt To Band Shift", Float) = 2.5
        _Drift ("Drift Speed", Float) = 0.05
        _Tilt ("Tilt", Float) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }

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
            #pragma target 2.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                float4 screenPosition : TEXCOORD2;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float _Shine, _Gloss, _Period, _Width, _Steps, _Flow, _Drift, _Tilt;

            v2f vert(appdata v)
            {
                v2f o;
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.screenPosition = ComputeScreenPos(o.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 color = (tex2D(_MainTex, i.uv) + _TextureSampleAdd) * i.color;

                // 화면 좌표를 640×360 기준 픽셀로 내려 칸마다 같은 색을 쓴다(픽셀아트 유지).
                float pixelScale = max(1, floor(_ScreenParams.y / 360));
                float2 pixel = floor(i.screenPosition.xy / i.screenPosition.w * _ScreenParams.xy / pixelScale);

                // 대각선 좌표에서 빛 띠 가운데까지의 거리로 밝기를 정하고, 몇 단계로 끊어 픽셀아트처럼 보이게 한다.
                float diagonal = (pixel.x + pixel.y * 0.6) / _Period + _Tilt * _Flow + _Time.y * _Drift;
                float fromCenter = abs(frac(diagonal) - 0.5) * 2;
                float band = saturate(1 - fromCenter / _Width);
                band = ceil(band * _Steps) / _Steps;
                float shine = _Gloss + _Shine * band;
                color.rgb = 1 - (1 - color.rgb) * (1 - shine);   // 스크린 블렌드: 흰빛 쪽으로만 밝힌다

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
