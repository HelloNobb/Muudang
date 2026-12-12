// 포켓몬 카드식 홀로그램 UI 셰이더. 그림 위에 무지개 빛 띠와 반짝이를 640×360 기준 픽셀 단위로 얹는다.
// _Tilt(카드 기울기)가 바뀌면 무지개가 옆으로 흐른다. UI/Default처럼 마스크·RectMask2D를 지원한다.
Shader "Jam/HoloFoil"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Strength ("Holo Strength", Range(0, 1)) = 0.45
        _BandWidth ("Rainbow Band Width (px)", Float) = 72
        _Hues ("Hue Steps", Float) = 6
        _Speed ("Drift Speed", Float) = 0.12
        _Tilt ("Tilt", Float) = 0
        _Sparkle ("Sparkle Amount", Range(0, 1)) = 0.04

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
            float _Strength, _BandWidth, _Hues, _Speed, _Tilt, _Sparkle;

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

            // 색상환 값(0~1)을 채도 낮은 파스텔 무지개색으로 바꾼다.
            float3 Rainbow(float hue)
            {
                float3 rgb = saturate(abs(frac(hue + float3(0, 2.0 / 3, 1.0 / 3)) * 6 - 3) - 1);
                return lerp(1, rgb, 0.55);
            }

            // 칸 좌표에서 0~1 의사 난수를 만든다.
            float Hash(float2 cell)
            {
                return frac(sin(dot(cell, float2(12.9898, 78.233))) * 43758.5453);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 color = (tex2D(_MainTex, i.uv) + _TextureSampleAdd) * i.color;

                // 화면 좌표를 640×360 기준 픽셀로 내려 칸마다 같은 색을 쓴다(픽셀아트 유지).
                float pixelScale = max(1, floor(_ScreenParams.y / 360));
                float2 pixel = floor(i.screenPosition.xy / i.screenPosition.w * _ScreenParams.xy / pixelScale);

                float diagonal = (pixel.x + pixel.y * 0.6) / _BandWidth + _Tilt + _Time.y * _Speed;
                float hue = floor(frac(diagonal) * _Hues) / _Hues;
                float band = step(abs(frac(diagonal * 0.5) - 0.5), 0.17);   // 굵은 빛 띠 하나가 지나간다
                float amount = _Strength * (0.3 + 0.7 * band);

                float2 sparkleCell = floor(pixel / 3);
                float twinkle = step(1 - _Sparkle, Hash(sparkleCell)) * step(0.5, frac(_Time.y * 1.7 + Hash(sparkleCell + 7)));

                float3 holo = Rainbow(hue) * amount + twinkle * 0.6;
                color.rgb = 1 - (1 - color.rgb) * (1 - saturate(holo));   // 스크린 블렌드: 밝은 쪽으로만 섞는다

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
