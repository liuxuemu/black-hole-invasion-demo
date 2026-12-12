Shader "BlackHole/GroundCutout"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Albedo", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Lambert fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        float4 _BlackHoleZones[3];
        int _BlackHoleCount;

        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
        };

        void surf(Input input, inout SurfaceOutput output)
        {
            for (int i = 0; i < 3; i++)
            {
                if (i >= _BlackHoleCount)
                {
                    break;
                }

                float2 offset = input.worldPos.xz - _BlackHoleZones[i].xz;
                float radius = _BlackHoleZones[i].w;
                if (dot(offset, offset) < radius * radius)
                {
                    clip(-1);
                }
            }

            fixed4 albedo = tex2D(_MainTex, input.uv_MainTex) * _Color;
            output.Albedo = albedo.rgb;
            output.Alpha = albedo.a;
        }
        ENDCG
    }

    Fallback "Diffuse"
}
