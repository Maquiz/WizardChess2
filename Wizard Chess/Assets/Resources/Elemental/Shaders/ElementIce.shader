// Translucent ice: bends what is behind it, tints it blue, adds cracks, frost and a bright rim so overlapping pieces stay readable.
Shader "Elemental/Ice"
{
    Properties { _Seed ("Seed", Float) = 0  _Frost ("Frost", Range(0,1)) = .55  _Rim ("Rim", Float) = 1.1  _Boost ("Glow boost", Float) = 1  _Scale ("Pattern scale", Float) = 1  _Dissolve ("Dissolve", Float) = 0  _EdgeCol ("Dissolve edge", Color) = (1,1,1,1)  _Over ("Overlay", Color) = (0,0,0,0)  _OverGlow ("Overlay glow", Float) = 0  _Cut ("Cut plane", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Opaque" }
        GrabPass { "_IceGrab" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma target 3.5
        #pragma multi_compile _ ELEMENTAL_LITE
        #include "ElementalNoise.cginc"
        sampler2D _IceGrab; float _Seed, _Frost, _Rim, _Boost, _Scale, _Dissolve, _OverGlow; float4 _EdgeCol, _Over, _Cut;
        struct Input { float3 op; float3 on; float3 viewDir; float4 grab; float3 vn; };
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o); o.op = v.vertex.xyz * _Scale; o.on = v.normal;
            o.grab = ComputeGrabScreenPos(UnityObjectToClipPos(v.vertex)); o.vn = mul((float3x3)UNITY_MATRIX_IT_MV, v.normal);
        }
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            // takedowns: cut in half, eaten away, or washed over with another element
            if (_Cut.w > .5) clip(dot(i.op / _Scale, _Cut.xyz) + .012 * (eNoise(i.op * 14) - .5) * 4);
            float3 burn = 0;
            if (_Dissolve > .001) { float dn = saturate((eFbm(i.op * 4 + 3) - .2) * 1.7) - _Dissolve; clip(dn); burn = _EdgeCol.rgb * smoothstep(.09, 0, dn); }
            float3 p = i.op + _Seed;
            float nv = saturate(dot(normalize(i.viewDir), o.Normal)), fr = pow(1 - nv, 2.4);
            float w = smoothstep(.035, 0, eCrack(p * 3)), wob = eFbm(p * 5) - .5;
            float frost = saturate(smoothstep(.5, .72, eFbm(p * 4) + max(i.on.y, 0) * .22) * _Frost + fr * .35);
            float2 uv = i.grab.xy / i.grab.w + normalize(i.vn).xy * float2(-.035, .035) + wob * .03;
            float3 back = min(tex2D(_IceGrab, uv).rgb, 1.2);
            float3 inside = back * float3(.38, .72, 1) * (.55 + .35 * nv) + float3(.015, .1, .2);
            o.Albedo = lerp(float3(.03, .09, .14), float3(.72, .88, .96), frost); o.Metallic = 0; o.Smoothness = lerp(.94, .5, frost);
            o.Emission = (inside * (1 - frost * .8) + float3(.35, .78, 1) * (w * .42 + fr * _Rim)) * _Boost;
            o.Albedo = lerp(o.Albedo, _Over.rgb, _Over.a); o.Emission = lerp(o.Emission, _Over.rgb * _OverGlow, _Over.a * .85) + burn;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
