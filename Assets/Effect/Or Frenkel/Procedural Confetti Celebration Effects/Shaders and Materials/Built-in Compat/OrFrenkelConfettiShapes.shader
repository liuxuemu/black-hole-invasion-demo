Shader "Or Frenkel/Confetti Shapes Built-in"
{
    Properties
    {
        [HDR] _Color ("Tint", Color) = (1, 1, 1, 1)
        _Texture2D ("Texture", 2D) = "white" {}
        _UseTexture ("Use Texture", Range(0, 1)) = 0
        _UseRectangle ("Rectangle", Range(0, 1)) = 0
        _UseStar ("Star", Range(0, 1)) = 0
        _UseHollowStar ("Hollow Star", Range(0, 1)) = 0
        _UseBlob ("Blob", Range(0, 1)) = 0
        _UseHeart ("Heart", Range(0, 1)) = 0
        _UseHollowHeart ("Hollow Heart", Range(0, 1)) = 0
        _UseSpiral ("Spiral", Range(0, 1)) = 0
        _Tickness ("Thickness", Float) = 1.2
        _DistortAmount ("Distortion", Range(0, 20)) = 6
        _Speed ("Speed", Float) = 1
        _Spirals ("Spirals", Float) = 15
        _UV_Distortion ("UV Distortion", Range(0, 1)) = 1
        _SoftParticlesAmount ("Soft Particles", Range(0, 1)) = 0
        _QueueOffset ("Queue Offset", Float) = 0
        _QueueControl ("Queue Control", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "TransparentCutout"
            "PreviewType" = "Plane"
        }

        Cull Off
        ZWrite On
        ZTest LEqual

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Blend SrcAlpha OneMinusSrcAlpha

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

            sampler2D _Texture2D;
            float4 _Texture2D_ST;
            fixed4 _Color;
            float _UseTexture;
            float _UseRectangle;
            float _UseStar;
            float _UseHollowStar;
            float _UseBlob;
            float _UseHeart;
            float _UseHollowHeart;
            float _UseSpiral;
            float _Tickness;
            float _DistortAmount;
            float _Speed;
            float _Spirals;
            float _UV_Distortion;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _Texture2D);
                o.color = v.color;
                return o;
            }

            float StarMask(float2 p, float innerScale)
            {
                float2 k1 = float2(0.8090169944, -0.5877852523);
                float2 k2 = float2(-k1.x, k1.y);
                float2 q = p;
                q.x = abs(q.x);
                q -= 2.0 * max(dot(k1, q), 0.0) * k1;
                q -= 2.0 * max(dot(k2, q), 0.0) * k2;
                q.x = abs(q.x);
                q.y -= 0.72;
                float2 ba = 0.45 * float2(-k1.y, k1.x) - float2(0.0, 1.0);
                float h = clamp(dot(q, ba) / dot(ba, ba), 0.0, 0.72);
                float distanceToStar = length(q - ba * h) * sign(q.y * ba.x - q.x * ba.y);

                float outerMask = 1.0 - smoothstep(-0.015, 0.015, distanceToStar);
                if (innerScale < 0.001)
                    return outerMask;

                float2 qi = p / max(innerScale, 0.001);
                qi.x = abs(qi.x);
                qi -= 2.0 * max(dot(k1, qi), 0.0) * k1;
                qi -= 2.0 * max(dot(k2, qi), 0.0) * k2;
                qi.x = abs(qi.x);
                qi.y -= 0.72;
                float hi = clamp(dot(qi, ba) / dot(ba, ba), 0.0, 0.72);
                float innerDistance = length(qi - ba * hi) * sign(qi.y * ba.x - qi.x * ba.y);
                float innerMask = 1.0 - smoothstep(-0.015, 0.015, innerDistance);
                return outerMask - innerMask;
            }

            float HeartMask(float2 p)
            {
                float2 q = p;
                q.y += 0.08;
                q *= 1.25;
                float field = pow(dot(q, q) - 1.0, 3.0) - q.x * q.x * q.y * q.y * q.y;
                return 1.0 - smoothstep(-0.055, 0.055, field);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;
                float2 warped = p;

                if (_UV_Distortion > 0.5)
                {
                    float wave = sin((p.y + _Time.y * _Speed) * max(_DistortAmount, 0.01) * 0.32);
                    warped.x += wave * 0.075;
                    warped.y += sin((p.x - _Time.y * _Speed) * max(_DistortAmount, 0.01) * 0.21) * 0.025;
                }

                float rectangle = 1.0 - smoothstep(0.68, 0.72, max(abs(p.x), abs(p.y)));
                float star = StarMask(warped, 0.0);
                float hollowStar = saturate(StarMask(warped, lerp(0.38, 0.68, saturate((_Tickness - 0.5) / 1.2))));
                float angle = atan2(warped.y, warped.x);
                float radius = length(warped);
                float blobRadius = 0.68 + sin(angle * 3.0 + _Time.y * _Speed) * 0.045;
                float blob = 1.0 - smoothstep(blobRadius - 0.02, blobRadius + 0.02, radius);
                float heart = HeartMask(warped);
                float hollowHeart = heart * (1.0 - HeartMask(warped * 0.58));
                float spiralPhase = frac(atan2(warped.y, warped.x) / (UNITY_PI * 2.0) + radius * _Spirals * 0.035 + _Time.y * _Speed * 0.08);
                float spiral = (1.0 - smoothstep(0.035, 0.11, abs(spiralPhase - 0.5))) * (1.0 - smoothstep(0.72, 0.86, radius));

                float mask = 0;
                mask = max(mask, saturate(_UseRectangle) * rectangle);
                mask = max(mask, saturate(_UseStar) * star);
                mask = max(mask, saturate(_UseHollowStar) * hollowStar);
                mask = max(mask, saturate(_UseBlob) * blob);
                mask = max(mask, saturate(_UseHeart) * heart);
                mask = max(mask, saturate(_UseHollowHeart) * hollowHeart);
                mask = max(mask, saturate(_UseSpiral) * spiral);

                float noneSelected = 1.0 - saturate(_UseRectangle + _UseStar + _UseHollowStar + _UseBlob + _UseHeart + _UseHollowHeart + _UseSpiral + _UseTexture);
                mask = max(mask, noneSelected * heart);

                fixed4 textureColor = tex2D(_Texture2D, i.uv);
                float textureMask = lerp(1.0, textureColor.a, saturate(_UseTexture));
                fixed4 color = i.color * _Color * lerp(fixed4(1, 1, 1, 1), textureColor, saturate(_UseTexture));
                color.a *= saturate(mask * textureMask);
                clip(color.a - 0.002);
                return color;
            }
            ENDCG
        }
    }
}
