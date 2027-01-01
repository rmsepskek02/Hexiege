Shader "UI/Custom/RotatingBorder"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        
        _Speed ("Rotation Speed", Float) = 2.0
        // 아래 세 값은 비율이 아니라 캔버스 단위(기준 해상도 너비 1080 의 1칸)다.
        // 칸 그림의 테두리가 아홉 조각으로 그려져 칸 크기와 상관없이 두께가 같으므로, 빛도 같은 단위로 맞춘다.
        _Thickness ("Border Half Thickness (canvas units)", Range(0, 40)) = 5.5
        _Radius ("Corner Radius (canvas units)", Range(0, 80)) = 14
        _Inset ("Border Inset (canvas units)", Range(0, 80)) = 11
        
        _HighlightColor ("Highlight Color", Color) = (1,1,1,1)
        _HighlightLength ("Highlight Length", Range(0, 1)) = 0.2
        _HighlightSoftness ("Highlight Softness", Range(0, 1)) = 0.1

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
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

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
            Name "Default"
        HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                half4 color    : COLOR;
                float2 texcoord  : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            half4 _Color;
            half4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;

            float _Speed;
            float _Thickness;
            float _Radius;
            float _Inset;
            half4 _HighlightColor;
            float _HighlightLength;
            float _HighlightSoftness;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = TransformObjectToHClip(OUT.worldPosition.xyz);
                OUT.texcoord = v.texcoord;
                OUT.color = v.color * _Color;
                return OUT;
            }

            // Signed Distance Field for a Rounded Box
            float sdRoundedBox(float2 p, float2 b, float4 r)
            {
                r.xy = (p.x > 0.0) ? r.xy : r.zw;
                r.x  = (p.y > 0.0) ? r.x  : r.y;
                float2 q = abs(p) - b + r.x;
                return min(max(q.x, q.y), 0.0) + length(max(q, 0.0)) - r.x;
            }

            half4 frag(v2f IN) : SV_Target
            {
                float2 uv = IN.texcoord;
                
                // We ignore the input texture color (which might be the white 'None' sprite)
                // and start with a transparent base.
                half4 color = IN.color;
                color.a = 0;

                // 칸의 크기(캔버스 단위)를 구한다.
                //   UI 정점은 캔버스 좌표로 들어오므로, 화면에서 한 픽셀 옆으로 갈 때
                //   「좌표가 변한 양 / uv 가 변한 양」이 곧 칸의 가로, 세로 길이다.
                //   덕분에 크기가 다른 칸들이 머티리얼 하나를 같이 써도 빛의 두께와 모서리가 모두 같다.
                float2 duv = max(float2(fwidth(uv.x), fwidth(uv.y)), 1e-6);
                float2 size = float2(fwidth(IN.worldPosition.x), fwidth(IN.worldPosition.y)) / duv;

                // 칸 한가운데가 (0,0) 인 좌표(캔버스 단위)
                float2 p = (uv - 0.5) * size;

                // 1. 둥근 네모까지의 거리. 네모는 칸 가장자리에서 _Inset 만큼 안쪽이다.
                float2 b = max(size * 0.5 - _Inset, 1.0);
                float dist = sdRoundedBox(p, b, (float4)min(_Radius, min(b.x, b.y)));

                // 2. 테두리 마스크: 거리가 0 인 선을 가운데로 두고 양쪽으로 _Thickness 만큼.
                float borderMask = smoothstep(_Thickness, _Thickness - 1.0, abs(dist));

                // 3. 둘레를 따라 잰 위치(0~1, 반시계 방향). 각도 대신 길이로 재어 긴 변과 짧은 변의 빠르기가 같다.
                float2 n = p / b;
                float along;
                if (abs(n.x) > abs(n.y))
                    along = n.x > 0.0 ? (n.y + 1.0) * b.y : 2.0 * b.y + 2.0 * b.x + (1.0 - n.y) * b.y;
                else
                    along = n.y > 0.0 ? 2.0 * b.y + (1.0 - n.x) * b.x : 4.0 * b.y + 2.0 * b.x + (n.x + 1.0) * b.x;
                float angle = along / (4.0 * (b.x + b.y));
                float time = _Time.y * _Speed * 0.1;

                // Two symmetric highlights
                float h1 = frac(angle + time);
                float h2 = frac(angle + time + 0.5);
                
                float highlight = max(
                    smoothstep(1.0 - _HighlightLength - _HighlightSoftness, 1.0 - _HighlightLength, h1) * (1.0 - smoothstep(1.0 - _HighlightSoftness, 1.0, h1)),
                    smoothstep(1.0 - _HighlightLength - _HighlightSoftness, 1.0 - _HighlightLength, h2) * (1.0 - smoothstep(1.0 - _HighlightSoftness, 1.0, h2))
                );

                // 4. Combine
                // Only draw the highlight color where the border mask is active
                float finalAlpha = borderMask * highlight * _HighlightColor.a;
                color.rgb = _HighlightColor.rgb;
                color.a = finalAlpha;

                #ifdef UNITY_UI_ALPHACLIP
                clip (color.a - 0.001);
                #endif

                return color;
            }
        ENDHLSL
        }
    }
}
