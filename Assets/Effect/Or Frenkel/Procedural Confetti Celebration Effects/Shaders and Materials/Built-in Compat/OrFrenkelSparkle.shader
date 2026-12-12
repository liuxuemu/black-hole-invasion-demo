Shader "Or Frenkel/Sparkle Built-in"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 1, 1, 1)
        _GlowTex ("Glow", Range(0, 1)) = 1
        _Star ("Star", Range(0, 1)) = 0
        _Spark ("Spark", Range(0, 1)) = 0
        _Amount ("Amount", Float) = 50
        _Float ("Animation", Float) = 200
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
            Blend One One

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
            float _GlowTex;
            float _Star;
            float _Spark;
            float _Amount;
            float _Float;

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
                float2 p = i.uv * 2.0 - 1.0;
                float radius = length(p);
                float angle = atan2(p.y, p.x);

                float glow = pow(saturate(1.0 - radius), 2.4);
                float starRays = pow(abs(cos(angle * 4.0)), 18.0) * pow(saturate(1.0 - radius), 1.4);
                starRays += pow(abs(cos(angle * 8.0 + UNITY_PI * 0.25)), 28.0) * pow(saturate(1.0 - radius), 2.8) * 0.55;
                float spark = exp(-radius * radius * 24.0) + starRays * 0.35;
                float mask = saturate(_GlowTex) * glow + saturate(_Star) * starRays + saturate(_Spark) * spark;

                fixed4 color = i.color * _Color;
                color.rgb *= mask;
                color.a = saturate(mask);
                return color;
            }
            ENDCG
        }
    }
}
