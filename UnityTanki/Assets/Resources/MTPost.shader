Shader "Hidden/MTPost"
{
    Properties { _MainTex ("Base", 2D) = "white" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Bloom, _Bloom2;
    float4 _MainTex_TexelSize;
    float _Thresh, _BloomI, _Exposure, _Tone, _Sat, _Contrast, _Vig, _Spread;
    float4 _Tint, _Shadows;

    half3 ACES(half3 x)
    {
        return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14));
    }

    // 0: выделение ярких пикселей + уменьшение
    half4 fragPre(v2f_img i) : SV_Target
    {
        float2 t = _MainTex_TexelSize.xy;
        half3 c = tex2D(_MainTex, i.uv + t * float2(-1, -1)).rgb + tex2D(_MainTex, i.uv + t * float2(1, -1)).rgb
                + tex2D(_MainTex, i.uv + t * float2(-1, 1)).rgb + tex2D(_MainTex, i.uv + t * float2(1, 1)).rgb;
        c *= .25;
        half l = max(c.r, max(c.g, c.b));
        half k = saturate((l - _Thresh) / .45);
        return half4(c * k * k, 1);
    }

    // 1/2: гауссово размытие (по X / по Y)
    half4 blur(float2 uv, float2 dir)
    {
        float2 o = dir * _MainTex_TexelSize.xy * _Spread;
        half3 c = tex2D(_MainTex, uv).rgb * .2270270;
        c += (tex2D(_MainTex, uv + o * 1.3846153).rgb + tex2D(_MainTex, uv - o * 1.3846153).rgb) * .3162162;
        c += (tex2D(_MainTex, uv + o * 3.2307692).rgb + tex2D(_MainTex, uv - o * 3.2307692).rgb) * .0702702;
        return half4(c, 1);
    }
    half4 fragBlurH(v2f_img i) : SV_Target { return blur(i.uv, float2(1, 0)); }
    half4 fragBlurV(v2f_img i) : SV_Target { return blur(i.uv, float2(0, 1)); }

    // 3: простое копирование (для уменьшения)
    half4 fragCopy(v2f_img i) : SV_Target { return tex2D(_MainTex, i.uv); }

    // 4: свечение + тонмаппинг + цветокор + виньетка
    half4 fragComp(v2f_img i) : SV_Target
    {
        half3 c = tex2D(_MainTex, i.uv).rgb;
        half3 b = tex2D(_Bloom, i.uv).rgb + tex2D(_Bloom2, i.uv).rgb * 1.2;
        c += b * _BloomI;
        c *= _Exposure;
        half3 a = ACES(c);
        c = lerp(saturate(c), a, _Tone);
        half l = dot(c, half3(.2126, .7152, .0722));
        c = lerp(half3(l, l, l), c, _Sat);
        c = saturate((c - .5) * _Contrast + .5);
        // мягкий сплит-тонинг: тени холоднее, света теплее
        half sh = 1 - saturate(l * 2.2);
        c += _Shadows.rgb * sh * _Shadows.a;
        c *= lerp(half3(1, 1, 1), _Tint.rgb, _Tint.a);
        float2 d = i.uv - .5;
        float v = saturate(1 - dot(d, d) * _Vig);
        c *= lerp(.55, 1, v * v);
        return half4(c, 1);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragPre
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragBlurH
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragBlurV
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragCopy
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragComp
            ENDCG }
    }
    Fallback Off
}
