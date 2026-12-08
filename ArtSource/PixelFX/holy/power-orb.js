import { fit, cycle, TAU, WHITE } from "../../core/index.js";

// Math_RPG_Test 권능 회수: 시종에게서 빠져나와 태양신에게 날아가는 황금 구슬(반복). 이동은 게임 코드가 한다.
// 원점 = 구슬 가운데. 방향이 없게 둥글게: 맥동하는 백열 핵, 금빛 테, 둘레를 도는 불티, 떨어져 나가는 반짝이.
export const meta = {
  name: "Power orb",
  desc: "A small golden orb with a white-hot heart that pulses, a thin gold rim, motes circling it and glints shed off its edge.",
  tags: ["holy", "gold", "orb", "power", "pickup", "loop"],
  size: [40, 40],
  origin: [20, 20],
  duration: 0.8,
  loop: true,
  fps: 24,
  bg: "dark",
  options: { palette: PALETTE(), seed: 5 },
};

function PALETTE() { return ["#1e1206", "#4a2c08", "#86520c", "#c48412", "#f0b424", "#ffe066", "#fff6c4"]; }

export function draw(p, t, o) {
  const C = fit(o.palette, 7), ph = t / meta.duration, beat = 0.5 + 0.5 * Math.sin(ph * TAU * 2);
  const r = 4 + beat;
  p.glow(0, 0, 14 + 3 * beat, C[4], 0.35);
  p.glow(0, 0, 6, C[6], 0.5);
  p.circle(0, 0, r, C[4]);
  p.circle(-0.6, -0.6, r - 1.2, C[5]);
  p.circle(-0.8, -0.8, r - 2.6, C[6]);
  p.px(-1, -1, WHITE);
  p.ring(0, 0, r, 1, C[3]);
  // 둘레를 도는 불티 셋 (앞은 밝게, 뒤는 어둡게)
  for (let i = 0; i < 3; i++) {
    const a = ph * TAU + (i / 3) * TAU, x = Math.cos(a) * 8, y = Math.sin(a) * 4;
    const front = Math.sin(a) > 0;
    p.px(x, y, front ? C[6] : C[3]);
    if (front) p.light(x, y, C[5], 0.3);
  }
  // 가장자리에서 떨어져 나가 흐려지는 반짝이
  cycle(t, meta.duration, 5, o.seed, 0.4, (age, L, g) => {
    const a = g.range(0, TAU), d = 5 + age * 22, u = age / L;
    p.dot(Math.cos(a) * d, Math.sin(a) * d, u < 0.4 ? C[6] : C[4], 1 - u);
  });
}
