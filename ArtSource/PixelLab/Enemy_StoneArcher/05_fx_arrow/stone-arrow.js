import { fit, hex, rand } from "../../core/index.js";

export const meta = {
  name: "Stone arrow",
  desc: "A small arrow for a 48 px stone archer: a moonlit stone head, a dark wooden shaft, pale blue-grey fletching, two thin air streaks trailing.",
  tags: ["projectile", "arrow", "small", "directional", "loop"],
  size: [26, 9],
  origin: [23, 4],
  duration: 0.25,
  loop: true,
  fps: 12,
  bg: "dark",
  options: {
    stone: ["#303b52", "#43536d", "#7c90ac", "#d2d9df"],
    wood: ["#3a2f28", "#594b40", "#7a6450"],
    fletch: ["#43536d", "#7c90ac", "#a9b7c8"],
    wind: "#7c90ac",
    seed: 2,
  },
};

// tip at (0,0), nose right
const HEAD = ["..L.", "dSSW", "..D."];
const FL = [
  ["aA...", "kkkkk", "cC..."],
  [".aA..", "kkkkk", ".cC.."],
];

export function draw(p, t, o) {
  const ST = fit(o.stone, 4), W = fit(o.wood, 3), F = fit(o.fletch, 3), wind = hex(o.wind);
  const fr = Math.round(t * meta.fps) % 3;
  // air streaks: dashes sliding back, one above, one below
  for (const [y, off] of [[-2, 0], [2, 1.5]]) {
    const x0 = -15 - ((fr + off) % 3) * 2;
    p.line(x0, y, x0 - 3, y, wind, (u) => 0.9 - u * 0.6);
  }
  p.line(-12, 0, -4, 0, W[2]);
  p.px(-10, 0, W[1]); p.px(-7, 0, W[1]);
  p.sprite(FL[fr === 1 ? 1 : 0], { a: F[1], A: F[2], c: F[0], C: F[1], k: W[0] }, -16, -1);
  p.sprite(HEAD, { L: ST[2], S: ST[2], D: ST[1], d: W[0], W: ST[3] }, -3, -1);
}
