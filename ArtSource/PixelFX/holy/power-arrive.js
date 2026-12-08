import { fit, clamp, ease, Rng, TAU, WHITE, sparkle } from "../../core/index.js";

// Math_RPG_Test 권능 회수 도착: 구슬이 태양신에게 닿는 순간 작은 금빛 기둥이 솟고, 바닥 고리가 퍼지며,
// 반짝이가 남았다 사라진다. 원점 = 태양신 발밑. 작게(레벨업보다 짧고 낮게).
export const meta = {
  name: "Power arrive",
  desc: "A short golden column of light shoots up round the hero's feet, a ring spreads across the floor, glints hang and fade.",
  tags: ["holy", "gold", "pillar", "power", "absorb", "once"],
  size: [80, 88],
  origin: [40, 70],
  duration: 0.8,
  loop: false,
  fps: 24,
  bg: "ground",
  options: { palette: ["#1e1206", "#4a2c08", "#86520c", "#c48412", "#f0b424", "#ffe066", "#fff6c4"], seed: 9 },
};

const H = 46, SY = 0.4;

export function drawBack(p, t, o) {
  const C = fit(o.palette, 7);
  // 바닥 고리의 먼 쪽 절반
  ringHalf(p, t, C, (g) => Math.sin(g) < 0);
}

function ringHalf(p, t, C, keep) {
  const u = clamp(t / 0.55, 0, 1);
  if (u <= 0 || u >= 1) return;
  const r = 6 + 22 * ease.outQuart(u), a = 1 - u;
  for (let g = 0; g < TAU; g += 1 / r) {
    if (!keep(g)) continue;
    p.dot(Math.cos(g) * r, Math.sin(g) * r * SY, u < 0.3 ? C[6] : C[5], a);
  }
  p.glow(0, 0, r, C[4], 0.12 * a);
}

export function draw(p, t, o) {
  const C = fit(o.palette, 7);
  ringHalf(p, t, C, (g) => Math.sin(g) >= 0);
  // 기둥: 빠르게 솟고(0~0.12) 가늘어지며 사라짐(~0.6)
  const up = ease.outExpo(clamp(t / 0.12, 0, 1)), fade = 1 - clamp((t - 0.15) / 0.45, 0, 1);
  if (fade > 0 && up > 0) {
    // 흐려지지 않고 가늘어지며 아래부터 걷힌다 (체크무늬 없이 단색 단계)
    const h = H * up, w = Math.round(4 * fade), lift = h * (1 - fade) * 0.6;
    for (let x = -w; x <= w; x++) {
      const edge = w ? Math.abs(x) / (w + 0.5) : 0;
      const c = edge < 0.3 ? (t < 0.08 ? WHITE : fade > 0.4 ? C[6] : C[5]) : edge < 0.7 ? C[5] : C[4];
      p.line(x, -lift, x, -h * (1 - edge * 0.35), c);
    }
    p.glowLine?.(0, 0, 0, -h, 8, C[5], 0.35 * fade);
    p.glow(0, -h * 0.5, 16, C[5], 0.3 * fade);
  }
  // 닿는 순간 가슴 높이에서 번쩍
  if (t < 0.18) sparkle(p, 0, -14, 3 + 6 * (1 - t / 0.18), C[6], C[5], 1);
  // 남는 반짝이
  const R = new Rng(o.seed);
  for (let i = 0; i < 9; i++) {
    const x = R.range(-12, 12), y = R.range(-40, -4), d = R.range(0.12, 0.45), life = R.range(0.3, 0.5);
    const age = t - d;
    if (age < 0 || age > life) continue;
    const u = age / life, arm = u < 0.5 ? 2 : 1;
    sparkle(p, x, y - age * 8, arm, u < 0.3 ? C[6] : C[5], C[4], 1 - u);
  }
}
