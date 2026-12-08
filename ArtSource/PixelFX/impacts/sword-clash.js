import { Particles, Lights, P, Rng, fit, clamp, ease, TAU, WHITE } from "../../core/index.js";
import { star } from "./_lib.js";

// Math_RPG_Test 전투 진입: 칼 두 자루가 양쪽에서 휘둘러 들어와 X로 맞부딪친다. 번쩍임 + 불꽃, 잠깐 버티다 흐려진다.
// 원점 = 맞닿는 점. 화면 가운데 로고처럼 쓰므로 바닥이 없다.
export const meta = {
  name: "Sword clash",
  desc: "Two swords swing in from either side and cross in an X: a white star flashes where they meet, gold sparks spray out, the blades shiver against each other, then fade.",
  tags: ["impact", "clash", "sword", "battle", "intro", "metal", "sparks", "one-shot"],
  size: [96, 72],
  origin: [48, 34],
  duration: 1,
  loop: false,
  fps: 12,
  bg: "dark",
  options: {
    palette: ["#2a1a08", "#6a4410", "#b07a1a", "#e8b030", "#ffe066", "#fff6c4", "#ffffff"],
    steel: ["#2b3140", "#56607a", "#9aa6bf", "#dfe6f2"],
    seed: 7,
  },
};

const HIT = 0.16;

// 한 자루: 손잡이 끝(px,py)에서 각도 a로 뻗는다. 칼날 30, 가드 9, 손잡이 7
function sword(p, px, py, a, S, C, alpha) {
  const ca = Math.cos(a), sa = Math.sin(a), nx = -sa, ny = ca;
  const at = (d, s = 0) => [px + ca * d + nx * s, py + sa * d + ny * s];
  // 손잡이·끝 구슬
  const [g0x, g0y] = at(0), [g1x, g1y] = at(7);
  p.beam(g0x, g0y, g1x, g1y, 2, "#5a3416", alpha);
  p.circle(g0x, g0y, 1.4, C[3], alpha);
  // 가드
  const [ax, ay] = at(8, -5), [bx, by] = at(8, 5);
  p.beam(ax, ay, bx, by, 2.2, C[2], alpha);
  p.line(ax, ay, bx, by, C[4], alpha);
  // 칼날: 어두운 테두리 → 몸 → 밝은 등줄
  const [s0x, s0y] = at(9), [s1x, s1y] = at(36);
  p.beam(s0x, s0y, s1x, s1y, 4, S[0], alpha);
  p.beam(s0x, s0y, at(34)[0], at(34)[1], 2.6, S[2], alpha);
  const [h0x, h0y] = at(10, -0.6), [h1x, h1y] = at(33, -0.6);
  p.line(h0x, h0y, h1x, h1y, S[3], alpha);
  // 칼끝
  const [tx, ty] = at(39);
  p.tri(at(35, -1.6)[0], at(35, -1.6)[1], at(35, 1.6)[0], at(35, 1.6)[1], tx, ty, S[1], alpha);
}

export function create(o) {
  const C = fit(o.palette, 7), S = fit(o.steel, 4), R = new Rng(o.seed);
  const ps = new Particles({ rng: R, ground: () => 34, sparks: [C[4], C[4], C[3], C[2]] });
  const lights = new Lights();
  const sp = [];
  for (let i = 0; i < 8; i++) sp.push({ a: (i * Math.PI) / 4, len: i % 2 ? 5 : 13, w: i % 2 ? 1 : 2 });
  let t = 0, burst = false;

  return {
    update(dt) {
      t += dt;
      if (!burst && t >= HIT) {
        burst = true;
        lights.add(0, 0, 40, C[4], 0.6, 0.35);
        lights.add(0, 0, 16, WHITE, 0.8, 0.1);
        for (let i = 0; i < 18; i++) {
          const s = i % 2 ? 1 : -1, a = -Math.PI / 2 + s * R.range(0.25, 1.4), v = R.range(70, 160);
          ps.spawn(P.SPARK, s * R.range(0, 2), 0, Math.cos(a) * v, Math.sin(a) * v, R.range(0.3, 0.6), WHITE, 1, 0);
        }
        for (let i = 0; i < 2; i++)
          ps.spawn(P.STAR, R.range(-10, 10), R.range(-10, 4), 0, -2, R.range(0.2, 0.3), WHITE, 2, R.range(0.05, 0.15));
      }
      ps.update(dt);
      lights.update(dt);
    },
    draw(p) {
      // 들어오기(빠르게) → 맞댐 → 떨림 → 흐려짐
      const u = ease.outQuart(clamp(t / HIT, 0, 1));
      const shiver = t >= HIT && t < HIT + 0.3 ? (Math.floor((t - HIT) * 24) % 2 ? 1 : -1) : 0;
      const push = t >= HIT ? 1.5 * Math.exp(-(t - HIT) / 0.08) : 0;
      const fade = t < 0.72 ? 1 : clamp(1 - (t - 0.72) / 0.24, 0, 1);
      if (fade > 0) {
        // 왼쪽 칼: 손잡이 왼쪽 아래, 칼끝 오른쪽 위. 뒤로 젖힌 자세에서 내려와 원점에서 맞닿는다(오른쪽은 거울)
        const A = 0.9, D = 24, lift = (1 - u) * 1.3;
        const hx = -D * Math.cos(A) - (1 - u) * 10 - push + shiver * 0.5, hy = D * Math.sin(A) + (1 - u) * 2;
        sword(p, hx, hy, -A - lift, S, C, fade);
        sword(p, -hx, hy, Math.PI + A + lift, S, C, fade);
      }
      ps.draw(p);
      const k = t - HIT;
      if (k >= 0 && k < 0.09) star(p, 0, 0, sp, k < 0.045 ? 1 : 1.3, k < 0.045 ? 1 : 0.5, [C[4], WHITE, WHITE, WHITE], 1, 2.4);
      const pop = k >= 0 ? Math.exp(-k / 0.06) : 0;
      if (pop > 0.02) {
        p.glow(0, 0, 24, C[4], 0.5 * pop);
        p.glow(0, 0, 8, WHITE, 0.5 * pop);
      }
      lights.draw(p);
    },
  };
}
