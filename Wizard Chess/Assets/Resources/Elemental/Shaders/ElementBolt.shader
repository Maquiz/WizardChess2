Shader "Elemental/Bolt"
{
    Properties { _Power ("Power", Float) = 3 }
    SubShader
    {
        Tags { "Queue"="Transparent+40" "RenderType"="Transparent" "IgnoreProjector"="True" } Blend One One ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Power;
            struct V { float4 p : SV_POSITION; float4 c : COLOR; float2 u : TEXCOORD0; };
            V vert(appdata_full v) { V o; o.p = UnityObjectToClipPos(v.vertex); o.c = v.color; o.u = v.texcoord.xy; return o; }
            float4 frag(V i) : SV_Target { float e = 1 - abs(i.u.y * 2 - 1); return float4(lerp(i.c.rgb, 1, smoothstep(.5, 1, e)) * smoothstep(0, .7, e) * _Power * i.c.a, 1); }
            ENDCG
        }
    }
}
