// 地形立绘（山体/树丛等）着色器 · 受光管线：alpha 裁剪 + 写深度，接收方向光与阴影。
// 立绘为始终朝向相机的薄片，法线用「世界向上」偏置，避免侧向时背光面全黑；
// 含 ShadowCaster Pass，使立绘向地形投射阴影，融入真实光照。
Shader "FSangou11/TerrainSprite"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite", 2D) = "white" {}
        [MainColor] _Color ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.5
        _DecayColor ("Decay Color", Color) = (0.95, 0.74, 0.30, 1)
        _DecayAmount ("Decay Amount", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Cull Off
        ZWrite On

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _Cutoff;
            fixed4 _DecayColor;
            fixed _DecayAmount;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
                float3 worldNormal : TEXCOORD1;
                SHADOW_COORDS(2)
                UNITY_FOG_COORDS(3)
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color * _Color;
                // 薄片立绘：法线以世界向上为主、原法线为辅 → 光照柔和、侧向也不全黑。
                float3 n = UnityObjectToWorldNormal(v.normal);
                o.worldNormal = normalize(n * 0.35 + float3(0.0, 1.0, 0.0) * 0.65);
                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                clip(c.a - _Cutoff);

                // 秋季枯黄：按亮度向金色重映射（绿 → 金黄），保留立绘内部明暗塑形。
                float dl = dot(c.rgb, fixed3(0.299, 0.587, 0.114));
                fixed3 decay = _DecayColor.rgb * (0.45 + 0.90 * dl);
                c.rgb = lerp(c.rgb, decay, _DecayAmount);

                float3 n = normalize(i.worldNormal);
                fixed ndl = saturate(dot(n, normalize(_WorldSpaceLightPos0.xyz)));
                fixed atten = SHADOW_ATTENUATION(i);
                fixed3 amb = UNITY_LIGHTMODEL_AMBIENT.rgb;
                fixed3 lit = c.rgb * (amb + _LightColor0.rgb * ndl * atten);

                fixed4 outc = fixed4(lit, 1.0);
                UNITY_APPLY_FOG(i.fogCoord, outc);
                return outc;
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _Cutoff;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                V2F_SHADOW_CASTER;
                float2 uv : TEXCOORD1;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                clip(c.a * _Color.a - _Cutoff);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }

    Fallback "Transparent/Cutout/Diffuse"
}
