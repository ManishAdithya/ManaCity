Shader "HR/Facade"
{
    Properties { _Albedo("Albedo",2D)="white"{} [NoScaleOffset]_Normal("Normal",2D)="bump"{} [NoScaleOffset]_Mask("AO Rough Metal",2D)="white"{} _Tile("Tiles per metre",Float)=.3 _Bump("Bump",Float)=1 [NoScaleOffset]_Second("Worn plaster",2D)="white"{} [NoScaleOffset]_Stone("Stone",2D)="white"{} [NoScaleOffset]_Brick("Brick",2D)="white"{} [NoScaleOffset]_BrickN("Brick normal",2D)="bump"{} [NoScaleOffset]_Cement("Cement",2D)="white"{} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Back
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Albedo); SAMPLER(sampler_Albedo); TEXTURE2D(_Normal); TEXTURE2D(_Mask); TEXTURE2D(_Second); TEXTURE2D(_Stone); TEXTURE2D(_Brick); TEXTURE2D(_BrickN); TEXTURE2D(_Cement);
        CBUFFER_START(UnityPerMaterial) float4 _Albedo_ST; float _Tile, _Bump; CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex HRVert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #include "HRPasses.hlsl"
            // uv: metres along, metres up, bays, floors. uv1: seed, style, wall length, wall height (style < 0: blank wall)
            half4 frag(HV i) : SV_Target
            {
                float2 q = i.uv.xy; float pat = floor(i.uv1.x / 64 + .001), code = floor(i.uv1.y * 2 + .5) * .5, tc = max(0, floor(code / 16)); i.uv1.x -= pat * 64; float2 uv = q * _Tile + i.uv1.x * 7; half3 trim = pow(float3(fmod(tc - 1, 32), fmod(floor((tc - 1) / 32), 32), floor((tc - 1) / 1024)) / 31, 2.2); half3 a = SAMPLE_TEXTURE2D(_Albedo, sampler_Albedo, uv).rgb; half3 m = SAMPLE_TEXTURE2D(_Mask, sampler_Albedo, uv).rgb; half3 ts = UnpackNormalScale(SAMPLE_TEXTURE2D(_Normal, sampler_Albedo, uv), _Bump); float3 N = normalize(i.n);
                float seed = floor(i.uv1.x * 2048 + .5) / 2048, style = code - tc * 16, H = i.uv1.w, fh = H / max(1, i.uv.w), bw = i.uv1.z / max(1, i.uv.z); float n1 = fbm(q * .35 + seed * 31), n2 = vnoise(q * float2(3.1, .16) + seed * 13), n3 = fbm(q * 2.2 + seed);
                a = lerp(a, 1, .45) * i.col.rgb; float2 cell = float2(floor(q.x / bw), floor(q.y / fh)); float2 l = float2(frac(q.x / bw) * bw, frac(q.y / fh) * fh); float r = h21(cell + seed * 57), r2 = h21(cell * 1.7 + seed * 91);
                float lumi = dot(a, half3(.3, .5, .2)) / max(.05, dot(i.col.rgb, half3(.3, .5, .2))); half3 tp = trim * lumi * 1.06; bool painted = tc > 0 && style > -.5;
                if (painted)
                {   // second and third paint: floor bands, pilasters, whole bays, grooves, a coloured ground floor, white cornices
                    float slab = saturate(band(l.y, fh - .15, fh + 1) + band(l.y, -1, .13)), L = i.uv1.z, ends = 1 - band(q.x, .34, L - .34), third = floor(cell.x / 3), pil = saturate(ends + band(frac(q.x / (bw * 3)) * bw * 3, -.1, .22) + band(frac(q.x / (bw * 3)) * bw * 3, bw * 3 - .12, 999)), k = h21(float2(cell.x, floor(seed * 401))); half3 white = lumi * half3(.80, .78, .72);
                    if (pat < 1.5) a = lerp(a, tp, slab);
                    else if (pat < 2.5) { a = lerp(a, tp, pil); a = lerp(a, white, slab * (1 - pil)); }
                    else if (pat < 3.5) { a = k < .27 ? tp : k < .45 ? white : k < .55 ? lerp(tp, white, .55) : a; a = lerp(a, white, slab * step(.5, frac(seed * 17))); }
                    else if (pat < 4.5) { float gr = frac(q.y / .64) * .64; a = lerp(a, tp, band(gr, 0, .075) * step(fh * .9, q.y)); a = lerp(a, a * .45, band(gr, .075, .1) * step(fh * .9, q.y) * .6); a = lerp(a, tp, ends); }
                    else if (pat < 5.5) { a = q.y < fh ? lerp(tp, white, step(.6, frac(seed * 23)) * .4) : a; a = lerp(a, white, slab); }
                    else { a = lerp(a, white, saturate(slab + ends)); a = lerp(a, tp, band(l.y, fh - .30, fh - .15) * .9); }
                }
                if (H > 20 && !painted) { float k = fmod(floor(cell.x / 2) + floor(seed * 9), 3); a = lerp(a, a * half3(.80, .62, .52), step(k, .5)); a = lerp(a, a * 1.12, step(1.5, k)); }
                if (style > .5 && !painted) a *= lerp(1, half3(.72, .66, .6), band(l.y, 0, .28) * step(1.5, style)); // floor band
                a *= lerp(1, .5, smoothstep(.42, .85, n2) * saturate((q.y / H - .35) * 1.3) * .8 + smoothstep(H - .1, H - 1.4, q.y) * 0); a *= lerp(.5, 1, saturate(q.y * .7 + n3 - .1)); a *= lerp(.82, 1.08, n1);
                // patches where the paint has gone, rain streaks under the parapet, a stone plinth on some fronts
                float worn = smoothstep(.60, .78, fbm(q * .55 + seed * 77) + smoothstep(1.6, 0, q.y) * .14 + smoothstep(H - 1.2, H, q.y) * .08) * step(.35, frac(seed * 5.3)); half3 w2 = SAMPLE_TEXTURE2D(_Second, sampler_Albedo, q * .33).rgb; a = lerp(a, w2 * lerp(half3(.95, .92, .88), i.col.rgb, .6) * .9, worn * .5);
                // finish of the wall (colour alpha): bare brick in a concrete frame, glazed tiles, stone strips, raw cement
                float tileGloss = 0; int kind = (int)(i.col.a * 255 + .5);
                if (kind < 250 && H > 0)
                {
                    float g = lerp(.8, 1.1, n1) * lerp(1, .72, smoothstep(.45, .9, n2));
                    if (kind < 30) { float slab = saturate(1 - band(l.y, .28, fh + 1)) , post = i.uv.z > .5 ? 1 - band(frac(q.x / (bw * 2)) * bw * 2, .24, bw * 2) : 0, frame = saturate(slab + post); half3 b = SAMPLE_TEXTURE2D(_Brick, sampler_Albedo, q * .42).rgb, k = SAMPLE_TEXTURE2D(_Cement, sampler_Albedo, q * .4 + seed).rgb; float smear = smoothstep(.52, .66, fbm(q * .8 + seed * 9)) * .8; a = lerp(lerp(b * half3(1.05, .82, .72), k * .85, smear), k * .8, frame) * g; ts = lerp(UnpackNormalScale(SAMPLE_TEXTURE2D(_BrickN, sampler_Albedo, q * .42), 1), ts, saturate(frame + smear)); }
                    else if (kind < 90) { float2 t = q / float2(.6, .3); float2 id = floor(t), c = abs(frac(t) - .5); float w = fwidth(t.x) + .01, grout = smoothstep(.5 - .012 - w, .5 - .004, c.x) + smoothstep(.5 - .02 - w, .5 - .008, c.y); half3 base = lerp(i.col.rgb, half3(.72, .68, .62), .45), alt = h21(floor(seed * 7) + 3) > .5 ? half3(.32, .17, .11) : half3(.16, .19, .24); a = lerp(base, alt, step(.62, h21(float2(floor(q.x / bw * 2), seed * 40)))) * lerp(.93, 1.05, h21(id + seed)) * lerp(.85, 1.05, n1); a = lerp(a, a * .45, saturate(grout) * .7); ts = lerp(half3((h21(id) - .5) * .03, (h21(id + 9) - .5) * .03, 1), half3(0, 0, 1), saturate(grout)); tileGloss = 1 - saturate(grout); }
                    else if (kind < 150) { float strip = band(frac(q.x / (bw * 3) + seed) * 3, 0, 1); float2 t = q / float2(.45, .15); t.x += h21(float2(floor(t.y), 3)) ; float2 c = abs(frac(t) - .5); float joint = smoothstep(.40, .5, c.y) * .6 + smoothstep(.47, .5, c.x) * .6; half3 st = SAMPLE_TEXTURE2D(_Stone, sampler_Albedo, q * .5 + h21(floor(t))).rgb * lerp(.55, 1.1, h21(floor(t) + 5)) * half3(1.0, .86, .72); a = lerp(a, st * (1 - saturate(joint) * .6), strip); ts = lerp(ts, normalize(half3((h21(floor(t)) - .5) * .25, -.2 * smoothstep(.36, .5, c.y) * sign(frac(t.y) - .5), 1)), strip); }
                    else { half3 k = SAMPLE_TEXTURE2D(_Cement, sampler_Albedo, q * .35 + seed).rgb; a = k * half3(.92, .90, .86) * g; }
                }
                float plinth = step(q.y, .55) * step(.55, frac(seed * 9.1)) * (painted ? 0 : 1); a = lerp(a, SAMPLE_TEXTURE2D(_Stone, sampler_Albedo, q * .8).rgb * .7, plinth);
                half sm = lerp(lerp((1 - m.g) * .5, .80, tileGloss), .55, plinth); half occ = m.r; half3 emit = 0; float metal = 0;
                if (style > 4.5 && i.uv.z > .5)
                {   // plain panes of a hand-built front, tinted by the wall colour
                    float ph = fh / max(1, round(fh / 1.6)); float2 pane = float2(floor(q.x / bw), floor(q.y / ph)), c = float2(frac(q.x / bw) * bw, frac(q.y / ph) * ph); float bar = saturate(1 - band(c.x, .03, bw - .03) * band(c.y, .03, ph - .03)); half3 g = i.col.rgb * i.col.rgb * lerp(.86, 1.06, h21(pane + seed * 31));
                    float lamp = 0; if (q.y < 5.4 && H < 7)
                    {   // at street level one looks into the shop: lamps, shelves full of goods, a darker floor, some shutters half down
                        float3 V = normalize(_WorldSpaceCameraPos - i.ws), X = float3(-N.z, 0, N.x); float2 v = float2(dot(V, X), V.y) / max(.2, dot(V, N)), b = q - v * 1.7, w1 = q - v * .5; float shop = floor(q.x / max(3.2, bw * 2)), k = h21(float2(shop, seed * 40)), on = step(.18, k), far = saturate(1.5 - length(_WorldSpaceCameraPos - i.ws) / 45);
                        float2 s = b / lerp(float2(.30, .40), float2(.55, .62), step(.6, k)), id = floor(s), f2 = frac(s); half3 goods = lerp(half3(.5, .45, .4), half3(h21(id + 3.7), h21(id + 7.1), h21(id + 13.3)), .62); float item = band(f2.x, .10, .90) * band(f2.y, .06, .55 + .3 * h21(id + 1)) * step(.22, h21(id + 21));
                        half3 wall2 = lerp(half3(.34, .28, .21), half3(.30, .33, .35), step(.5, h21(float2(shop, 8)))); half3 in_ = lerp(wall2 * .8, lerp(wall2 * .45, goods * .75, item), lerp(.35, 1, far)); in_ *= lerp(.35, 1, smoothstep(.0, 1.1, b.y)); in_ = lerp(in_, half3(1.5, 1.32, 1.05), band(b.y, H - .55, H - .38) * step(.35, frac(b.x / 1.4)));
                        float who = floor(w1.x / 1.7), px = (frac(w1.x / 1.7) - .5) * 1.7, body = step(.72, h21(float2(who, seed * 9 + 2))) * smoothstep(.23, .19, abs(px)) * step(w1.y, 1.35) + step(.72, h21(float2(who, seed * 9 + 2))) * step(length(float2(px, w1.y - 1.52)), .13); in_ = lerp(in_, half3(.05, .045, .05), saturate(body) * .85);
                        g = lerp(g * .5, in_, on * .9); lamp = on * (1 - bar);
                    }
                    a = lerp(g, g * .45 + .05, bar); emit = a * lamp * lerp(.9, 1.5, _HRDark); sm = lerp(.93, .5, bar); ts = lerp(half3((h21(pane) - .5) * .016, (h21(pane + 3) - .5) * .016, 1), half3(0, 0, 1), bar); occ = 1;
                }
                else if (style > 3.5 && i.uv.z > .5)
                {   // glass showroom front: tinted panes in slim aluminium, a spandrel at each floor, blinds and lights behind some of them
                    float pw = bw / 2; float2 pane = float2(floor(q.x / pw), floor(q.y / fh * 2)), c = float2(frac(q.x / pw) * pw, frac(q.y / fh * 2) * fh * .5); float bar = saturate(1 - band(c.x, .035, pw - .035) * band(c.y, .035, fh * .5 - .035)), spandrel = band(l.y, 0, .55), edge = 1 - band(q.x, .3, i.uv1.z - .3) * band(q.y, 0, H - .25), p1 = h21(pane + seed * 31); half3 tint = seed > .66 ? half3(.020, .055, .085) : seed > .33 ? half3(.020, .060, .050) : half3(.055, .050, .045);
                    float blind = step(.62, p1); half3 g = lerp(tint, tint + half3(.10, .095, .085) * lerp(.7, 1, lerp(frac(q.y * 12), .5, saturate(fwidth(q.y) * 30))), blind * .6); g = lerp(g, tint * 1.6 + .015, spandrel); float open = 1 - saturate(bar + edge); a = lerp(a, half3(.42, .43, .44), bar * (1 - edge)); a = lerp(a, g, open); sm = lerp(lerp(sm, .6, bar), .95, open); ts = lerp(ts, half3((h21(pane) - .5) * .02, (h21(pane + 3) - .5) * .02, 1), open); occ = lerp(occ, 1, open); emit = open * (1 - spandrel) * step(lerp(.80, .52, _HRDark), h21(pane + seed * 77)) * lerp(half3(.95, .78, .52), half3(.72, .82, .95), step(.5, frac(seed * 13))) * .55;
                }
                else if (style >= 0 && i.uv.z > .5)
                {
                    float ww = min(bw * .56, lerp(1.1, 1.75, frac(seed * 7.7))), x0 = (bw - ww) * .5, y0 = .92, y1 = min(fh - .55, 2.22); if (style > 2.5) { ww = bw * .86; x0 = bw * .07; y0 = .5; y1 = fh - .3; }
                    bool door = r > .86 && style < 2.5; if (door) y0 = .12; float2 w = float2(l.x - x0, l.y - y0); float hh = y1 - y0; float inside = band(l.x, x0, x0 + ww) * band(l.y, y0, y1), rim = painted ? .15 : .09, surround = band(l.x, x0 - rim, x0 + ww + rim) * band(l.y, y0 - rim, y1 + rim) - inside;
                    if (pat > 5.5 && painted) { float2 ar = float2((l.x - x0) / ww * 2 - 1, (l.y - (y0 + hh * .74)) / (hh * .26)), ao = float2((l.x - x0 + rim) / (ww + rim * 2) * 2 - 1, (l.y - (y0 + hh * .74)) / (hh * .26 + rim)); float cutr = ar.y > 0 ? saturate((1 - dot(ar, ar)) * 12 + .5) : 1, cuto = ao.y > 0 ? saturate((1 - dot(ao, ao)) * 12 + .5) : 1; surround = saturate((surround + inside) * cuto - inside * cutr); inside *= cutr; }
                    a = lerp(a, painted ? (pat > 1.5 && pat < 3.5 ? lumi * half3(.80, .78, .72) : tp) : a * 1.35 + .05, saturate(surround) * (painted ? .95 : .6)); a = lerp(a, a * lerp(.45, 1, saturate((y0 - l.y) * 1.1 + n2 * .5)), band(l.x, x0, x0 + ww) * step(l.y, y0 - .1));
                    // the opening is a real recess: trace the eye ray to the sill, the jambs and the pane 17 cm in
                    float3 V = normalize(_WorldSpaceCameraPos - i.ws), S = GetMainLight().direction, X = float3(-N.z, 0, N.x); float2 v = float2(dot(V, X), V.y) / max(.12, dot(V, N)), sn = float2(dot(S, X), S.y) / max(.05, dot(S, N)); const float D = .17; float2 p = w - v * D, box = float2(ww, hh); float2 past = max(-p, p - box); bool jamb = max(past.x, past.y) > 0 && style < 2.5; float2 full = abs(v) + 1e-4, room2 = v > 0 ? w / full : (box - w) / full; float dt = min(min(room2.x, room2.y), D); float2 hit = w - v * dt; float2 toSun = hit + sn * (jamb ? dt : D); bool shade = dot(S, N) < .02 || toSun.x < 0 || toSun.y < 0 || toSun.x > ww || toSun.y > hh; if (style > 2.5) { p = w; shade = false; }
                    float panes = style > 2.5 ? 3 : 2; float px = frac(p.x / ww * panes) * ww / panes; float frame = saturate(1 - band(p.x, .055, ww - .055) * band(p.y, .055, hh - .055) + band(px, -.012, .04) + band(p.y, hh * .7, hh * .7 + .045) * step(style, 2.5));
                    float2 gp = w - v * .035; float grille = style < 2.5 && r2 < .7 && !door ? max(band(frac(gp.y / .14) * .14, 0, .013), band(frac(gp.x / .3) * .3, 0, .014)) * step(0, gp.x) * step(gp.x, ww) * step(0, gp.y) * step(gp.y, hh) : 0; float2 rp = w - v * .5; half3 cloth = lerp(half3(.34, .25, .17), half3(.12, .20, .24), r2) * lerp(.5, 1.1, vnoise(float2(rp.x * 13 + r * 40, 1))); float drawn = step(.40, r) * smoothstep(.10, .16, abs(frac(rp.x / ww + r2) - .5)); half3 room = lerp(half3(.016, .018, .021), cloth * .5, drawn);
                    half3 fc = r2 > .5 ? half3(.46, .46, .44) : r2 > .25 ? half3(.17, .095, .05) : half3(.12, .20, .18); half3 g = room; if (door) { float2 dp = abs(frac(float2(p.x / ww * 2, p.y / hh * 3)) - .5); g = fc * lerp(.55, .9, step(max(dp.x, dp.y), .36)); }
                    g = lerp(g, fc, saturate(frame) * (door ? .4 : 1)); half3 reveal = a * 1.1 * (hit.y < .004 ? 1.15 : 1); g = jamb ? reveal : g; g = lerp(g, half3(.075, .07, .065), grille); a = lerp(a, g, inside); float lit = step(lerp(.90, .40, saturate(_HRDark * 1.1)), frac(r * 7.77 + seed * 3)) * (door ? 0 : 1) * (style > 2.5 ? _HRDark : 1); float glassy = jamb || door ? 0 : 1 - saturate(frame + grille); sm = lerp(sm, lerp(.3, .93, glassy), inside); occ = lerp(occ, jamb ? lerp(.85, .5, dt / D) : .55, inside); ts = lerp(ts, half3(0, 0, 1), inside);
                    if (shade && inside > .5) i.ws += 0; a *= lerp(1, .42, inside * (shade ? 1 : 0) * (dot(S, N) > 0 ? 1 : 0)); emit = inside * lit * glassy * lerp(lerp(half3(.95, .62, .28), half3(.80, .90, 1), step(.45, r2) * saturate(_HRDark * 2)), cloth * 2.2, drawn) * lerp(.8, .62, _HRDark) * lerp(1, .55 + .9 * frac(r * 31), _HRDark);
                    if (inside > .5 && !door && !jamb) ts.xy += (h21(cell + floor(p.x / ww * panes)) - .5) * .03;
                }
                a *= lerp(1, lerp(.72, .92, smoothstep(.3, .75, n2 + n1 * .3)), _HRRain); sm = lerp(sm, max(sm, .5), _HRRain); return HRLit(i, HRNormal(N, ts, float3(N.z, 0, -N.x)), a, sm, occ, metal, emit);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ZeroFrag
            #pragma multi_compile_instancing
            #include "HRPasses.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment ZeroFrag
            #pragma multi_compile_instancing
            #include "HRPasses.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment NormalFrag
            #pragma multi_compile_instancing
            #include "HRPasses.hlsl"
            ENDHLSL
        }
    }
}
