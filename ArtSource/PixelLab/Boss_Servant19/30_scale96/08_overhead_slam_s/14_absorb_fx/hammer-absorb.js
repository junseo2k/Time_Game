import { fit, clamp, ease, Rng, WHITE, TAU } from "../../core/index.js";

// 19시 시종(Math_RPG_Test) 물 흡수: 내려찍은 망치 머리 밑 물웅덩이가 줄어들며 물줄기가 머리로 빨려 든다.
// 원점 = 망치 머리가 닿은 바닥 가운데. 머리 가운데는 (0, -7). 7장 12fps(흡수 클립 a1~a7과 같은 길이).
export const meta = {
  name: "Hammer absorb",
  desc: "A puddle round a hammer head shrinks as streams of water leap from its rim, arc in and vanish into the head, which glows cold and winks white.",
  tags: ["water", "absorb", "drain", "pull", "boss", "hammer", "once"],
  size: [96, 48],
  origin: [48, 34],
  duration: 7 / 12,
  loop: false,
  fps: 12,
  bg: "ground",
  // 게임 물 타일(141a26·1a2450·26357a)에서 밝게 이어지는 파랑, 청록 없음
  options: { palette: ["#141a26", "#1a2450", "#26357a", "#3a54a8", "#6a8ee0", "#b8d0ff", "#ffffff"], seed: 3 },
};

const D = meta.duration, SY = 0.3, R0 = 34, HEAD = [0, -7], N = 12;

const puddleR = (t) => R0 * (1 - ease.inQuad(clamp(t / (D * 0.86), 0, 1)));

function drops(o) {
  const R = new Rng(o.seed), out = [];
  for (let i = 0; i < N; i++) {
    const a = (i / N) * TAU + R.range(-0.18, 0.18);
    out.push({ a, r: R.range(0.8, 1.0), d: R.range(0, 0.22), len: R.range(0.3, 0.45), lift: R.range(10, 16) });
  }
  return out;
}

// 물방울 하나의 경로: 웅덩이 가장자리 → 위로 휘며 망치 머리
function at(dp, v, t) {
  const r0 = Math.max(puddleR(dp.d), 6) * dp.r;
  const sx = Math.cos(dp.a) * r0, sy = Math.sin(dp.a) * r0 * SY;
  const k = ease.inQuad(v);
  return [sx + (HEAD[0] - sx) * k, sy + (HEAD[1] - sy) * k - Math.sin(Math.PI * v) * dp.lift];
}

export function drawBack(p, t, o) {
  const C = fit(o.palette, 7), rx = puddleR(t);
  if (rx < 1) return;
  const ry = rx * SY;
  // 진짜 반투명 물: 바깥 C2, 안쪽(위 왼쪽 빛) C3 한 단계 — 체크무늬 없이
  for (let y = Math.floor(-ry); y <= ry; y++)
    for (let x = Math.floor(-rx); x <= rx; x++) {
      const e = (x / rx) ** 2 + (y / ry) ** 2;
      if (e > 1) continue;
      const lit = ((x + rx * 0.25) / rx) ** 2 + ((y + ry * 0.3) / ry) ** 2 < 0.35;
      p.blend(x, y, lit ? C[3] : C[2], lit ? 0.75 : 0.6);
    }
  // 가장자리 1px 테: 위(먼 쪽)는 밝게, 아래(가까운 쪽)는 어둡게
  for (let g = 0; g < TAU; g += 1 / Math.max(rx, 4)) {
    const x = Math.cos(g) * rx, y = Math.sin(g) * ry;
    p.px(x, y, Math.sin(g) < 0 ? C[4] : C[1]);
  }
}

export function draw(p, t, o) {
  const C = fit(o.palette, 7);
  for (const dp of drops(o)) {
    const v = clamp((t - dp.d) / (D * 0.75 - dp.d), 0, 1);
    if (v <= 0 || v >= 1) continue;
    const [hx, hy] = at(dp, v, t), [tx, ty] = at(dp, Math.max(0, v - dp.len), t);
    p.line(tx, ty, hx, hy, (u) => (u < 0.4 ? C[3] : u < 0.8 ? C[4] : C[5]));
    p.px(hx, hy, WHITE);
    p.light(hx, hy, C[5], 0.25);
  }
  // 망치 머리가 물을 받아 차가운 빛으로 차오르다 끝에 한 번 반짝
  const fill = clamp(t / (D * 0.75), 0, 1) * (1 - clamp((t - D * 0.8) / (D * 0.2), 0, 1));
  if (fill > 0) p.glow(HEAD[0], HEAD[1], 6 + 8 * fill, C[4], 0.18 + 0.3 * fill);
  const end = t - D * 0.72;
  if (end > 0 && end < 0.1) {
    const k = 1 - end / 0.1, arm = Math.round(2 + 4 * k);
    p.px(HEAD[0], HEAD[1], WHITE);
    for (let i = 1; i <= arm; i++) {
      const c = i <= arm / 2 ? C[6] : C[5];
      p.px(HEAD[0] + i, HEAD[1], c); p.px(HEAD[0] - i, HEAD[1], c);
      p.px(HEAD[0], HEAD[1] + i, c); p.px(HEAD[0], HEAD[1] - i, c);
    }
    p.glow(HEAD[0], HEAD[1], 14, C[5], 0.5 * k);
  }
}
