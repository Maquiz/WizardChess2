Shader "Hidden/Elemental/Bloom"
{
    Properties { _MainTex ("", 2D) = "" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Bloom; float4 _MainTex_TexelSize; float _Threshold, _Strength;
    float3 box(float2 u, float d) { float4 o = _MainTex_TexelSize.xyxy * float4(-d, -d, d, d); return (tex2D(_MainTex, u + o.xy).rgb + tex2D(_MainTex, u + o.zy).rgb + tex2D(_MainTex, u + o.xw).rgb + tex2D(_MainTex, u + o.zw).rgb) * .25; }
    float4 pre(v2f_img i) : SV_Target { float3 c = min(box(i.uv, 1), 12); float b = max(c.r, max(c.g, c.b)); return float4(c * max(b - _Threshold, 0) / max(b, 1e-4), 1); }
    float4 down(v2f_img i) : SV_Target { return float4(box(i.uv, 1), 1); }
    float4 up(v2f_img i) : SV_Target { return float4(box(i.uv, .5), 1); }
    float4 mixb(v2f_img i) : SV_Target
    {
        float2 u = i.uv, v = u;
        #if UNITY_UV_STARTS_AT_TOP
        if (_MainTex_TexelSize.y < 0) v.y = 1 - v.y;
        #endif
        float3 c = tex2D(_MainTex, u).rgb + tex2D(_Bloom, v).rgb * _Strength;
        #ifdef UNITY_COLORSPACE_GAMMA
        c = GammaToLinearSpace(c);
        #endif
        c = saturate(c * (2.51 * c + .03) / (c * (2.43 * c + .59) + .14)); // filmic curve
        #ifdef UNITY_COLORSPACE_GAMMA
        c = LinearToGammaSpace(c);
        #endif
        return float4(c, 1);
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment pre
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment down
            ENDCG }
        Pass { Blend One One
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment up
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment mixb
            ENDCG }
    }
}
