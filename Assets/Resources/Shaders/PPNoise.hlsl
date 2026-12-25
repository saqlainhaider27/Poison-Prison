#ifndef PP_NOISE_INCLUDED
#define PP_NOISE_INCLUDED

float PPHash(float2 p) {
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float PPNoise(float2 p) {
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = PPHash(i);
    float b = PPHash(i + float2(1, 0));
    float c = PPHash(i + float2(0, 1));
    float d = PPHash(i + float2(1, 1));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

float PPFbm(float2 p) {
    float v = PPNoise(p) * 0.55;
    v += PPNoise(p * 2.03 + 17.1) * 0.3;
    v += PPNoise(p * 4.01 + 41.7) * 0.15;
    return v;
}

float2 PPRotate(float2 p, float a) {
    float s = sin(a);
    float c = cos(a);
    return float2(p.x * c - p.y * s, p.x * s + p.y * c);
}

#endif
