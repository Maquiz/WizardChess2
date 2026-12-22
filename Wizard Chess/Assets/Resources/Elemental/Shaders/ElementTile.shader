// Board squares. Each side of the board takes on the element of the army that starts there.
Shader "Elemental/Tile"
{
    Properties { _Kind ("Element", Float) = 0  _Light ("Light square", Float) = 0  _Glow ("Tint", Color) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #define _SPECULARHIGHLIGHTS_OFF 1 // a broad sheen would grey out the dark squares
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.5
        #pragma multi_compile _ ELEMENTAL_LITE
        #include "ElementalNoise.cginc"
        float _Kind, _Light; float4 _Glow;
        struct Input { float3 worldPos; float2 q; };
        void vert(inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.q = v.vertex.xz; }
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            float3 p = i.worldPos, a, b, e = 0; float n = eFbm(p * 3.2), n2 = eFbm(p * 9), rough = .6, metal = 0;
            float k = eCrack(p * 1.15 + 7);
            if (_Kind < .5)      { a = float3(.045,.037,.09); b = float3(.16,.13,.12); }
            else if (_Kind < 1.5){ a = float3(.02,.013,.012); b = float3(.26,.135,.065); e = float3(1,.2,.02) * smoothstep(.022,0,k) * (1 - _Light) * .55; }
            else if (_Kind < 2.5){ a = float3(.028,.045,.014); b = float3(.23,.175,.1); rough = .9; }
            else if (_Kind < 3.5){ a = float3(.028,.03,.05); b = float3(.26,.27,.32); metal = .5; rough = .38; }
            else if (_Kind < 4.5){ a = float3(.006,.032,.085); b = float3(.17,.33,.46); rough = .55; e = float3(.3,.75,1) * smoothstep(.03,0,k) * lerp(.16,.05,_Light); }
            else                 { a = float3(.012,.006,.026); b = float3(.12,.08,.18); rough = .3; e = float3(.45,.1,1) * smoothstep(.02,0,k) * (1 - _Light) * .3; }
            float3 c = lerp(a, b, _Light) * (.62 + .7 * n + .2 * (n2 - .5));
            o.Albedo = lerp(c, _Glow.rgb, _Glow.a * .6); o.Metallic = metal; o.Smoothness = 1 - rough; o.Occlusion = .3; o.Emission = e + _Glow.rgb * _Glow.a * .35;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
