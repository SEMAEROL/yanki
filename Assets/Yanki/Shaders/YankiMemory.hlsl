// YANKI - "Hatıra" alanı.
// Yanan her lamba bir küre tanımlar. Kürenin içi 1971'i (geçmiş), dışı bu geceyi (şimdi) gösterir.
// C# tarafı: World/MemoryField.cs bu global değişkenleri her karede günceller.
#ifndef YANKI_MEMORY_INCLUDED
#define YANKI_MEMORY_INCLUDED

#define YANKI_MAX_LAMPS 8
float4 _YankiLamps[YANKI_MAX_LAMPS];   // xyz: dünya konumu, w: yarıçap (metre)
int    _YankiLampCount;
float4 _YankiPulse;                    // Seslenme halkası: xyz merkez, w yarıçap (-100: yok)
float4 _YankiPulseShape;               // x: halkanın kalınlığı
float4 _YankiSun;                      // 1971 güneşi (nit)
float4 _YankiSunDir;
float4 _YankiEdge;                     // rgb: kenar parıltısı (nit), a: genişlik
float  _YankiWaterLevel;               // gölün güncel su yüksekliği
float4 _YankiGroundRect;               // xz: köşe, zw: 1/boyut

TEXTURE2D_ARRAY(_YankiGroundBC);
TEXTURE2D_ARRAY(_YankiGroundN);
TEXTURE2D_ARRAY(_YankiGroundM);
TEXTURE2D(_YankiSplat);
SAMPLER(yanki_trilinear_repeat_aniso8_sampler);
SAMPLER(yanki_linear_clamp_sampler);

float YHash(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float YNoise(float3 x)
{
    float3 i = floor(x), f = frac(x);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(YHash(i), YHash(i + float3(1,0,0)), f.x),
                     lerp(YHash(i + float3(0,1,0)), YHash(i + float3(1,1,0)), f.x), f.y),
                lerp(lerp(YHash(i + float3(0,0,1)), YHash(i + float3(1,0,1)), f.x),
                     lerp(YHash(i + float3(0,1,1)), YHash(i + float3(1,1,1)), f.x), f.y), f.z);
}

// Hatıra küresinin sınırına işaretli uzaklık: negatif = içeride (1971).
float YankiMemoryDistance(float3 ws)
{
    float d = 1000.0;
    for (int i = 0; i < _YankiLampCount; i++)
        d = min(d, distance(ws, _YankiLamps[i].xyz) - _YankiLamps[i].w);
    if (_YankiPulse.w > -50.0 && _YankiPulseShape.x > 0.01)
    {
        float halfWidth = _YankiPulseShape.x * 0.5;
        d = min(d, abs(distance(ws, _YankiPulse.xyz) - (_YankiPulse.w - halfWidth)) - halfWidth);
    }
    if (d < 3.0 && d > -3.5)  // gürültü yalnızca sınırın yakınında hesaplanır
        d += (YNoise(ws * 0.7) - 0.5) * 2.4 + (YNoise(ws * 3.1) - 0.5) * 0.7;
    return d;
}

float3 YankiEdgeGlow(float d)
{
    float a = saturate(1.0 - abs(d) / max(_YankiEdge.a, 0.01));
    return _YankiEdge.rgb * a * a;
}

// Hatıranın içinde akşamüstü güneşi: güneş + gökyüzü dolgusu, doğrudan yüzeye işlenir ki sınır keskin kalsın.
float3 YankiPastLight(float3 baseColor, float3 n, float ao, float d)
{
    float inside = saturate(-d * 1.2);
    float sun = saturate(dot(n, _YankiSunDir.xyz) * 0.85 + 0.15);
    float3 sky = lerp(float3(0.34, 0.27, 0.19), float3(0.50, 0.60, 0.74), n.y * 0.5 + 0.5);
    return baseColor * (_YankiSun.rgb * sun * 0.75 + sky * _YankiSun.g * 0.62) * ao * inside;
}

// Elli yıl su altında kalmış yüzey: üstte çamur birikir, duvarda akıntı izi kalır, her şey ıslaktır.
void YankiApplySilt(float3 ws, float3 geomN, float amount, inout float3 baseColor, inout float smoothness,
                    inout float metallic, inout float ao, inout float3 normalWS)
{
    if (amount <= 0.001) return;
    float up = saturate(geomN.y);
    float n = YNoise(ws * 1.3) * 0.65 + YNoise(ws * 5.7) * 0.35;
    float drip = YNoise(float3(ws.x * 7.0, ws.y * 0.55, ws.z * 7.0));
    float cover = saturate(up * up * 1.5 - 0.25 + (n - 0.45) * 1.2);           // yatay yüzeyde çökelti
    float streak = saturate((drip - 0.50) * 2.2) * (1.0 - up) * 0.55;           // dikey yüzeyde iz
    float silt = saturate((cover + streak) * amount);

    float2 uv = ws.xz * 0.45;
    float3 mud = SAMPLE_TEXTURE2D_ARRAY(_YankiGroundBC, yanki_trilinear_repeat_aniso8_sampler, uv, 0).rgb;
    float algae = saturate((YNoise(ws * 0.8 + 11.0) - 0.45) * 3.0);
    mud = lerp(mud, mud * float3(0.55, 0.78, 0.45), algae * 0.7);

    baseColor = lerp(baseColor * lerp(1.0, 0.62, amount), mud, silt);
    metallic *= 1.0 - silt;
    float wet = saturate(0.35 + (n - 0.4) * 1.4) * amount;
    smoothness = lerp(lerp(smoothness, max(smoothness, 0.72), wet), 0.42 + 0.4 * wet, silt);
    ao = lerp(ao, 1.0, silt * 0.5);
    normalWS = normalize(lerp(normalWS, geomN, silt * 0.65));
}

struct YGround { float3 c; float3 n; float ao; float h; float s; };

YGround YSample(float layer, float2 uv)
{
    YGround g;
    // İki ölçekte örnekleyip karıştırmak, dokunun kendini tekrar ettiğini gizler.
    float2 uv2 = float2(-uv.y, uv.x) * 0.37 + 0.31;
    float k = smoothstep(0.35, 0.65, YNoise(float3(uv * 0.35, layer)));
    float3 c1 = SAMPLE_TEXTURE2D_ARRAY(_YankiGroundBC, yanki_trilinear_repeat_aniso8_sampler, uv, layer).rgb;
    float3 c2 = SAMPLE_TEXTURE2D_ARRAY(_YankiGroundBC, yanki_trilinear_repeat_aniso8_sampler, uv2, layer).rgb;
    float4 m1 = SAMPLE_TEXTURE2D_ARRAY(_YankiGroundM, yanki_trilinear_repeat_aniso8_sampler, uv, layer);
    float4 m2 = SAMPLE_TEXTURE2D_ARRAY(_YankiGroundM, yanki_trilinear_repeat_aniso8_sampler, uv2, layer);
    float2 n1 = SAMPLE_TEXTURE2D_ARRAY(_YankiGroundN, yanki_trilinear_repeat_aniso8_sampler, uv, layer).rg * 2.0 - 1.0;
    float2 n2 = SAMPLE_TEXTURE2D_ARRAY(_YankiGroundN, yanki_trilinear_repeat_aniso8_sampler, uv2, layer).rg * 2.0 - 1.0;
    n2 = float2(n2.y, -n2.x);
    g.c = lerp(c1, c2, k);
    float4 m = lerp(m1, m2, k);
    g.ao = m.g; g.h = m.b; g.s = m.a;
    float2 n = lerp(n1, n2, k);
    g.n = float3(n, sqrt(saturate(1.0 - dot(n, n))));
    return g;
}

void YBlend(inout YGround a, YGround b, float w)
{
    float t = saturate((w * 2.0 - 1.0) + (b.h - a.h) * 0.9 + 0.5) * step(0.004, w); // yüksekliğe göre karışım
    t = lerp(t, 1.0, saturate(w * 4.0 - 3.0));
    a.c = lerp(a.c, b.c, t); a.n = lerp(a.n, b.n, t); a.ao = lerp(a.ao, b.ao, t); a.h = lerp(a.h, b.h, t); a.s = lerp(a.s, b.s, t);
}

// Dik yüzeyde doku yukarıdan izdüşürülünce uzar; bu yüzden kaya, baktığı yöne göre yandan örneklenir.
YGround YRock(float3 ws, float3 n)
{
    float w = smoothstep(0.35, 0.65, abs(n.x) / (abs(n.x) + abs(n.z) + 0.001) + (YNoise(ws * 0.35) - 0.5) * 0.3);
    YGround a = YSample(3, ws.xy * 0.17), b = YSample(3, ws.zy * 0.17);
    YBlend(a, b, w);
    float3 big = lerp(SAMPLE_TEXTURE2D_ARRAY(_YankiGroundBC, yanki_trilinear_repeat_aniso8_sampler, ws.xy * 0.031, 3).rgb,
                      SAMPLE_TEXTURE2D_ARRAY(_YankiGroundBC, yanki_trilinear_repeat_aniso8_sampler, ws.zy * 0.031, 3).rgb, w);
    a.c *= lerp(0.55, 1.5, saturate(dot(big, float3(0.6, 1.0, 0.4)) * 1.1));   // uzaktan da okunan iri kırıklar
    return a;
}

// Boşalan barajın kıyı izi: eski su çizgisinin altı çıplak ve yatay çizgili, üstü çalılık.
void YShoreline(float3 ws, float slope, inout YGround g)
{
    const float full = 22.5;
    float y = ws.y + (YNoise(ws * 0.05) - 0.5) * 1.2 + (YNoise(ws * 0.5) - 0.5) * 0.35;
    float side = smoothstep(60.0, 70.0, abs(ws.x)) + smoothstep(116.0, 128.0, ws.z);
    float below = (1.0 - smoothstep(full - 0.25, full + 0.25, y)) * saturate(side);
    float above = smoothstep(full + 0.2, full + 2.2, y) * saturate(side);
    float bands = YNoise(float3(ws.x * 0.015, y * 1.35, ws.z * 0.015)) * 0.6 + YNoise(float3(ws.x * 0.03, y * 4.2, ws.z * 0.03)) * 0.4;
    float crust = smoothstep(full - 4.5, full - 0.4, y) * below;                // en son açılan şerit en açık renkli
    float grain = dot(g.c, float3(0.3, 0.6, 0.1));
    float3 silt = float3(0.36, 0.31, 0.245) * (0.45 + grain * 2.6) * lerp(0.62, 1.28, bands) * (1.0 + crust * 0.45);
    g.c = lerp(g.c, silt, below * 0.85);
    g.s = lerp(g.s, 0.28, below);
    float bush = smoothstep(0.30, 0.62, YNoise(ws * 0.22) * 0.65 + YNoise(ws * 0.9) * 0.35);
    float3 leaf = lerp(float3(0.035, 0.045, 0.02), float3(0.10, 0.115, 0.045), YNoise(ws * 1.7)) * (0.5 + grain * 2.0);
    g.c = lerp(g.c, leaf, above * lerp(0.45, 1.0, bush));
    g.s = lerp(g.s, 0.15, above);
}

// Zemin katmanları: 0 çamur, 1 çatlak çamur, 2 çakıl, 3 kaya, 4 kaldırım taşı, 5 ot, 6 toprak yol
void YankiGround(float3 ws, float3 geomN, float memory, inout float3 baseColor, inout float smoothness,
                 inout float metallic, inout float ao, inout float3 normalWS)
{
    float4 sp = SAMPLE_TEXTURE2D(_YankiSplat, yanki_linear_clamp_sampler, (ws.xz - _YankiGroundRect.xy) * _YankiGroundRect.zw);
    float2 uv = ws.xz * 0.40;
    float cliff = saturate(smoothstep(60.0, 72.0, abs(ws.x)) + smoothstep(116.0, 128.0, ws.z));
    float slope = smoothstep(0.80, 0.62, geomN.y + (YNoise(ws * 0.6) - 0.5) * 0.18 - cliff * 0.06);
    float macro = YNoise(float3(ws.xz * 0.045, 3.0));
    YGround g;
    float puddle = 0.0;
    if (memory > 0.0)
    {
        g = YSample(0, uv);
        YBlend(g, YSample(1, uv * 0.9), sp.r);
        YBlend(g, YSample(2, uv * 1.1), sp.g);
        YGround cob = YSample(4, uv * 0.95);
        YBlend(g, cob, sp.b * 0.62);                       // taşların arası çamurla dolu
        if (slope > 0.004) YBlend(g, YRock(ws, geomN), slope);
        g.c *= lerp(0.85, 1.35, macro);
        YShoreline(ws, slope, g);
        float low = saturate((_YankiWaterLevel + 1.6 - ws.y) * 0.8);
        float wet = saturate(0.45 + (0.55 - macro) + low) * (1.0 - cliff * 0.75);
        puddle = smoothstep(0.42, 0.62, sp.a + low * 0.5 - g.h * 0.55) * (1.0 - slope) * (1.0 - cliff);
        g.c *= lerp(1.0, 0.62, saturate(wet * 0.7 + puddle));
        g.s = lerp(g.s, 0.74, wet * 0.65);
    }
    else
    {
        g = YSample(6, uv * 0.9);                          // çayır
        g.c *= float3(1.0, 1.12, 0.78);
        YBlend(g, YSample(5, uv * 0.9), smoothstep(0.60, 0.85, YNoise(float3(ws.xz * 0.16, 9.0))) * 0.7);   // dökülen yapraklar
        YBlend(g, YSample(4, uv * 0.95), sp.b);
        if (slope > 0.004) YBlend(g, YRock(ws, geomN), slope * 0.75);
        g.c *= lerp(1.45, 1.95, macro);
    }
    float3 n = normalize(float3(g.n.x, 1.35 * g.n.z, g.n.y));
    float3 T = normalize(float3(geomN.y, -geomN.x, 0.0));
    float3 B = cross(T, geomN);
    float3 nw = normalize(T * n.x + geomN * n.y - B * n.z);
    normalWS = normalize(lerp(nw, float3(0, 1, 0), puddle * 0.97));
    baseColor = lerp(g.c, float3(0.018, 0.02, 0.018), puddle * 0.8);
    smoothness = lerp(g.s, 0.965, puddle);
    ao = lerp(g.ao, 1.0, puddle);
    metallic = 0.0;
}
#endif
