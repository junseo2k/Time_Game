import { fit, clamp, ease, Rng, WHITE, TAU, ramp } from "../../core/index.js";

// Math_RPG_Test 접근 판: 흐르는 시종이 망치로 찍은 칸이 물 장판이 된다. 위에서 본 64px 칸 하나.
// 원점 = 칸 가운데. 흰 점과 함께 돌바닥이 갈라지고 돌 조각이 튐 → 금 사이로 물이 스며 둥글게 차오름
// → 물방울·잔물결 → 사라짐.
export const meta = {
  name: "Board paint water",
  desc: "Top-down tile smash: the stone floor cracks under a white wink, chips fly, water seeps up the cracks and floods out in a rimmed disc, then ripples away.",
  tags: ["water", "splash", "crack", "rubble", "topdown", "tile", "board", "once"],
  size: [64, 64],
  origin: [32, 32],
  duration: 9 / 12,
  loop: false,
  fps: 12,
  bg: "ground",
  // 게임 물 타일(141a26·1a2450·26357a)에서 밝게 이어지는 파랑, 청록 없음
  options: { palette: ["#141a26", "#1a2450", "#26357a", "#3a54a8", "#6a8ee0", "#b8d0ff", "#ffffff"], seed: 5 },
};

const D = meta.duration, RMAX = 21, NB = 14, NCRACK = 7, NCHIP = 14;
// 판 돌바닥 색(어둡게 → 밝게)
const STONE = ramp(["#0e1016", "#2c323d", "#8f98a6", "#c3c9d2"]);
const SEEP = 0.2;

const discR = (t) => RMAX * ease.outQuart(clamp((t - SEEP - 0.04) / 0.3, 0, 1));

function cracks(o) {
  const R = new Rng(o.seed + 11), out = [];
  for (let i = 0; i < NCRACK; i++) {
    let a = (i / NCRACK) * TAU + R.range(-0.3, 0.3), x = 0, y = 0;
    const pts = [[0, 0]], len = R.range(15, 25), n = 3;
    for (let k = 1; k <= n; k++) {
      a += R.range(-0.5, 0.5);
      const d = (len / n) * k;
      x = Math.cos(a) * d; y = Math.sin(a) * d;
      pts.push([x, y]);
    }
    out.push(pts);
  }
  return out;
}

function chips(o) {
  const R = new Rng(o.seed + 23), out = [];
  for (let i = 0; i < NCHIP; i++)
    out.push({ a: R.range(0, TAU), sp: R.range(12, 24), d: R.range(0, 0.05), life: R.range(0.22, 0.34), big: R.next() < 0.4, c: R.next() < 0.5 ? 2 : 3 });
  return out;
}
const fadeOf = (t) => 1 - clamp((t - D * 0.55) / (D * 0.4), 0, 1);

function beads(o) {
  const R = new Rng(o.seed), out = [];
  for (let i = 0; i < NB; i++)
    out.push({ a: (i / NB) * TAU + R.range(-0.2, 0.2), sp: R.range(18, 30), d: R.range(0, 0.06), life: R.range(0.3, 0.45), big: R.next() < 0.4 });
  return out;
}

export function drawBack(p, t, o) {
  const C = fit(o.palette, 7), r = discR(t), fade = fadeOf(t);
  if (r < 1 || fade <= 0) return;
  // 반투명 물: 바깥 C2, 왼쪽 위 빛 C3
  for (let y = Math.floor(-r); y <= r; y++)
    for (let x = Math.floor(-r); x <= r; x++) {
      if (x * x + y * y > r * r) continue;
      const d = Math.sqrt(x * x + y * y), tl = x + y < -r * 0.4;
      const br = x + y > r * 0.6, c = d > r - 3 && tl ? C[3] : d > r - 3 && br ? C[1] : C[2];
      p.blend(x, y, c, 0.7 * fade);
    }
  // 테: 왼쪽 위 밝게, 오른쪽 아래 어둡게
  for (let g = 0; g < TAU; g += 1 / Math.max(r, 4)) {
    const x = Math.cos(g) * r, y = Math.sin(g) * r, lit = Math.cos(g) + Math.sin(g) < 0;
    p.blend(x, y, lit ? C[5] : C[1], fade);
  }
  // 왼쪽 위 반짝임 2줄
  if (r > 8) { const k = -r * 0.45; p.line(k, k + 3, k + 3, k, C[6], 0.8 * fade); p.line(k + 1, k + 5, k + 5, k + 1, C[5], 0.5 * fade); }
}

export function draw(p, t, o) {
  const C = fit(o.palette, 7), fade = fadeOf(t);
  if (fade <= 0) return;
  // 금: 가운데에서 빠르게 뻗고, 물이 스며 파랗게 바뀐 뒤 물 원에 덮여 사라짐
  const grow = ease.outExpo(clamp(t / 0.09, 0, 1));
  if (grow > 0 && fade > 0) {
    const wet = t > SEEP;
    for (const pts of cracks(o)) {
      const total = pts.length - 1, upto = grow * total;
      for (let k = 0; k < total; k++) {
        if (k >= upto) break;
        const f = Math.min(1, upto - k), [x0, y0] = pts[k], [x1, y1] = pts[k + 1];
        const xe = x0 + (x1 - x0) * f, ye = y0 + (y1 - y0) * f;
        const under = Math.hypot(xe, ye) < discR(t) - 2;
        if (under) continue;
        p.line(x0 + 1, y0 + 1, xe + 1, ye + 1, STONE[2], fade);
        p.line(x0, y0, xe, ye, wet ? (k === 0 ? C[5] : C[3]) : STONE[0], fade);
      }
    }
  }
  // 돌 조각: 바깥으로 튀며 작아지고 떨어져 사라짐
  for (const c of chips(o)) {
    const v = clamp((t - c.d) / c.life, 0, 1);
    if (v <= 0 || v >= 1) continue;
    const dr = 3 + Math.min(c.sp, 22) * ease.outCubic(v), x = Math.cos(c.a) * dr, y = Math.sin(c.a) * dr;
    p.px(x, y, STONE[c.c]);
    if (c.big && v < 0.6) { p.px(x + 1, y, STONE[c.c - 1]); p.px(x, y + 1, STONE[1]); }
  }
  // 첫 장: 흰 점과 짧은 빛살
  if (t < 0.12) {
    const k = 1 - t / 0.12;
    p.disc(0, 0, 2 + 3 * k, WHITE, 1);
    for (let i = 0; i < 8; i++) { const a = (i / 8) * TAU + 0.39, L = 6 + 8 * k; p.line(Math.cos(a) * 4, Math.sin(a) * 4, Math.cos(a) * L, Math.sin(a) * L, C[5], k); }
    p.glow(0, 0, 18, C[5], 0.5 * k);
  }
  // 물방울: 가운데에서 바깥으로 날아가며 작아짐, 떨어진 자리에 작은 고리
  for (const b of beads(o)) {
    const v = clamp((t - SEEP - b.d) / b.life, 0, 1);
    if (v <= 0) continue;
    const dr = 4 + Math.min(b.sp, 22) * ease.outCubic(v), x = Math.cos(b.a) * dr, y = Math.sin(b.a) * dr;
    if (v < 1) {
      const tx = Math.cos(b.a) * (dr - 3 * (1 - v)), ty = Math.sin(b.a) * (dr - 3 * (1 - v));
      p.line(tx, ty, x, y, C[4], fade);
      p.px(x, y, v < 0.5 ? WHITE : C[5], fade);
      if (b.big && v < 0.6) p.px(x + 1, y, C[5], fade);
    } else {
      const w = clamp((t - SEEP - b.d - b.life) / 0.15, 0, 1);
      if (w < 1) { p.px(x - 1, y, C[4], (1 - w) * fade); p.px(x + 1, y, C[4], (1 - w) * fade); }
    }
  }
  // 잔물결 고리: 물 원보다 늦게 칸 끝까지 퍼짐
  const u = clamp((t - SEEP - 0.08) / (D * 0.6), 0, 1);
  if (u > 0 && u < 1) {
    const rr = 8 + 18 * ease.outCubic(u), a = (1 - u) * fade;
    for (let g = 0; g < TAU; g += 1 / rr) {
      const x = Math.cos(g) * rr, y = Math.sin(g) * rr;
      p.px(x, y, Math.cos(g) + Math.sin(g) < 0 ? C[5] : C[4], a);
    }
  }
}
