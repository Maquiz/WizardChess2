// Solid element bodies: fire, earth, lightning, shadow. Ice has its own shader because it refracts.
Shader "Elemental/Piece"
{
    Properties { _Kind ("Element", Float) = 1  _Seed ("Seed", Float) = 0  _Boost ("Glow boost", Float) = 1  _Scale ("Pattern scale", Float) = 1  _Dissolve ("Dissolve", Float) = 0  _EdgeCol ("Dissolve edge", Color) = (1,1,1,1)  _Over ("Overlay", Color) = (0,0,0,0)  _OverGlow ("Overlay glow", Float) = 0  _Cut ("Cut plane", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma target 3.5
        #pragma multi_compile _ ELEMENTAL_LITE
        #include "ElementalNoise.cginc"
        float _Kind, _Seed, _Boost, _Scale, _Dissolve, _OverGlow; float4 _EdgeCol, _Over, _Cut;
        struct Input { float3 op; float3 on; float3 viewDir; };
        void vert(inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.op = v.vertex.xyz * _Scale; o.on = v.normal; }
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            // takedowns: cut in half, eaten away, or washed over with another element
            if (_Cut.w > .5) clip(dot(i.op / _Scale, _Cut.xyz) + .012 * (eNoise(i.op * 14) - .5) * 4);
            float3 burn = 0;
            if (_Dissolve > .001) { float dn = saturate((eFbm(i.op * 4 + 3) - .2) * 1.7) - _Dissolve; clip(dn); burn = _EdgeCol.rgb * smoothstep(.09, 0, dn); }
            float3 p = i.op + _Seed, c = 0, e = 0; float t = _Time.y;
            float fr = pow(1 - saturate(dot(normalize(i.viewDir), o.Normal)), 2.6);
            float rough = .5, metal = 0;
            if (_Kind < 1.5)
            {
                float h = smoothstep(.055, 0, eCrack(p * 2.5)) * smoothstep(.3, .5, eFbm(p * 1.7));
                h *= .8 + .35 * sin(t * 3 + p.y * 5);
                c = float3(.075, .04, .034) * (.5 + eFbm(p * 9)); rough = .7;
                e = lerp(float3(1, .05, 0), float3(1, .3, .03), h) * h * 2.6 + float3(1, .14, .01) * fr * .45;
            }
            else if (_Kind < 2.5)
            {
                float k = eCrack(p * 2.3), ms = smoothstep(.62, .8, i.on.y * .45 + eFbm(p * 3.4) * .95);
                float3 st = lerp(float3(.10, .10, .085), float3(.50, .49, .40), eFbm(p * 6)) * (smoothstep(-.01, .05, k) * .75 + .25);
                c = lerp(st, lerp(float3(.025, .085, .01), float3(.13, .33, .035), eFbm(p * 20)), ms); rough = .95;
                e = float3(.3, 1, .12) * smoothstep(.024, 0, k) * smoothstep(.5, .62, eFbm(p * 1.5 + 4)) * (1.7 + .5 * sin(t * 1.6));
            }
            else if (_Kind < 3.5)
            {
                c = float3(.86, .89, .95); metal = 1; rough = .2;
                e = float3(.9, 1, .35) * fr * .5;
            }
            else
            {
                float g = smoothstep(.03, 0, eCrack(p * 2.1)) * smoothstep(.45, .58, eFbm(p * 1.6 + float3(0, t * .12, 0)));
                c = float3(.03, .014, .06); metal = .2; rough = .12;
                e = float3(.5, .12, 1) * (g * 4 + fr * 1.5 * (1 + .25 * sin(t * 2)));
            }
            o.Albedo = lerp(c, _Over.rgb, _Over.a); o.Metallic = metal * (1 - _Over.a * .6); o.Smoothness = 1 - rough;
            o.Emission = lerp(e * _Boost, _Over.rgb * _OverGlow, _Over.a) + burn;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
