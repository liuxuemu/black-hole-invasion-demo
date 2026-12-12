Shader "Or Frenkel/Trail Built-in"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 1, 1, 1)
        _Emission ("Emission", Float) = 1
        _QueueOffset ("Queue Offset", Float) = 0
        _QueueControl ("Queue Control", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
        }

        Cull Off
        ZWrite Off
        ZTest LEqual

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Blend SrcAlpha One

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            fixed4 _Color;
            float _Emission;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 color = i.color * _Color;
                float widthFade = smoothstep(0.0, 0.18, i.uv.x) * smoothstep(1.0, 0.82, i.uv.x);
                color.rgb *= max(_Emission, 0.0) * lerp(1.0, widthFade, 0.35);
                return color;
            }
            ENDCG
        }
    }
}
