Shader "BlackHole/HoleWell"
{
    Properties
    {
        _TopColor ("Top Color", Color) = (0.015, 0.12, 0.28, 1)
        _BottomColor ("Bottom Color", Color) = (0.001, 0.003, 0.01, 1)
        _RimColor ("Rim Color", Color) = (0.12, 0.72, 1.0, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Geometry"
            "RenderType" = "Opaque"
            "IgnoreProjector" = "True"
        }

        Cull Off
        ZWrite On
        ZTest LEqual

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _TopColor;
            fixed4 _BottomColor;
            fixed4 _RimColor;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata input)
            {
                v2f output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                return output;
            }

            fixed4 frag(v2f input) : SV_Target
            {
                float depth = saturate(input.uv.y);
                float angle = input.uv.x * 6.2831853;
                float3 color = lerp(_TopColor.rgb, _BottomColor.rgb, pow(depth, 0.72));

                float streaks =
                    sin(angle * 18.0 + depth * 13.0 - _Time.y * 1.6) *
                    sin(angle * 7.0 - depth * 21.0 + _Time.y * 1.1);
                color += _RimColor.rgb * max(0.0, streaks) * (1.0 - depth) * 0.035;

                float topGlow = (1.0 - smoothstep(0.0, 0.22, depth)) * 0.14;
                color += _RimColor.rgb * topGlow;
                return fixed4(color, 1.0);
            }
            ENDCG
        }
    }

    Fallback Off
}
