Shader "Elemental/Sky"
{
    Properties { _Left ("Left", Color) = (.85,.13,.05,1)  _Mid ("Middle", Color) = (.62,.09,.5,1)  _Right ("Right", Color) = (.04,.12,.55,1) }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
        #pragma multi_compile _ ELEMENTAL_LITE
            #include "UnityCG.cginc"
            #include "ElementalNoise.cginc"
            float4 _Left, _Mid, _Right;
            struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(appdata_base v) { V o; o.p = UnityObjectToClipPos(v.vertex); o.d = v.vertex.xyz; return o; }
            float4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float t = _Time.y;
                float n = eFbm(d * 2.6 + float3(0, t * .01, 0)), m = eFbm(d * 5 + n * 2);
                float3 w = lerp(_Left.rgb, _Mid.rgb, smoothstep(-.7, 0, d.x)); w = lerp(w, _Right.rgb, smoothstep(-.05, .6, d.x));
                float cloud = smoothstep(.42, .8, n * .55 + m * .55) * smoothstep(-1, -.1, d.y);
                float3 c = lerp(float3(.008, .005, .026), w * .42, cloud * (.35 + .65 * smoothstep(.35, .7, m))) + w * .018;
                float3 q = d * 90; float s = smoothstep(.12, .02, length(frac(q) - .5)) * step(.985, eHash(floor(q)).x);
                return float4(c + s * .9, 1);
            }
            ENDCG
        }
    }
}
