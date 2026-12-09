import { fit, clamp, ease, Rng, WHITE, TAU } from "../../core/index.js";

// Math_RPG_Test 접근 판: 마른 시종이 망치로 찍어 물 장판을 빨아들인다. 위에서 본 64px 칸 하나.
// 원점 = 칸 가운데. 물 원이 가운데로 오그라들며 물줄기가 빨려 들고, 위로 물방울이 솟아 사라짐 → 드러난 바닥에 회갈색 먼지.
export const meta = {
  name: "Board drain water",
  desc: "Top-down tile tap drinks the water: the pool shrinks as streams curl in, a bead column lifts and winks out, grey-brown dust puffs from the bared floor.",
  tags: ["water", "absorb", "drain", "dust", "topdown", "tile", "board", "once"],
  size: [64, 64],
  origin: [32, 32],
  duration: 9 / 12,
  loop: false,
  fps: 12,
  bg: "ground",
  // 물 파랑(청록 없음) + 마른 현실 회갈색 먼지
  options: {
    palette: ["#141a26", "#1a2450", "#26357a", "#3a54a8", "#6a8ee0", "#b8d0ff", "#ffffff"],
    dust: ["#3a3128", "#5e5040", "#8a7a62", "#b8a888"],
    seed: 9,
  },
};

const D = meta.duration, R0 = 26, NS = 10;

const poolR = (t) => R0 * (1 - ease.inQuad(clamp(t / (D * 0.6), 0, 1)));

function streams(o) {
  const R = new Rng(o.seed), out = [];
  for (let i = 0; i < NS; i++)
    out.push({ a: (i / NS) * TAU + R.range(-0.2, 0.2), d: R.range(0, 0.12), life: R.range(0.22, 0.32), curl: R.range(0.5, 1.0) * (R.next() < 0.5 ? -1 : 1) });
  return out;
}

function puffs(o) {
  const R = new Rng(o.seed + 17), out = [];
  for (let i = 0; i < 8; i++)
    out.push({ a: (i / 8) * TAU + R.range(-0.3, 0.3), r: R.range(10, 22), d: R.range(0.3, 0.42), sz: R.range(1.5, 2.5) });
  return out;
}

export function drawBack(p, t, o) {
  const C = fit(o.palette, 7), r = poolR(t);
  if (r < 1) return;
  for (let y = Math.floor(-r); y <= r; y++)
    for (let x = Math.floor(-r); x <= r; x++) {
      if (x * x + y * y > r * r) continue;
      const d = Math.sqrt(x * x + y * y), tl = x + y < -r * 0.4;
      const br = x + y > r * 0.6;
      p.blend(x, y, d > r - 3 && tl ? C[3] : d > r - 3 && br ? C[1] : C[2], 0.8);
    }
  for (let g = 0; g < TAU; g += 1 / Math.max(r, 4)) {
    const x = Math.cos(g) * r, y = Math.sin(g) * r;
    p.px(x, y, Math.cos(g) + Math.sin(g) < 0 ? C[5] : C[1]);
  }
  if (r > 8) { const k = -r * 0.45; p.line(k, k + 3, k + 3, k, C[6], 0.8); }
  // 물이 빠진 자리: 마른 테두리 자국
  const dry = clamp((t - 0.15) / 0.3, 0, 1) * (1 - clamp((t - D * 0.7) / (D * 0.3), 0, 1));
  if (dry > 0) {
    const S = fit(o.dust, 4), rr = Math.max(r + 1, 4);
    const J = new Rng(o.seed + 5);
    for (let g = 0; g < TAU; g += 1 / R0) {
      const jr = R0 * 0.92 + J.int(-1, 1), keep = J.next() < 0.6;
      if (!keep || jr <= rr) continue;
      p.px(Math.cos(g) * jr, Math.sin(g) * jr, J.next() < 0.3 ? S[2] : S[1], 0.8 * dry);
    }
  }
}

export function draw(p, t, o) {
  const C = fit(o.palette, 7), S = fit(o.dust, 4);
  // 물줄기: 웅덩이 가장자리에서 휘며 가운데로
  for (const s of streams(o)) {
    const v = clamp((t - s.d) / s.life, 0, 1);
    if (v <= 0 || v >= 1) continue;
    const pos = (w) => {
      const rr = Math.max(poolR(s.d), 8) * (1 - ease.inQuad(w)), a = s.a + s.curl * ease.inQuad(w);
      return [Math.cos(a) * rr, Math.sin(a) * rr];
    };
    const [hx, hy] = pos(v), [tx, ty] = pos(Math.max(0, v - 0.35));
    p.line(tx, ty, hx, hy, (u) => (u < 0.5 ? C[3] : C[4]));
    p.px(hx, hy, C[5]);
  }
  // 가운데에 모인 물이 위로 솟아 사라짐
  const up = clamp((t - D * 0.35) / (D * 0.35), 0, 1);
  if (up > 0 && up < 1) {
    for (let i = 0; i < 4; i++) {
      const y = -2 - (up * 16 + i * 3) * ease.outQuad(up), a = 1 - up;
      p.px(0, y, i === 0 ? WHITE : C[5], a);
      if (i < 2) p.px(1, y + 1, C[4], a);
    }
    p.glow(0, -6 * up, 10, C[5], 0.35 * (1 - up));
  }
  // 드러난 바닥에서 회갈색 먼지가 피어오름
  for (const f of puffs(o)) {
    const v = clamp((t - f.d) / (D - f.d), 0, 1);
    if (v <= 0 || v >= 1) continue;
    const x = Math.cos(f.a) * f.r, y = Math.sin(f.a) * f.r - 3 * v;
    const al = 0.55 * (v < 0.2 ? v / 0.2 : 1 - (v - 0.2) / 0.8);
    p.disc(x, y, f.sz + v * 1.5, v < 0.4 ? S[3] : S[2], al);
  }
}
