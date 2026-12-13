import { fit, seg, ease, WHITE } from "../../core/index.js";
import { WATER, bead } from "./_lib.js";

export const meta = {
  name: "Bucket sprinkle",
  desc: "Holy water flung from a bucket: a fan of water arcs forward and down onto a target, beads scatter, a soft blue shimmer rises where it lands.",
  tags: ["water", "heal", "sprinkle", "throw", "directional", "once"],
  size: [56, 36],
  origin: [6, 22],
  duration: 0.84,
  loop: false,
  fps: 12,
  bg: "dark",
  options: { palette: WATER, reach: 34, seed: 4 },
};

// a seeded drop list: angle spread, speed, size, delay
function drops(seed) {
  const out = [];
  let s = seed * 9301 + 49297;
  const r = () => ((s = (s * 9301 + 49297) % 233280) / 233280);
  for (let i = 0; i < 22; i++) out.push({ k: r(), sp: 0.75 + r() * 0.45, sz: r() < 0.3 ? 2 : 1, d: r() * 0.12, dy: (r() - 0.5) * 6 });
  return out;
}

export function draw(p, t, o) {
  const C = fit(o.palette, 8), R = o.reach, G = 150;
  // the main sheet of water: a fat arc for the first frames, thinning as it leaves
  const sheet = 1 - seg(t, 0.08, 0.34);
  if (sheet > 0) {
    const head = ease.outQuad(seg(t, 0, 0.25)) * R * 0.8, tail = ease.inQuad(seg(t, 0.1, 0.34)) * R * 0.8;
    for (let x = tail; x <= head; x += 0.5) {
      const u = x / R, y = -8 * Math.sin(u * Math.PI * 0.9) + u * u * 14, w = 1 + 2 * Math.sin(Math.min(1, (x - tail) / Math.max(1, head - tail)) * Math.PI);
      p.line(x, y - w * 0.6, x, y + w * 0.6, (v) => (v < 0.3 ? C[6] : v < 0.7 ? C[4] : C[3]));
      if (x === tail) continue;
    }
    if (t < 0.17) p.px(head, -8 * Math.sin((head / R) * Math.PI * 0.9) + (head / R) ** 2 * 14 - 1, WHITE);
  }
  // beads flung out of the sheet, falling onto the target zone
  // the sheet tears into beads along its length; they fall onto the target and splash
  const arcY = (x) => { const u = x / R; return -8 * Math.sin(u * Math.PI * 0.9) + u * u * 14; };
  for (const d of drops(o.seed)) {
    const tb = 0.16 + d.d * 1.2 + d.k * 0.05, tt = t - tb;
    if (tt <= 0) continue;
    const x0 = R * (0.35 + d.k * 0.55), y0 = arcY(x0) + (d.dy > 0 ? 1 : -1);
    const vx = 14 + d.sp * 18, vy = -14 + d.k * 26, G2 = 340, ground = 9 + d.dy * 0.6;
    const x = x0 + vx * tt, y = y0 + vy * tt + 0.5 * G2 * tt * tt;
    if (y >= ground) {
      const tl = (-vy + Math.sqrt(vy * vy + 2 * G2 * (ground - y0))) / G2, since = tt - tl, xl = x0 + vx * tl;
      if (since < 0.16) { const a = 1 - since / 0.16; p.dot(xl - 1, ground - 1, C[5], a); p.dot(xl + 1, ground - 1, C[5], a); if (d.sz > 1) p.dot(xl, ground - 2, C[6], a); }
      continue;
    }
    bead(p, x, y, vx, vy + G2 * tt, d.sz, C);
  }
  // where it lands: a soft blue shimmer rising (the healing)
  const sh = seg(t, 0.3, 0.8);
  if (sh > 0 && sh < 1) {
    const cx = R * 1.05, a = Math.sin(sh * Math.PI);
    for (let i = 0; i < 4; i++) {
      const px = cx - 6 + i * 4 + (i % 2), py = 6 - sh * (10 + i * 2);
      if (py > -12) p.dot(px, py, i % 2 ? C[6] : WHITE, a);
    }
  }
}
