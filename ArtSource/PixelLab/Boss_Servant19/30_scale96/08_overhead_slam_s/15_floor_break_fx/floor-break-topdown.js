import { fit, clamp, ease, Rng, WHITE, TAU } from "../../core/index.js";

// 19시 시종(Math_RPG_Test) 내려찍기 접촉: 탑다운 돌바닥이 쩍 갈라지고 조각이 튀어 올랐다 떨어지며,
// 갈라진 틈으로 물이 배어 나온다(찍은 자리가 물 지형이 됨). 원점 = 망치 머리가 닿은 바닥 가운데.
export const meta = {
  name: "Floor break (top-down)",
  desc: "Seen from above, a hammer splits the stone floor: a white flash, cracks race out, chips hop up and drop, a dust ring spreads and water seeps up the cracks.",
  tags: ["impact", "ground", "slam", "cracks", "rocks", "dust", "water", "topdown", "once"],
  size: [128, 64],
  origin: [64, 40],
  duration: 9 / 12,
  loop: false,
  fps: 12,
  bg: "ground",
  // 게임 돌바닥 타일(141a26·1e2738·2b364a·3c4a60·8a97a8) + 물 타일 파랑
  options: { palette: ["#141a26", "#1e2738", "#2b364a", "#3c4a60", "#8a97a8", "#d6dce6", "#ffffff"], water: ["#1a2450", "#26357a", "#6a8ee0"], seed: 7 },
};

const D = meta.duration, SY = 0.4, NCRACK = 7, NCHIP = 11;

function cracks(o) {
  const R = new Rng(o.seed), out = [];
  for (let i = 0; i < NCRACK; i++) {
    const a0 = (i / NCRACK) * TAU + R.range(-0.25, 0.25), len = R.range(26, 44), pts = [[0, 0]];
    let a = a0, x = 0, y = 0;
    for (let s = 0; s < 6; s++) {
      a += R.range(-0.45, 0.45); const l = len / 6;
      x += Math.cos(a) * l; y += Math.sin(a) * l; pts.push([x, y]);
    }
    out.push({ pts, fork: R.next() < 0.5 ? { at: R.int(2, 4), a: a0 + R.range(0.5, 0.9) * (R.next() < 0.5 ? -1 : 1), l: R.range(6, 12) } : null });
  }
  return out;
}

function chips(o) {
  const R = new Rng(o.seed + 11), out = [];
  for (let i = 0; i < NCHIP; i++) {
    const a = R.range(0, TAU), r = R.range(5, 20), r2 = r + R.range(4, 12);
    out.push({ x0: Math.cos(a) * r, y0: Math.sin(a) * r * SY, x1: Math.cos(a) * r2, y1: Math.sin(a) * r2 * SY,
      h: R.range(6, 15), t0: R.range(0, 0.05), fly: R.range(0.28, 0.4), w: R.int(2, 3), big: R.next() < 0.35 });
  }
  return out;
}

// 금이 바닥 평면 위(세로는 SY만큼 납작)를 따라 바깥으로 자람
function crackPath(c, grow) {
  const n = c.pts.length - 1, upto = grow * n, out = [];
  for (let i = 0; i <= n; i++) {
    if (i <= upto) out.push([c.pts[i][0], c.pts[i][1] * SY]);
    else { const [ax, ay] = c.pts[i - 1], [bx, by] = c.pts[i], u = upto - (i - 1);
      if (u > 0) out.push([ax + (bx - ax) * u, (ay + (by - ay) * u) * SY]); break; }
  }
  return out;
}

export function drawBack(p, t, o) {
  const C = fit(o.palette, 7), W = fit(o.water, 3);
  const grow = ease.outQuart(clamp(t / 0.12, 0, 1)), wet = clamp((t - 0.3) / 0.25, 0, 1), fade = 1 - clamp((t - D * 0.72) / (D * 0.28), 0, 1);
  if (fade <= 0) return;
  // 움푹 팬 자리
  p.ellipse(0, 0, 7, 7 * SY, C[0], 0.9 * fade);
  p.ellipse(0, 0, 4, 4 * SY, wet > 0.3 ? W[1] : C[1], 0.9 * fade);
  for (const c of cracks(o)) {
    const path = crackPath(c, grow);
    if (path.length < 2) continue;
    // 금: 어두운 틈 1px + 바로 아래 밝은 모서리, 시간이 지나면 틈에 물이 배어 파랗게
    const solid = fade > 0.5 ? 1 : fade * 2;
    p.polyline(path.map(([x, y]) => [x, y + 1]), C[3], solid);
    p.polyline(path, wet > 0 ? (u) => (u < wet ? W[1] : C[0]) : C[0], solid);
    // 가운데 가까운 쪽은 2px로 굵게
    const inner = path.slice(0, Math.max(2, Math.ceil(path.length / 2)));
    p.polyline(inner.map(([x, y]) => [x + 1, y]), wet > 0.4 ? W[0] : C[0], solid);
    if (wet > 0.5) p.polyline(path.slice(0, Math.max(2, Math.round(path.length * wet * 0.6))), W[2], 0.6 * fade);
    if (c.fork && path.length > c.fork.at) {
      const [fx, fy] = path[c.fork.at], ex = fx + Math.cos(c.fork.a) * c.fork.l, ey = fy + Math.sin(c.fork.a) * c.fork.l * SY;
      p.line(fx, fy, ex, ey, wet > 0.6 ? W[1] : C[0], fade);
    }
  }
  // 떨어진 조각의 그림자
  for (const ch of chips(o)) {
    const v = clamp((t - ch.t0) / ch.fly, 0, 1); if (v <= 0) continue;
    const x = ch.x0 + (ch.x1 - ch.x0) * v, y = ch.y0 + (ch.y1 - ch.y0) * v;
    p.rect(x - ch.w / 2, y, ch.w, 1, C[0], 0.6 * fade);
  }
}

export function draw(p, t, o) {
  const C = fit(o.palette, 7), fade = 1 - clamp((t - D * 0.72) / (D * 0.28), 0, 1);
  // 첫 장: 흰 섬광과 짧은 빛살
  if (t < 0.1) {
    const k = 1 - t / 0.1;
    p.ellipse(0, -1, 10 * k + 3, (10 * k + 3) * SY, WHITE, 1);
    for (let i = 0; i < 8; i++) { const a = (i / 8) * TAU, L = 8 + 10 * k; p.line(Math.cos(a) * 4, Math.sin(a) * 4 * SY - 1, Math.cos(a) * L, Math.sin(a) * L * SY - 1, C[5], k); }
    p.glow(0, -2, 26, C[5], 0.6 * k);
  }
  // 흙먼지 고리: 바닥을 따라 퍼지며 옅어짐
  // 흙먼지: 크기·속도가 제각각인 작은 뭉치들이 바닥을 따라 퍼지며 조금 떠오르고 옅어짐
  const R = new Rng(o.seed + 23);
  for (let i = 0; i < 9; i++) {
    const a = (i / 9) * TAU + R.range(-0.3, 0.3), sp = R.range(0.7, 1.15), sz = R.range(1.8, 3.6), d0 = R.range(0.02, 0.08);
    const u = clamp((t - d0) / 0.5, 0, 1); if (u <= 0) continue;
    const dr = 6 + 24 * sp * ease.outCubic(u), da = 0.38 * (1 - u) * (u < 0.15 ? u / 0.15 : 1);
    if (da < 0.02) continue;
    p.disc(Math.cos(a) * dr, Math.sin(a) * dr * SY - 2 - 3 * u, sz + 2 * u, C[5], da);
  }
  // 튀어 오르는 조각: 포물선, 땅에 닿으면 멈춤
  for (const ch of chips(o)) {
    const v = clamp((t - ch.t0) / ch.fly, 0, 1); if (v <= 0 || fade <= 0) continue;
    const x = ch.x0 + (ch.x1 - ch.x0) * v, y = ch.y0 + (ch.y1 - ch.y0) * v - ch.h * 4 * v * (1 - v);
    const hh = ch.big ? 3 : 2;
    p.rect(x - ch.w / 2, y - hh, ch.w, hh, C[2], fade);
    p.rect(x - ch.w / 2, y - hh, ch.w, 1, C[4], fade);
    if (v < 1) p.px(x - ch.w / 2, y - hh, C[5]);
  }
}
