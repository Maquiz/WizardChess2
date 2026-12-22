// Marks left on the board: scorch, quake cracks, burn, frost, shadow pool (1-5), army ring (6), legal move (7).
Shader "Elemental/Decal"
{
    Properties { _Kind ("Kind", Float) = 1  _Life ("Life", Range(0,1)) = 1  _Seed ("Seed", Float) = 0  _Color ("Ring colour", Color) = (1,.8,.3,1) }
    SubShader
    {
        Tags { "Queue"="Geometry+20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Offset -2,-2
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
        #pragma multi_compile _ ELEMENTAL_LITE
            #include "UnityCG.cginc"
            #include "ElementalNoise.cginc"
            float _Kind, _Life, _Seed; float4 _Color;
            struct V { float4 p : SV_POSITION; float2 q : TEXCOORD0; };
            V vert(appdata_base v) { V o; o.p = UnityObjectToClipPos(v.vertex); o.q = v.texcoord.xy * 2 - 1; return o; }
            float4 frag(V i) : SV_Target
            {
                float2 q = i.q; float l = _Life, r = length(q), a, b, al; float3 c; float t = _Time.y;
                if (_Kind < 1.5) { b = eFbm(float3(q * 3, _Seed)); a = smoothstep(1, .35, r + b * .5); c = lerp(.01, float3(1, .25, .02) * 2.2 * l * l, smoothstep(.45, .6, b)); al = a * l; }
                else if (_Kind < 2.5) { b = eCrack(float3(q * 2, _Seed)); a = smoothstep(1, .3, r); c = lerp(float3(.02, .015, .01), float3(.4, 1, .2) * l * l, .25); al = smoothstep(.08, 0, b) * a * l; }
                else if (_Kind < 3.5) { b = eCrack(float3(q * 3, _Seed)); a = smoothstep(1, .2, r); c = lerp(.02, float3(.9, 1, .3) * 2.5, l * l); al = (smoothstep(.09, 0, b) + .35) * a * l; }
                else if (_Kind < 4.5) { b = eCrack(float3(q * 2.6, _Seed)); a = smoothstep(1, .5, r + .35 * eFbm(float3(q * 4, _Seed))); c = float3(.62, .88, 1) * (.7 + smoothstep(.07, 0, b)); al = a * l * .7; }
                else if (_Kind < 5.5) { float an = atan2(q.y, q.x); b = eFbm(float3(q * 2 + float2(sin(t + an), cos(t)), _Seed + t * .5)); a = r + b * .35; c = lerp(float3(.02, 0, .05), float3(.55, .12, 1) * 1.6, smoothstep(.62, .95, a)); al = smoothstep(1.1, .85, a) * l; }
                else if (_Kind > 6.5) { a = max(abs(q.x), abs(q.y)); b = smoothstep(.035, 0, abs(a - .84)); r = smoothstep(.3, .9, a) * step(a, .84); c = _Color.rgb * (.8 + b * 1.6); al = saturate(b + r * .32 + .1 * step(a, .84)) * (.82 + .18 * sin(t * 3)); }
                else { a = smoothstep(.1, 0, abs(r - .84)); b = smoothstep(.02, 0, abs(r - .84) - .025); c = _Color.rgb * (.7 + b * 1.5); al = saturate(a * .35 + b) * (.8 + .2 * sin(t * 2 + _Seed)) * l * _Color.a; }
                return float4(c, saturate(al));
            }
            ENDCG
        }
    }
}
