Shader "Or Frenkel/Checker Floor Built-in"
{
    Properties
    {
        _Color1 ("Color 1", Color) = (0.283, 0.282, 0.282, 1)
        _Color2 ("Color 2", Color) = (0.528, 0.528, 0.528, 1)
        _Tiles ("Tiles", Range(0, 1)) = 0.2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        LOD 100
        Cull Back
        ZWrite On
        ZTest LEqual

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float3 worldPosition : TEXCOORD0;
            };

            fixed4 _Color1;
            fixed4 _Color2;
            float _Tiles;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.worldPosition = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 grid = floor(i.worldPosition.xz * max(_Tiles, 0.0001));
                float checker = fmod(abs(grid.x + grid.y), 2.0);
                return lerp(_Color1, _Color2, checker);
            }
            ENDCG
        }
    }
}
