// 六边形地形着色器（全 3D 半写实彩色插画 · 受光管线）：
// 内置管线 Surface Shader（Standard 光照）——接收真实方向光与实时阴影、支持法线贴图；
// 顶点色提供纯净反照率（绿/蓝/褐分明），细节贴图增强质感，水面波光作自发光，柔和六边形格线。
Shader "FSangou11/HexTerrain"
{
    Properties
    {
        _MainTex ("Detail", 2D) = "white" {}
        _HighlightTex ("Water Highlight", 2D) = "black" {}
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Range(0,3)) = 1.0
        _Tint ("Tint", Color) = (1,1,1,1)
        _InkColor ("Edge Line Color", Color) = (0.20, 0.18, 0.16, 1)
        _InkLine ("Edge Line Strength", Range(0,1)) = 0.22
        _InkWidth ("Edge Line Width", Range(0,0.4)) = 0.08
        _Saturation ("Saturation", Range(0,2)) = 1.15
        _Brightness ("Brightness", Range(0,2)) = 1.06
        _Glossiness ("Land Smoothness", Range(0,1)) = 0.12
        _WaterSmoothness ("Water Smoothness", Range(0,1)) = 0.85
        _Shimmer ("Water Shimmer", Range(0,2)) = 1.0
        _SeasonTint ("Season Tint", Color) = (1,1,1,1)
        _SnowAmount ("Snow Amount", Range(0,1)) = 0
        _WaterTint ("Water Tint", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        LOD 200
        // 地形为连续曲面 + 边界裙边，双面渲染避免低角度看穿。
        Cull Off

        CGPROGRAM
        // 标准受光着色：接收方向光/环境光、投射与接收实时阴影。
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        sampler2D _HighlightTex;
        sampler2D _BumpMap;
        fixed4 _Tint;
        fixed4 _InkColor;
        fixed _InkLine;
        fixed _InkWidth;
        fixed _Saturation;
        fixed _Brightness;
        fixed _Glossiness;
        fixed _WaterSmoothness;
        fixed _Shimmer;
        fixed4 _SeasonTint;
        fixed _SnowAmount;
        fixed4 _WaterTint;
        float _BumpScale;

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_HighlightTex;
            float2 uv_BumpMap;
            float4 color : COLOR;
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
        };

        // 点到所在六边形边的均匀距离：返回 1 表示正好在格边，0 表示在格心。
        float HexEdge(float2 p)
        {
            float fq = 0.57735027 * p.x - 0.33333333 * p.y;
            float fr = 0.66666667 * p.y;
            float fs = -fq - fr;
            float rq = round(fq), rr = round(fr), rs = round(fs);
            float dq = abs(rq - fq), dr = abs(rr - fr), ds = abs(rs - fs);
            if (dq > dr && dq > ds) rq = -rr - rs;
            else if (dr > ds) rr = -rq - rs;
            float2 c = float2(1.7320508 * rq + 0.8660254 * rr, 1.5 * rr);
            float2 v = p - c;
            float2 n0 = float2(1.0, 0.0);
            float2 n1 = float2(0.5, 0.8660254);
            float2 n2 = float2(-0.5, 0.8660254);
            float k = max(max(abs(dot(v, n0)), abs(dot(v, n1))), abs(dot(v, n2)));
            return saturate(k / 0.8660254);
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            // 反照率：顶点色（纯生物群系基色）× 细节贴图，再抬饱和与明度。
            fixed3 detail = tex2D(_MainTex, IN.uv_MainTex).rgb;
            fixed3 c = IN.color.rgb * _Tint.rgb * detail;
            float lum = dot(c, fixed3(0.299, 0.587, 0.114));
            c = lerp(fixed3(lum, lum, lum), c, _Saturation) * _Brightness;

            // 水面波光：IN.color.a 为水面遮罩，两层不同尺度/速度滚动 → 动态粼粼波光。
            float wmask = saturate(IN.color.a);

            // 季节变化：整体色调 → 陆地冬季积雪 / 水面结冰（用 color.a 水面遮罩区分）。
            c *= _SeasonTint.rgb;
            c = lerp(c, c * _WaterTint.rgb, wmask);
            c = lerp(c, fixed3(0.94, 0.96, 0.99), _SnowAmount * (1.0 - wmask));   // 陆地积雪
            c = lerp(c, fixed3(0.82, 0.89, 0.98), _SnowAmount * wmask * 0.60);    // 水面结冰

            float s1 = tex2D(_HighlightTex, IN.uv_HighlightTex * 0.55 + _Time.y * float2(0.020, 0.035)).r;
            float s2 = tex2D(_HighlightTex, IN.uv_HighlightTex * 1.15 - _Time.y * float2(0.030, 0.020)).r;
            float hl = saturate(s1 + s2 * 0.65);
            hl = hl * hl * 1.7;                 // 聚集亮斑：稀疏粼粼波光，而非均匀泛白
            float pulse = 0.5 + 0.5 * sin(_Time.y * 1.3 + (IN.uv_HighlightTex.x + IN.uv_HighlightTex.y) * 18.0);
            hl *= 0.55 + 0.75 * pulse;

            // 波光作为自发光（不受光照影响）→ 背光/阴影处水面仍闪烁；叠加在高光平滑度上更像水面。
            o.Emission = fixed3(0.90, 0.95, 0.98) * saturate(hl * wmask) * 0.42 * _Shimmer;
            // 暗处压一点花青，强化河谷/海洋的深浅层次。
            c -= fixed3(0.05, 0.03, 0.015) * wmask * (1.0 - saturate(hl));

            // 淡墨六边形格线：只在近水平顶面出现，法线掩码避免竖直侧壁被整片刷黑。
            float k = HexEdge(IN.worldPos.xz);
            float hexPx = 1.0 / max(1e-5, fwidth(k));   // 单格在屏幕上的近似像素尺寸
            float ink = smoothstep(1.0 - _InkWidth, 1.0, k) * _InkLine;
            ink *= saturate(abs(IN.worldNormal.y));     // 掩掉竖直侧壁
            ink *= smoothstep(4.0, 10.0, hexPx);        // 远距离淡出，避免格线摩尔纹
            c = lerp(saturate(c), _InkColor.rgb, ink);

            o.Albedo = saturate(c);
            o.Metallic = 0.0;
            // 陆地粗糙、水面光滑：用 color.a 水面遮罩混合，水面在方向光下产生掠射高光。
            o.Smoothness = lerp(_Glossiness, _WaterSmoothness, wmask);
            o.Alpha = 1.0;

            // 法线贴图：切线空间法线（细节微起伏），陆地/岩石立面更立体。
            float3 nrm = UnpackNormal(tex2D(_BumpMap, IN.uv_BumpMap));
            nrm.xy *= _BumpScale;
            o.Normal = normalize(nrm);
        }
        ENDCG
    }

    Fallback "Diffuse"
}
