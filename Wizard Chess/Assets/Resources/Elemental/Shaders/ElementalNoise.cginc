#ifndef ELEMENTAL_NOISE_INCLUDED
#define ELEMENTAL_NOISE_INCLUDED
// Shared procedural noise for the elemental look. Kinds: 1 fire, 2 earth, 3 lightning, 4 ice, 5 shadow (ChessConstants.ELEMENT_*).
float3 eHash(float3 p)
{
    p = float3(dot(p, float3(127.1, 311.7, 74.7)), dot(p, float3(269.5, 183.3, 246.1)), dot(p, float3(113.5, 271.9, 124.6)));
    return frac(sin(p) * 43758.5453);
}
float eNoise(float3 p)
{
    float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    float4 a = float4(eHash(i).x, eHash(i + float3(1,0,0)).x, eHash(i + float3(0,1,0)).x, eHash(i + float3(1,1,0)).x);
    float4 b = float4(eHash(i + float3(0,0,1)).x, eHash(i + float3(1,0,1)).x, eHash(i + float3(0,1,1)).x, eHash(i + float3(1,1,1)).x);
    float4 c = lerp(a, b, f.z); float2 d = lerp(c.xy, c.zw, f.y); return lerp(d.x, d.y, f.x);
}
// Phones use fewer noise layers and a single search for cracks.
float eFbm(float3 p)
{
#ifdef ELEMENTAL_LITE
    return .62 * eNoise(p) + .38 * eNoise(p * 2.3);
#else
    return .5 * eNoise(p) + .27 * eNoise(p * 2.1) + .15 * eNoise(p * 4.3) + .08 * eNoise(p * 8.7);
#endif
}
// Distance to the nearest cell border: 0 on a crack.
float eCrack(float3 p)
{
    p += .35 * (eFbm(p * 1.5) - .5);
    float3 n = floor(p), f = frac(p), mr = 0, mg = 0; float md = 8;
#ifdef ELEMENTAL_LITE
    float m2 = 8;
    [unroll] for (int a = -1; a <= 1; a++) [unroll] for (int b = -1; b <= 1; b++) [unroll] for (int c = -1; c <= 1; c++)
    {
        float3 g = float3(a, b, c), r = g + eHash(n + g) - f; float d = dot(r, r);
        if (d < md) { m2 = md; md = d; } else m2 = min(m2, d);
    }
    return (sqrt(m2) - sqrt(md)) * .6;
#else
    [unroll] for (int k = -1; k <= 1; k++) [unroll] for (int j = -1; j <= 1; j++) [unroll] for (int i = -1; i <= 1; i++)
    {
        float3 g = float3(i, j, k), r = g + eHash(n + g) - f; float d = dot(r, r);
        if (d < md) { md = d; mr = r; mg = g; }
    }
    md = 8;
    [unroll] for (int k2 = -1; k2 <= 1; k2++) [unroll] for (int j2 = -1; j2 <= 1; j2++) [unroll] for (int i2 = -1; i2 <= 1; i2++)
    {
        float3 g = mg + float3(i2, j2, k2), r = g + eHash(n + g) - f, e = mr - r;
        if (dot(e, e) > 1e-4) md = min(md, dot(.5 * (mr + r), normalize(r - mr)));
    }
    return md;
#endif
}
#endif
