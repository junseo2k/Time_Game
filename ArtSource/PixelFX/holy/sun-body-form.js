import { fit, clamp, ease, Rng, TAU, WHITE, sparkle, hex } from "../../core/index.js";
import { HERO_PAL, HERO_ROWS } from "../../core/hero-east.js";

// Math_RPG_Test 18:00 부활: 잿빛 재가 사방에서 모여 태양신의 몸 픽셀 자리에 하나씩 내려앉고, 발부터 머리까지
// 불씨로 달아올랐다가 원래 색으로 식어 몸이 된다. 원점 = 스프라이트 가운데(게임 플레이어 기준점과 같음).
// 마지막 장면은 실제 idle 첫 프레임과 같아서, 효과가 끝나는 순간 게임이 캐릭터를 다시 보여 주면 이어진다.
export const meta = {
  name: "Sun body form",
  desc: "Ash drifts in from all around and settles pixel by pixel into the hero's shape, which glows ember-orange from the feet up and cools into his true colors.",
  tags: ["holy", "fire", "ember", "ash", "rebirth", "form", "once"],
  size: [176, 150],
  origin: [88, 84],
  duration: 2.0,
  loop: false,
  fps: 24,
  bg: "ground",
  options: { palette: ["#3a3230", "#6e625d", "#a3958d", "#a8401c", "#e0702a", "#ffb347", "#fff2c0"], seed: 7 },
};

const GATHER = 0.25, FORM0 = 0.75, FORM1 = 1.45, COOL = 0.28, END = 1.82, MOTES = 70;

// 몸 픽셀: 위치, 실제 색, 자리 잡는 시각(발 → 머리, 약간의 흩어짐)
function body(seed) {
  const R = new Rng(seed + 11), px = [];
  let top = 64, bottom = 0;
  HERO_ROWS.forEach((row, y) => { if (/[^.]/.test(row)) { top = Math.min(top, y); bottom = Math.max(bottom, y); } });
  HERO_ROWS.forEach((row, y) => {
    for (let x = 0; x < row.length; x++) {
      const k = row[x];
      if (k === ".") continue;
      const up = (bottom - y) / Math.max(1, bottom - top);
      px.push({ x: x - 32, y: y - 32, c: hex(HERO_PAL[k]), at: FORM0 + (FORM1 - FORM0) * up + R.range(-0.06, 0.06) });
    }
  });
  return px;
}

function motes(seed, targets) {
  const R = new Rng(seed), out = [];
  for (let i = 0; i < MOTES; i++) {
    const tg = targets[Math.floor(R.next() * targets.length)];
    const a = R.range(0, TAU);
    out.push({ tx: tg.x, ty: tg.y, a, r: R.range(40, 72), d: R.range(0, GATHER + 0.25),
      arrive: Math.max(tg.at - 0.02, R.range(0.55, 0.8)), spin: R.range(0.9, 1.8) * (R.next() < 0.5 ? -1 : 1), len: R.range(0.03, 0.06) });
  }
  return out;
}

function motePos(m, v) {
  const k = ease.inQuad(v), r = m.r * (1 - k), a = m.a + m.spin * (1 - k);
  return [m.tx + Math.cos(a) * r, m.ty + Math.sin(a) * r * 0.62];
}

let cache = null;
function prep(seed) {
  if (cache && cache.seed === seed) return cache;
  const px = body(seed);
  return (cache = { seed, px, ms: motes(seed, px) });
}

export function drawBack(p, t, o) {
  const C = fit(o.palette, 7);
  const k = clamp(t / FORM0, 0, 1) * (1 - clamp((t - FORM1) / 0.5, 0, 1));
  if (k > 0) p.glow(0, 26, 12 + 12 * k, C[4], 0.14 * k);
}

export function draw(p, t, o) {
  if (t >= END) return;
  const C = fit(o.palette, 7), ramp = [C[1], C[2], C[3], C[4], C[5]];
  const { px, ms } = prep(o.seed);

  // 1. 모여드는 재
  for (const m of ms) {
    const v = clamp((t - m.d) / (m.arrive - m.d), 0, 1);
    if (v <= 0 || v >= 1) continue;
    const [hx, hy] = motePos(m, v), [tx, ty] = motePos(m, Math.max(0, v - m.len));
    const heat = Math.pow(v, 1.7), h = Math.min(4, Math.floor(heat * 5));
    p.line(tx, ty, hx, hy, (u) => (u < 0.5 ? ramp[Math.max(0, h - 2)] : ramp[h]), v < 0.15 ? v / 0.15 : 1);
    p.px(hx, hy, heat > 0.85 ? C[6] : ramp[h]);
    if (heat > 0.4) p.light(hx, hy, C[4], 0.2 * heat);
  }

  // 2. 몸 픽셀: 자리 잡는 순간 백열 → 불씨 → 원래 색
  let hot = 0;
  for (const q of px) {
    const age = t - q.at;
    if (age < 0) continue;
    if (age < COOL) {
      const u = age / COOL;
      p.px(q.x, q.y, u < 0.15 ? C[6] : u < 0.45 ? C[5] : u < 0.75 ? C[4] : C[3]);
      hot++;
    } else p.px(q.x, q.y, q.c);
  }
  if (hot > 0) p.glow(0, 0, 16, C[4], Math.min(0.35, hot / 400));

  // 3. 다 식는 순간 가슴에서 작은 번쩍임과 피어오르는 불티
  const f = t - (FORM1 + COOL * 0.6);
  if (f >= 0 && f < 0.22) sparkle(p, 2, -4, 2 + 6 * (1 - f / 0.22), C[6], C[5], 1);
  if (f > 0) {
    const R = new Rng(o.seed + 31);
    for (let i = 0; i < 12; i++) {
      const sx = R.range(-8, 8), sy = R.range(-10, 14), vx = R.range(-8, 8), vy = R.range(-36, -18), life = R.range(0.25, 0.4);
      const age = f - R.range(0, 0.06);
      if (age < 0 || age > life) continue;
      const u = age / life;
      p.dot(sx + vx * age, sy + vy * age, u < 0.3 ? C[6] : u < 0.6 ? C[5] : C[4], 1 - ease.inQuad(u));
    }
  }
}
