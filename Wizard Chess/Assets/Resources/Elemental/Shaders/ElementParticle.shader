// One pooled mesh of billboards. uv = corner, uv2 = (type, random). Types: 0 smoke, 1 flame, 2 leaf, 3 mote, 4 shard.
Shader "Elemental/Particle"
{
    SubShader
    {
        Tags { "Queue"="Transparent+50" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
        #pragma multi_compile _ ELEMENTAL_LITE
            #include "UnityCG.cginc"
            #include "ElementalNoise.cginc"
            struct A { float4 v : POSITION; float4 c : COLOR; float4 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float4 c : COLOR; float4 uv : TEXCOORD0; };
            V vert(A a) { V o; o.p = UnityObjectToClipPos(a.v); o.c = a.c; o.c.rgb = GammaToLinearSpace(a.c.rgb); 
                #ifdef UNITY_COLORSPACE_GAMMA
                o.c.rgb = a.c.rgb;
                #endif
                o.uv = a.uv; return o; }
            float4 frag(V i) : SV_Target
            {
                float2 q = i.uv.xy; float r = length(q), a = 0, add = 0, s, z; float3 c = i.c.rgb; float t = i.uv.z, rn = i.uv.w;
                if (t < .5) { a = smoothstep(1, .1, r + (eFbm(float3(q * 1.6, rn)) - .5) * 1.1) * .8; }
                else if (t < 1.5)
                {
                    float2 k = float2(q.x * (1.25 + q.y * .55), q.y); float n = eFbm(float3(k * 1.7, rn) - float3(0, rn * .6, 0));
                    float f = smoothstep(.95, .15, length(k * float2(1.2, .8)) + (n - .5) * .8);
                    c = lerp(c, float3(1, .72, .22) * 1.5, f * f * .8); a = f; add = .85;
                }
                else if (t < 2.5)
                {
                    sincos(rn, s, z); q = mul(float2x2(z, -s, s, z), q); q.x /= max(.22, abs(cos(rn * 1.7)));
                    float w = .42 * (1 - q.y * q.y); a = smoothstep(.06, 0, abs(q.x) - w) * step(abs(q.y), 1);
                    c *= .75 + .5 * step(0, q.x) - .35 * smoothstep(.07, 0, abs(q.x));
                }
                else if (t < 3.5) { a = smoothstep(1, 0, r); a = a * a * .55 + smoothstep(.3, .12, r); c = lerp(c * 1.6, 1.6, smoothstep(.28, .05, r) * .55); add = 1; }
                else { sincos(rn, s, z); q = mul(float2x2(z, -s, s, z), q); a = smoothstep(1, .7, abs(q.x) * 2.6 + abs(q.y)); add = .4; }
                a *= i.c.a; clip(a - .004); return float4(c * a, a * (1 - add));
            }
            ENDCG
        }
    }
}
