// [추가] 소베크 착시 퍼즐: 캐릭터가 블록 뒤에 가려진 부분만 단색으로 그림 (ZTest Greater)
// SobekIllusionBoard.CreateSilhouette가 Resources.Load로 불러 씀 (Resources 폴더라 빌드에 포함됨)
// URP 2D 렌더러에서도 그려짐 (LightMode 태그 없는 패스 = SRPDefaultUnlit)
Shader "Sobek/Silhouette"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Silhouette Color", Color) = (1, 0.85, 0.4, 0.65)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+50" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Greater
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Color;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed a = tex2D(_MainTex, i.uv).a;
                clip(a - 0.1);
                return _Color;
            }
            ENDCG
        }
    }
}
