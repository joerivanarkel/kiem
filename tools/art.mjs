// Draws every plant (kind, stage, condition) as SVG. Run: node tools/art.mjs
// The ground is at y 0; a drawing may use x -46 to 46 and y -112 to 0.
// Stages: 0 seed (the same for all), 1 sprout, 5 young, 9 bud, 12 bloom, 16 tree, 19 grand old tree.
import fs from 'node:fs';
const out = new URL('../src/Kiem.UI/wwwroot/plants/', import.meta.url);

let W = false; // drawing a wilted one
const R = (n, f) => Array.from({ length: n }, (_, i) => f(i)).join('');
const rgb = c => [1, 3, 5].map(i => parseInt(c.slice(i, i + 2), 16));
const mix = (a, b, t) => '#' + rgb(a).map((v, i) => Math.round(v + (rgb(b)[i] - v) * t).toString(16).padStart(2, '0')).join('');
/** Wilted plants lose their colour. */
const C = c => W ? mix(c, '#93855a', .72) : c;
/** A value that changes along the stages, through the given [stage, value] points. */
const along = (i, ...pts) => { const n = pts.findIndex(p => p[0] >= i); if (n < 0) return pts.at(-1)[1]; if (!n) return pts[0][1]; const [a, b] = [pts[n - 1], pts[n]]; return a[1] + (b[1] - a[1]) * (i - a[0]) / (b[0] - a[0]); };
const n1 = v => +v.toFixed(1);

const at = (x, y, art, r = 0, z = 1) => `<g transform="translate(${n1(x)} ${n1(y)})${r ? ` rotate(${n1(r)})` : ''}${z != 1 ? ` scale(${+z.toFixed(2)})` : ''}">${art}</g>`;
const fill = (d, c) => `<path d="${d}" fill="${C(c)}"/>`;
const line = (d, c, w = 2.6, more = '') => `<path d="${d}" fill="none" stroke="${C(c)}" stroke-width="${n1(w)}" stroke-linecap="round" stroke-linejoin="round"${more}/>`;
const dot = (x, y, r, c) => `<circle cx="${n1(x)}" cy="${n1(y)}" r="${n1(r)}" fill="${C(c)}"/>`;
const oval = (x, y, rx, ry, c, r = 0) => `<ellipse cx="${n1(x)}" cy="${n1(y)}" rx="${n1(rx)}" ry="${n1(ry)}" fill="${C(c)}"${r ? ` transform="rotate(${n1(r)} ${n1(x)} ${n1(y)})"` : ''}/>`;
/** A petal at distance y from the heart of a flower, turned around that heart. */
const petal = (y, rx, ry, c, a) => `<ellipse cy="${n1(y)}" rx="${n1(rx)}" ry="${n1(ry)}" fill="${C(c)}" transform="rotate(${n1(a)})"/>`;
const G = '#4fa548', D = '#2f7d3b', BARK = '#8a5a3a', DARK = '#6d432a', INK = '#33202b', GOLD = '#ffc52e';

const soil = `<path d="M-17 1Q0-10 17 1Z" fill="#6b432c"/>`;
const lawn = z => fill(`M${-36 * z} 1Q0-9 ${36 * z} 1Z`, '#5aa84f');
const leaf = (x, y, l, a, c = G, d = D) => at(x, y, fill(`M0 0C${n1(l * .2)} ${n1(-l * .36)} ${n1(l * .75)} ${n1(-l * .32)} ${n1(l)} 0C${n1(l * .72)} ${n1(l * .26)} ${n1(l * .25)} ${n1(l * .26)} 0 0Z`, c) + fill(`M0 0Q${n1(l * .5)} ${n1(-l * .05)} ${n1(l)} 0C${n1(l * .72)} ${n1(l * .26)} ${n1(l * .25)} ${n1(l * .26)} 0 0Z`, d), a);
/** Awake and smiling, or asleep when wilted. */
const face = (x, y, z = 1) => at(x, y, W ? line('M-6 0Q-4 1.8-2 0M2 0Q4 1.8 6 0M-2 5Q0 3.6 2 5', INK, 1.6) : dot(-4, 0, 1.7, INK) + dot(4, 0, 1.7, INK) + line('M-2.6 3Q0 6 2.6 3', INK, 1.6) + `<g opacity=".6">${dot(-7.4, 3, 1.7, '#ff7a8a')}${dot(7.4, 3, 1.7, '#ff7a8a')}</g>`, 0, z);
const spark = (x, y, z = 1) => W ? '' : at(x, y, fill('M0-5Q.8-.8 5 0Q.8 .8 0 5Q-.8 .8-5 0Q-.8-.8 0-5Z', '#ffd95e'), 0, z);
const door = (x, y, z = 1, c = '#d9572f') => at(x, y, `<path d="M-6 0V-9A6 6 0 0 1 6-9V0Z" fill="${C(c)}" stroke="#4a2c1b" stroke-width="1.6"/>` + dot(3, -6, 1.1, '#ffd45e'), 0, z);
const pane = (x, y, r = 4) => `<circle cx="${x}" cy="${y}" r="${r}" fill="${W ? '#54443a' : '#ffe27a'}" stroke="#4a2c1b" stroke-width="1.5"/><path d="M${x - r} ${y}H${x + r}M${x} ${y - r}V${y + r}" stroke="#4a2c1b" stroke-width="1"/>`;
const bird = (x, y, c, flip = 1) => W ? '' : `<g transform="translate(${x} ${y}) scale(${flip} 1)">${fill('M-6-3L-11-6L-9 0Z', c)}${oval(0, -3, 7, 5.4, c)}${dot(5, -8, 4.2, c)}${fill('M8.6-9L13-7.6L8.6-6.4Z', '#ff9d3c')}${dot(6, -9, 1, INK)}<path d="M-3-4Q0 1 4-4Z" fill="#fff" opacity=".5"/></g>`;
const ladybird = (x, y) => W ? '' : at(x, y, dot(5, -2.6, 2.2, INK) + fill('M-5 0A5 5 0 0 1 5 0Z', '#ee3348') + dot(-1.8, -2, 1, INK) + dot(1.8, -2.6, 1, INK));
const butterfly = (x, y, c, a = 0) => W ? '' : at(x, y, oval(-4, -3, 4.4, 3.6, c, 35) + oval(4, -3, 4.4, 3.6, c, -35) + dot(-3, 2.6, 2.6, c) + dot(3, 2.6, 2.6, c) + line('M0-5V5M0-5L-2-8M0-5L2-8', INK, 1.3), a);
const bee = (x, y, flip = 1) => W ? '' : `<g transform="translate(${x} ${y}) scale(${flip} 1)"><ellipse cx="-1" cy="-4" rx="2.6" ry="3.6" fill="#dff1ff"/>${oval(0, 0, 5, 3.4, GOLD)}${line('M-1.5-2.8V2.8M1.5-2.8V2.8', INK, 1.4)}</g>`;
/** Petals and leaves that have dropped. */
const fallen = (c, ...xs) => W ? xs.map((x, i) => oval(x, -1.5 - i % 2, 4, 1.8, c, i * 37 - 30)).join('') : '';

/** Drooping stem or straight one; returns the drawing and where its tip is. */
const stem = (h, c, w, bend = 20, low = .7) => W ? { art: line(`M0 0Q-3 ${n1(-h * 1.15)} ${bend} ${n1(-h * low)}`, c, w), x: bend, y: -h * low } : { art: line(`M0 0Q3 ${n1(-h / 2)} 0 ${n1(-h)}`, c, w), x: 0, y: -h };

const PLANTS = {
  // Unrolls, spreads out, and ends up as a palm with company.
  fern(i) {
    const curl = (h, a) => at(0, 0, line(`M0 0Q-2 ${-h * .6} 0 ${-h}c1-8 11-7 10 0c-1 5-7 4-6.5-.5`, i % 2 ? G : D, 3.2), W ? a * 2.4 + 10 : a);
    if (i < 5) return [[0], [-14, 13], [-22, 2, 24], [-30, -8, 13, 32]][i - 1].map((a, n) => curl([9, 12, 17, 23][i - 1] * (n % 2 ? .8 : 1), a)).join('');
    const fronds = (n, L) => R(n, k => {
      const a = (k / (n - 1) - .5) * (W ? 2.4 : 2.1), ex = Math.sin(a) * L, ey = -Math.cos(a) * L * (W ? .55 : 1) + Math.abs(a) * (W ? 22 : 8), cx = ex * .25, cy = -L * .75 * (W ? .8 : 1);
      let d = `M0 0Q${n1(cx)} ${n1(cy)} ${n1(ex)} ${n1(ey)}`;
      for (let t = .2; t < 1; t += .1) {
        const u = 1 - t, x = 2 * u * t * cx + t * t * ex, y = 2 * u * t * cy + t * t * ey, q = 9 * Math.sin(Math.PI * Math.min(1, t * .8 + .18)), tx = 2 * u * cx + 2 * t * (ex - cx), ty = 2 * u * cy + 2 * t * (ey - cy), m = Math.hypot(tx, ty), [vx, vy] = [tx / m, ty / m];
        d += `M${n1(x - vy * q + vx * 4)} ${n1(y + vx * q + vy * 4)}L${n1(x)} ${n1(y)}L${n1(x + vy * q + vx * 4)} ${n1(y - vx * q + vy * 4)}`;
      }
      return line(d, k % 2 ? D : G, 3);
    });
    if (i < 16) return at(0, 0, fronds([3, 3, 4, 5, 5, 6, 7, 7, 8, 9, 9][i - 5], along(i, [5, 34], [11, 62], [15, 78])), 0, .78) + (i > 11 && !W ? [[-30, -70], [26, -84], [36, -48], [-8, -96], [-40, -40]].slice(0, i - 10).map(([x, y]) => `<circle cx="${x}" cy="${y}" r="5" fill="#ffe27a" opacity=".45"/>` + dot(x, y, 2, '#fff3b0')).join('') : '');
    const y = -[40, 48, 56, 64][i - 16], x = W ? 7 : -9;
    return fill(`M-7 0Q${x - 4} ${y / 2} ${x - 1} ${y}H${x + 6}Q${x + 5} ${y / 2} 8 0Z`, BARK) + R(5, k => line(`M${n1(-6 + x * (k + 1) / 9)} ${n1(y * (k + .7) / 5.5)}q5 3 11 0`, DARK, 2)) + at(x + 2, y, fronds(8, 60), 0, [.5, .54, .58, .6][i - 16])
      + [[-5, 5], [8, 6], [2, 11]].slice(0, i - 15).map(([a, b]) => dot(x + a, y + b, 6, DARK) + face(x + a, y + b - 1, .55)).join('') + (i > 17 ? bird(26, -1, '#ff5a3c', -1) : '') + (i > 18 ? door(0, 1, .85) + bird(-30, -1, '#4b86f5') : '') + lawn(.8);
  },
  // Spikes that hum with bees; later purple spires with a hive.
  lavender(i) {
    const blade = (l, a) => at(0, 0, line(`M0 0Q1 ${-l / 2} 0 ${-l}`, a % 2 ? '#6f9f78' : '#8cbb8e', 2.6), W ? a * 2 : a);
    if (i < 5) return R(i + 2, k => blade([13, 17, 21, 26][i - 1] * (1 - (k % 2) * .25), (k - (i + 1) / 2) * 15));
    if (i < 16) {
      const h = along(i, [5, 36], [11, 66], [15, 84]), n = i < 9 ? 3 : i < 13 ? 5 : 7;
      return R(n, k => { const m = k - (n - 1) / 2, a = m * (W ? (n > 5 ? 12 : 16) : n > 5 ? 9 : 12), l = h * (1 - Math.abs(m) * .08), c = i < 9 ? 0 : i - 7; return at(0, 0, line(`M0 0V${n1(-l)}`, '#6f9f78', 2.2) + R(Math.min(c, 7), j => oval(-1.8, n1(-l + j * 5), 2.8 + Math.min(j, 3) * .5, 3.2, i < 12 ? '#9a86c9' : '#8a63d2', -25) + oval(1.8, n1(-l + j * 5 - 2), 2.8 + Math.min(j, 3) * .5, 3.2, i < 12 ? '#7fae7c' : '#b39af0', 25)), a); }) + R(7, k => blade(16 + k % 2 * 6, (k - 3) * 22)) + (i > 12 ? bee(-34, -88) : '') + (i > 14 ? bee(37, -80, -1) : '');
    }
    const spire = (x, h, w, a, b) => fill(`M${x} ${-h}C${x + w * .5} ${-h * .8} ${x + w} ${-h * .45} ${x + w * .7} -14Q${x} -6 ${x - w * .7} -14C${x - w} ${-h * .45} ${x - w * .5} ${-h * .8} ${x} ${-h}Z`, a) + R(4, k => line(`M${x - w * .35 + (k % 2) * w * .5} ${n1(-h * (.3 + k * .14))}q3 4 6 0`, b, 2.2));
    const h = [70, 82, 94, 108][i - 16], lean = W ? 8 : 0;
    return at(0, 0, line('M0 0V-18', DARK, 7) + (i > 16 ? line('M-24 0V-14', DARK, 4) + spire(-24, h * .62, 11, '#9d7fe0', '#6a48b5') : '') + (i > 17 ? line('M25 0V-14', DARK, 4) + spire(25, h * .72, 12, '#7b55c7', '#b39af0') : '') + spire(0, h, 18, '#8a63d2', '#c3adf5'), lean)
      + (i > 18 ? at(14, -46, line('M0-4V0', DARK, 1.6) + oval(0, 3, 5, 3.4, GOLD) + oval(0, 7.5, 7, 4, '#f0a92b') + oval(0, 12, 5.5, 3.4, GOLD) + dot(0, 8, 1.8, INK)) + bee(36, -88, -1) + bee(-36, -76) + bee(28, -28) : i > 17 ? bee(-30, -72) : '') + lawn(.95);
  },
  // Broad blades around a cup, more colours every time, and finally a tulip to live in.
  tulip(i) {
    const blade = (h, w, a, c) => at(0, 0, fill(`M${-w * .5} 0C${-w * 1.3} ${n1(-h * .5)} ${-w * .3} ${n1(-h * .85)} 0 ${-h}C${w * .5} ${n1(-h * .8)} ${w * 1.2} ${n1(-h * .4)} ${w * .5} 0Z`, c), a);
    if (i < 5) return blade([10, 17, 25, 32][i - 1], 7, W ? 38 : 4, D) + (i > 2 ? blade([0, 0, 15, 24][i - 1], 7, W ? -44 : -16, G) : '');
    const cup = (z, a, b, open = 1) => `<g transform="scale(${n1(z * open * 10) / 10} ${n1(z * 10) / 10})">${fill('M-13-24Q-4-17 0-28Q4-17 13-24Q17 1 0 3Q-17 1-13-24Z', b)}${fill('M0-27Q11-12 0 3Q-11-12 0-27Z', a)}</g>`;
    if (i < 16) {
      const h = along(i, [5, 34], [8, 44], [11, 62], [15, 80]), s = stem(h, D, 3.6, 17, .62), z = along(i, [8, .3], [11, .7], [13, 1]);
      const side = (x, y, a, b, q) => line(`M0 0Q${x * .2} ${y * .7} ${x} ${W ? y * .7 : y}`, D, 2.8) + at(x, W ? y * .7 : y, cup(q, a, b), W ? Math.sign(x) * 165 : x * .5);
      return (i > 13 ? side(-26, -52, '#b98cf0', '#8f5fd6', .72) : '') + (i > 12 ? side(25, -46, '#ffd45e', '#f2a93b', .7) : '') + s.art + blade(h * .8, 11, W ? -58 : -15, D) + (i > 8 ? at(s.x, s.y, cup(z, '#f0476a', '#c92a52', i < 12 ? .6 : 1), W ? 165 : 0, W ? .85 : 1) : '') + blade(h * .62, 11, W ? 62 : 17, G) + (i > 14 ? butterfly(-34, -94, '#4b86f5', -14) : '') + fallen('#f0476a', -24, 14, 30);
    }
    const z = [1.7, 2, 2.3, 2.55][i - 16], y = -[24, 27, 29, 31][i - 16];
    return blade(-y * 1.8, 17, W ? -50 : -44, D) + blade(-y * 1.8, 17, W ? 50 : 44, G) + fill(`M-9 0Q-5 ${y / 2} -5 ${y - 4}H5Q5 ${y / 2} 9 0Z`, '#5f9a4d') + at(0, y, cup(z, '#f0476a', '#c92a52'), W ? 5 : 0)
      + (i > 16 ? pane(0, y - 22, 4.5) : '') + (i > 17 ? pane(-17, y - 28, 3.4) + pane(17, y - 28, 3.4) : '') + (i > 18 ? door(0, 1, 1.05, '#ffb03b') + pane(0, y - 48, 3.4) + bird(-29, -96, '#4b86f5') : '') + lawn(.9) + fallen('#f0476a', -26, 20, 30);
  },
  // Wears its hull as a hat, then sunglasses, then shines over everything.
  sunflower(i) {
    if (i < 5) { const h = [7, 13, 20, 27][i - 1], s = stem(h, G, 3.4, 12, .7); return s.art + at(s.x, s.y, oval(-6, -1, 7, 4.6, G, W ? -50 : 22) + oval(6, -1, 7, 4.6, D, W ? 50 : -22) + (i < 4 ? fill('M-5-3Q0-15 5-3Q0-1-5-3Z', '#4a4038') + line('M0-10V-4', '#f3ead8', 1.4) : fill('M-3-3Q0-11 3-3Z', G)), W ? 40 : 0, .7 + i * .1); }
    const heart = (x, y, z, a) => at(x, y, fill('M0 0C2-12 14-14 24-1C14 12 3 11 0 0Z', G) + line('M2 0H18M8 0L12-5M8 0L12 5', D, 1.5), a, z);
    const sun = (r, art, n = 16) => R(n, k => petal(-r * 1.35, r * .3, r * .75, k % 2 ? '#ffc52e' : '#f09a1a', k * 360 / n)) + dot(0, 0, r, '#6b4025') + dot(-r * .08, -r * .08, r * .78, '#8a5632') + art;
    const shades = W ? '' : `<path d="M-9-3H9V-1Q8 4 4 4Q1 4 0-1Q-1 4-4 4Q-8 4-9-1Z" fill="#22252e"/><path d="M-3 7Q0 9.5 4 6" fill="none" stroke="#33202b" stroke-width="1.6" stroke-linecap="round"/>`;
    if (i < 16) {
      const h = along(i, [5, 36], [8, 50], [11, 66], [15, 80]), s = stem(h, '#5b9a3c', 4.6, 23, .5), n = i < 7 ? 2 : i < 10 ? 3 : 4, r = along(i, [11, 6], [12, 8], [14, 12]);
      return s.art + R(n, k => heart(0, -h * (.18 + k * .17), 1 - k * .1, (k % 2 ? 180 : 0) + (W ? (k % 2 ? -50 : 50) : (k % 2 ? 22 : -22)))) + (i < 9 ? '' : at(s.x, s.y, i < 12 ? R(9, k => fill('M-3 0L0-14L3 0Z', k % 2 ? G : D).replace('<path', `<path transform="rotate(${k * 40}) scale(${(.6 + (i - 9) * .2).toFixed(1)})"`)) + dot(0, 0, 4 + (i - 9) * 2, i > 10 ? GOLD : '#8cc152') : sun(r, i > 13 ? (W ? face(0, -1, 1) : shades) : face(0, -1, r / 12)), W ? 150 : 0))
        + (i > 12 ? ladybird(19, -1) : '') + fallen('#ffc52e', -22, -8, 26, 34);
    }
    const y = -[52, 58, 64, 68][i - 16], r = [15, 17, 19, 20][i - 16];
    return fill(`M-9 1C-3-8-5-30-4 ${y}H5C5-30 4-8 11 1Z`, BARK) + at(-4, -26, heart(0, 0, .9, W ? 130 : 200)) + at(4, -30, heart(0, 0, .9, W ? 50 : -20)) + (i > 17 ? line(`M4-24Q22-24 27-36`, BARK, 4) + at(29, W ? -30 : -42, sun(6.5, face(0, -1, .5), 11), W ? 120 : 0) : '') + at(W ? 5 : 0, y, sun(r, face(0, -2, r / 12)), W ? 25 : 0)
      + (i > 18 ? line('M-14 0L-9-30M-6 0L-3-30M-13-5L-5-5M-12-12L-4-12M-11-19L-4-19M-10-26L-3-26', '#d9a865', 1.8) + bird(-32, -1, '#4b86f5') : '') + lawn(.95) + fallen('#ffc52e', -27, 18, 30);
  },
  // Wiry stems with nodding buds that open like paper; later a wide, flat tree with a swing.
  poppy(i) {
    const feather = (l, a) => at(0, 0, line(`M0 0Q${l * .5} -4 ${l} 0` + R(4, k => { const x = l * (.25 + k * .18); return `M${n1(x)} -2l4-5M${n1(x)} -2l5 4`; }), a % 2 ? G : D, 2.3), a);
    const rosette = l => [-168, -12, -139, -41, -90].map(a => feather(l * (a == -90 ? .8 : 1), W ? (a < -90 ? -178 : -3) + a * .06 : a)).join('');
    if (i < 5) return [-90, -40, -140, -12, -168].slice(0, i + 1).map(a => feather([8, 12, 16, 20][i - 1], W ? a * .4 - (a < -90 ? 100 : 0) : a)).join('');
    const paper = z => at(0, 0, dot(-9, -7, 11, '#d93a22') + dot(9, -7, 11, '#d93a22') + oval(0, -13, 13, 10, '#ff5a3c') + oval(0, 0, 12, 9, '#ff7352') + dot(0, -5, 5, INK) + R(8, k => dot(Math.sin(k * .785) * 7.5, -5 + Math.cos(k * .785) * 7, .9, '#ffe08a')), 0, z);
    const pod = dot(0, -4, 5.5, '#9ab07a') + fill('M-6-9H6L4-12L2-10L0-13L-2-10L-4-12Z', '#7f9661');
    const bud = z => at(0, 0, line('M0 0Q1-11 8-9Q12-7 11 0', D, 2.2) + oval(11, 4, 4.5, 6.5, '#6fa35c') + line('M11 0V9', '#ff5a3c', 1.8), 0, z);
    if (i < 16) {
      const h = along(i, [5, 14], [8, 30], [11, 64], [15, 78]), all = [[0, 1, 12], [-25, .74, 13], [25, .82, 14], [-11, .52, 15]];
      return all.filter(p => !p[0] || i >= (p[2] < 15 ? 10 : 14)).map(([x, q, open]) => { const y = -h * q * (W ? .86 : 1); return line(`M0 0C${x - 6} ${n1(y * .4)} ${x + 8} ${n1(y * .6)} ${x} ${n1(y)}`, '#5b9a58', 2) + at(x, y, i < 9 ? bud(.55) : i < open ? bud(.65 + (i - 9) * .1) : W ? pod : paper(x ? .72 : along(i, [12, .75], [14, 1.05])), W ? x * .7 + 8 : 0); }).join('') + rosette(along(i, [5, 24], [9, 32])) + (i > 14 ? butterfly(36, -92, '#ffc52e', 15) : '') + fallen('#ff5a3c', -30, -18, 20, 33);
    }
    const n = i - 16, y = -[52, 60, 68, 74][n], w = [28, 33, 37, 40][n];
    return line(`M-2 0Q4 ${y * .4} -3 ${y * .55}L${-w * .5} ${y}M-3 ${y * .55}L${w * .5} ${y - 2}`, BARK, 5.5) + (n > 1 ? oval(-8, y - 20, w * .55, 8, D) + oval(-8, y - 23, w * .55, 7, G) : '') + oval(0, y - (W ? 0 : 4), w, 9.5, D) + oval(0, y - (W ? 3 : 8), w, 8, G)
      + [[-24, -10], [2, -13], [25, -9], [-14, -30], [6, -28]].slice(0, n > 1 ? 5 : n + 2).map(([x, q]) => at(x * w / 40, y + q + 2, W ? pod : paper(.46), 0, W ? .6 : 1)).join('')
      + (n > 0 ? line(`M18 ${y}V-14M30 ${y}V-14`, DARK, 1.3) + line('M16-13H32', DARK, 3) : '') + (n > 2 ? bird(23, -15, '#4b86f5') : '') + lawn(.95) + fallen('#ff5a3c', -30, -14, 12);
  },
  // A family on bare stems that keeps having children, then a clipped tree of balls.
  daisy(i) {
    const spoon = (l, a) => at(0, 0, line(`M0 0H${n1(l * .5)}`, D, 2.2) + oval(l * .72, 0, l * .32, l * .17, G) + line(`M${n1(l * .5)} 0H${n1(l * .85)}`, '#7cc46f', 1.2), a);
    const rosette = (l, n) => R(n, k => { const a = -170 + k * 160 / (n - 1); return spoon(l * (k % 2 ? .85 : 1), W ? (a < -90 ? -176 : -4) : a); });
    if (i < 5) return rosette([17, 20, 24, 27][i - 1], i + 1);
    const head = z => at(0, 0, R(14, k => petal(-13, 3.3, 8.5, k % 2 ? '#ffffff' : '#ffc9e0', k * 360 / 14)) + dot(0, 0, 8.5, GOLD) + face(0, -1, .8), 0, z);
    const bud = z => at(0, 0, fill('M-5 0Q-6-8 0-12Q6-8 5 0Z', '#f79cc6') + fill('M-5 0Q-5-4 0-3Q5-4 5 0Q0 3-5 0Z', D), 0, z);
    if (i < 16) {
      const h = along(i, [5, 12], [8, 26], [11, 56], [15, 78]);
      return [[0, 1, 12, 1.1], [-22, .72, 13, .75], [20, .8, 13, .8], [-38, .5, 14, .6], [38, .54, 15, .55]].filter(p => !p[0] || i >= p[2] - 3).map(([a, q, open, z]) => { const l = h * q, x = Math.sin(a * Math.PI / 180) * l, y = -Math.cos(a * Math.PI / 180) * l; return (W ? line(`M0 0Q${n1(x)} ${n1(y * 1.2)} ${n1(x + (a < 0 ? -7 : 7))} ${n1(y * .75)}`, '#6fb35f', 2.4) : line(`M0 0Q${n1(x * .3)} ${n1(y * .7)} ${n1(x)} ${n1(y)}`, '#6fb35f', 2.4)) + at(W ? x + (a < 0 ? -7 : 7) : x, W ? y * .75 : y, i < open ? bud(.55 + z * .35) : head(z * (i == 12 ? .8 : 1) * (W ? .85 : 1)), W ? 160 : a * .3); }).join('') + rosette(along(i, [5, 26], [9, 32]), 7) + (i > 13 ? ladybird(21, -3) : '');
    }
    const balls = [[[0, -52, 23]], [[0, -40, 21], [0, -73, 14]], [[0, -40, 22], [0, -76, 17]], [[0, -36, 21], [0, -68, 16], [0, -92, 11]]][i - 16];
    return line(`M0 0V${balls.at(-1)[1]}`, BARK, 5) + balls.map(([x, y, r], k) => { x = W ? k * 5 : x; return dot(x, y + 1.5, r, D) + dot(x - 1, y - 1, r - 2, G) + [[-.5, .2], [.45, -.35], [.35, .55], [-.3, -.6]].slice(0, r > 15 ? 4 : 2).map(([a, b]) => at(x + a * r, y + b * r, head(.4), a * 40)).join(''); }).join('') + (i > 16 ? bird(-30, -1, '#ffc52e') : '') + (i > 18 ? bird(14, -98, '#ff5a3c') + bird(31, -1, '#4b86f5', -1) : '') + lawn(.9);
  },
  // Zigzags up to the sky; when neglected its star drops. Ends as a night-blue fir under the moon.
  star(i) {
    const star = (r, art = '') => `<path d="${R(10, k => { const a = k * Math.PI / 5, q = k % 2 ? r * .5 : r; return `${k ? 'L' : 'M'}${n1(Math.sin(a) * q)} ${n1(-Math.cos(a) * q)}`; })}Z" fill="${C('#ffd95e')}" stroke="${C('#f2a93b')}" stroke-width="${n1(r * .15)}" stroke-linejoin="round"/>${art}`;
    const moon = (x, y, z, a) => at(x, y, fill('M0 0C4-12 18-14 24-6C15-9 9-4 9 1C9 6 14 9 21 7C14 14 3 11 0 0Z', '#6f8fe8'), a, z);
    const zig = (n, h, w) => { let d = 'M0 0'; const p = []; for (let k = 1; k <= n; k++) { const x = k == n ? 0 : k % 2 ? w : -w, y = -h * k / n * (W && k == n ? .8 : 1); d += `L${x} ${n1(y)}`; p.push([W && k == n ? 16 : x, y]); } return { art: line(W ? d.replace(/L0 [^L]*$/, `L16 ${n1(p.at(-1)[1])}`) : d, '#4461b8', 3.4), p }; };
    if (i < 5) { const z = zig(i + 1, [10, 15, 21, 27][i - 1], 4); return z.art + (W ? '' : at(0, z.p.at(-1)[1] - 3, star(2.5 + i * .6)) + spark(9, z.p.at(-1)[1] - 6, .5)); }
    if (i < 16) {
      const n = i < 9 ? 4 : i < 12 ? 5 : 6, h = along(i, [5, 34], [11, 66], [15, 80]), z = zig(n, h, 7), tip = z.p.at(-1), r = along(i, [5, 4], [11, 10], [14, 19]);
      const orbit = i > 13 && !W ? `<ellipse cx="0" cy="${n1(tip[1] - r * .7)}" rx="31" ry="8" fill="none" stroke="#9db4f5" stroke-width="1.4" transform="rotate(-14 0 ${n1(tip[1] - r * .7)})"/>` + at(29, tip[1] - r * .7 - 9, star(4)) + (i > 14 ? at(-30, tip[1] - r * .7 + 6, star(3.4)) + dot(10, tip[1] + 5, 3, '#ff9fc8') : '') : '';
      return z.p.slice(0, -1).map(([x, y], k) => moon(x, y, (.95 - k * .1) * along(i, [5, .7], [9, 1]), (x > 0 ? 0 : 180) + (W ? (x > 0 ? 50 : -50) : (x > 0 ? -15 : 15)))).join('') + z.art + orbit + (W ? at(29, -r * .75, star(r * .8, i > 11 ? face(0, 0, r / 23) : ''), 24) : at(0, tip[1] - r * .7, star(r, i > 11 ? face(0, 0, r / 19) : ''))) + (i > 12 ? spark(-26, tip[1] - 20, .8) + spark(24, tip[1] - 24, .7) : '');
    }
    const n = i - 16, H = [70, 80, 88, 92][n], w = [26, 30, 34, 38][n], lv = [3, 3, 4, 4][n];
    return line('M0 0V-14', DARK, 8) + R(lv, k => { const y = -10 - k * (H - 34) / lv, q = w * (1 - k / (lv + .6)), t = y - (H - 10) / lv - 8, o = W ? k * 3 : 0; return fill(`M${o} ${n1(t)}Q${n1(q * .4 + o)} ${n1(y - 8)} ${n1(q + o)} ${n1(y + (W ? 4 : 0))}Q${n1(q * .5)} ${n1(y + 5)} 0 ${n1(y + 2)}Q${n1(-q * .5)} ${n1(y + 5)} ${n1(-q + o)} ${n1(y + (W ? 4 : 0))}Q${n1(-q * .4 + o)} ${n1(y - 8)} ${o} ${n1(t)}Z`, k % 2 ? '#4461b8' : '#35509f') + R(3, j => dot((j - 1) * q * .55 + o, y - 4 + Math.abs(j - 1) * -1, 2, ['#ffd95e', '#ff9fc8', '#9fe3ff'][(j + k) % 3])); })
      + (W ? at(33, -8, star(9, face(0, 0, .5)), 20) : at(0, -H - 6, star(8 + n))) + (n > 2 ? at(-34, -82, fill('M8-14A15 15 0 1 0 8 14A12 12 0 0 1 8-14Z', '#ffe9a3'), 0, .8) + spark(32, -84) + spark(-30, -50, .6) + spark(36, -52, .7) : n > 0 ? spark(28, -66) + spark(-28, -60, .7) : '') + lawn(.9);
  },
  // Candy cane stem, wrapped leaves, and it melts when neglected.
  lollipop(i) {
    const cane = (d, w) => line(d, '#ffffff', w) + line(d, '#f0476a', w, ` stroke-dasharray="${n1(w * .8)} ${n1(w * 1.3)}"`).replace('stroke-linecap="round" ', '');
    if (i < 5) { const h = [6, 11, 17, 23][i - 1], z = 3 + i * .6; return cane(W ? `M0 0Q0 ${-h} 10 ${-h * .6}` : `M0 0V${-h}A${3 + i} ${3 + i} 0 0 1 ${6 + i * 2} ${-h}`, z) + (i > 2 ? dot(-10, -4, 4, '#7fd0c0') : '') + (i > 3 ? dot(12, -4, 4, '#ffd45e') : ''); }
    const swirl = (r, a, b) => dot(0, 0, r, a) + R(6, k => line(`M0 0Q${n1(r * .55)} ${n1(-r * .2)} ${n1(r * .38)} ${n1(-r * .82)}`, '#ffffff', r * .24).replace('<path', `<path transform="rotate(${k * 60})"`)) + `<circle r="${n1(r)}" fill="none" stroke="${C(b)}" stroke-width="2.2"/>` + (W ? fill(`M${-r} 2Q${-r} ${r * 1.5} ${-r * .6} ${r * 1.3}Q${-r * .4} ${r * .9} 0 ${r * 1.8}Q${r * .3} ${r} ${r * .6} ${r * 1.4}Q${r} ${r * 1.4} ${r} 2A${r} ${r} 0 0 1 ${-r} 2Z`, a) : '');
    const sweet = (x, y, c, a) => at(x, y, fill('M0 0L-7-5V5ZM12 0L19-5V5Z', c) + oval(6, 0, 7, 5.5, c) + line('M3-3Q7 0 3 3M8-4Q12 0 8 4', '#ffffff', 1.6), a, .85);
    if (i < 16) {
      const h = along(i, [5, 32], [11, 62], [15, 82]), y = -h * (W ? .7 : 1), r = along(i, [5, 5], [8, 7], [11, 11], [14, 20]);
      return cane(W ? `M0 0Q-6 ${-h * .6} 6 ${n1(y)}` : `M0 0V${n1(y)}`, 5) + [[9, -.24, '#7fd0c0', -14], [-25, -.36, '#ffb03b', 12], [9, -.5, '#b98cf0', -14], [-25, -.62, '#7fd0c0', 12]].slice(0, i < 7 ? 1 : i < 9 ? 2 : i < 12 ? 3 : 4).map(([x, q, c, a]) => sweet(x, h * q * (W ? .7 : 1), c, W ? a * 3 : a)).join('') + at(W ? 7 : 0, y, swirl(r, '#ff7fbf', '#e2559c')) + (i > 12 && !W ? cane('M0 0Q24-14 27-34', 3) + at(28, -40, swirl(9, '#7fc4f5', '#4b86f5')) : '') + (i > 14 && !W ? cane('M0 0Q-24-10-29-24', 3) + at(-30, -30, swirl(8, '#a6dc7c', '#6fb35f')) : '') + (W ? oval(4, 0, 26, 3.4, '#ff7fbf') : '');
    }
    const n = i - 16, z = [.76, .86, .94, 1][n];
    const layers = [[37, -42, 13], [31, -58, 12], [22, -73, 11], [12, -86, 9]];
    return at(0, 0, cane('M0 0V-40', 13) + layers.map(([w, y, r], k) => oval(W ? k * 4 : 0, y * (W ? .9 : 1), w, r, k % 2 ? '#ffd0e8' : '#ff9fcf') + line(`M${n1(-w * .7)} ${n1(y * (W ? .9 : 1) + r * .4)}Q0 ${n1(y * (W ? .9 : 1) + r)} ${n1(w * .7)} ${n1(y * (W ? .9 : 1) + r * .4)}`, '#f07ab8', 1.8)).join('') + [[-22, -46, 30], [18, -43, -40], [-4, -40, 80], [-16, -60, -20], [14, -62, 50], [0, -75, 10], [28, -46, 15]].map(([x, y, a], k) => at(x, y * (W ? .9 : 1), line('M-2.5 0H2.5', ['#4b86f5', '#ffd45e', '#3fb56b', '#a45fe0'][k % 4], 2.4), a)).join('')
      + (W ? fill('M-30-36Q-28-14-24-22Q-20-34-14-20Q-8-34 4-32Q14-10 20-26Q26-34 32-36Z', '#ff9fcf') : ''), 0, z) + (n > 0 ? at(W ? 14 : 2, -93 * z * (W ? .9 : 1), line('M0 0Q2-8 8-11', D, 1.6) + dot(0, 0, 5, '#ee3348')) : '') + (n > 1 ? cane('M-32 0V-16A5 5 0 0 1-22-16', 4) + dot(28, -4, 5, '#7fd0c0') : '') + (n > 2 ? door(0, 1, 1, '#a8643a') + dot(20, -3, 4, '#ffd45e') : '') + lawn(.9);
  },
  // Folded from paper all the way, up to a real windmill.
  pinwheel(i) {
    const COL = ['#ff5a3c', '#ffc52e', '#3fb56b', '#4b86f5', '#a45fe0'];
    const fold = (x, y, l, dir, k) => at(x, y, fill(`M0 0L${dir * l} ${n1(-l * .75)}L${n1(dir * l * .75)} 2Z`, '#8fd18a') + fill(`M0 0L${dir * l} ${n1(-l * .75)}L${n1(dir * l * .35)} ${n1(-l * .62)}Z`, D), W ? dir * 48 : 0);
    if (i < 5) { const h = [5, 9, 14, 19][i - 1]; return line(`M0 0V${-h}`, '#c79a62', 2.6) + fold(0, -h * .6, 5 + i * 3, 1) + (i > 1 ? fold(0, -h * .6, 5 + i * 3, -1) : '') + (i > 2 ? fold(0, -h, 4 + i * 2, 1) + fold(0, -h, 4 + i * 2, -1) : ''); }
    const wheel = (r, n = 5) => R(n, k => `<g transform="rotate(${k * 360 / n + (W ? k * 9 : 0)}) scale(${n1(r / 21 * 10) / 10}${W ? ` ${n1(r / 30 * 10) / 10}` : ''})">${fill('M0 0V-21Q15-19 13-5Z', COL[k % 5])}${fill('M0 0V-21L6-10Z', mix(COL[k % 5], '#ffffff', .4))}</g>`) + dot(0, 0, r * .2, '#fff3c4');
    if (i < 16) {
      const h = along(i, [5, 34], [11, 66], [15, 82]), n = i < 7 ? 2 : i < 10 ? 3 : 4, r = along(i, [8, 4], [11, 11], [14, 25]);
      return at(0, 0, line(`M0 0V${n1(-h)}`, '#c79a62', 3.6) + R(n, k => fold(0, -h * (.1 + k * .18), 22 - k * 3, k % 2 ? 1 : -1)) + (i < 9 ? fill(`M-6 ${-h}L0 ${-h - 10}L6 ${-h}Z`, COL[i % 5]) : at(0, -h, wheel(r))) + (i > 12 ? line('M0-20L28-38', '#c79a62', 2.4) + at(29, -39, wheel(11)) : '') + (i > 14 ? line('M0-30L-27-46', '#c79a62', 2.4) + at(-28, -47, wheel(10)) : ''), W ? 11 : 0);
    }
    const n = i - 16, h = [48, 56, 64, 70][n], sail = R(4, k => `<g transform="rotate(${k * 90 + (W ? 45 : 22)})">${line('M0 0V-39', DARK, 2)}<rect x="1" y="-38" width="10" height="${W ? 14 : 28}" fill="${C(COL[k])}"/><path d="M1-31H11M1-24H11M1-17H11" stroke="#fff" stroke-width="1" opacity=".7"/></g>`);
    return fill(`M${-15 - n} 0L${-9} ${-h}H9L${15 + n} 0Z`, '#fff1d6') + fill(`M2 ${-h}H9L${15 + n} 0H6Z`, '#ecd3a8') + fill(`M-12 ${-h}Q0 ${-h - 20} 12 ${-h}Z`, '#d9572f') + (n > 0 ? pane(0, -h * .5, 4) : '') + door(0, 1, .9 + n * .12, '#4b86f5') + at(0, -h + 1, sail + dot(0, 0, 3.4, '#ffd45e'), 0, [.74, .84, .94, 1][n]) + (n > 1 ? R(3, k => line(`M${26 + k * 6} 0V-10`, '#ffffff', 2.4)) + line('M24-6H40', '#ffffff', 2) : '') + (n > 2 ? line('M-30 0V-20', '#c79a62', 2) + at(-30, -21, wheel(8)) : '') + lawn(1);
  },
  // Hangs on a wisp of mist. Neglected, it thunders; in the end there is a castle up there.
  cloud(i) {
    const white = W ? '#a9b0bd' : '#ffffff', shade = W ? '#7f8796' : '#bcd7f2', raw = (d, c) => `<g fill="${c}">${d}</g>`;
    const blob = '<circle cx="-12" cy="2" r="9"/><circle cx="12" cy="2" r="9"/><circle cx="-4" cy="-5" r="11"/><circle cx="7" cy="-3" r="9"/><rect x="-14" y="1" width="28" height="10" rx="5"/>';
    const puff = (x, y, z, art = '') => at(x, y, raw(`<g transform="translate(0 2.5)">${blob}</g>`, shade) + raw(blob, white) + art, 0, z);
    const mist = (h, w) => `<path d="M0 0C${w * 3} ${n1(-h * .2)} ${-w * 3} ${n1(-h * .35)} 0 ${n1(-h * .55)}S${W ? w * 2 : -w} ${n1(-h * .9)} 0 ${n1(-h)}" fill="none" stroke="${shade}" stroke-width="${w}" stroke-linecap="round"/>`;
    const rain = (x, y, n, w) => R(n, k => `<path d="M${n1(x - w + k * 2 * w / (n - 1))} ${n1(y + k % 2 * 5)}q-3 5 0 6q3-1 0-6Z" fill="#5fb0ee"/>`), bolt = (x, y, z) => W ? `<path transform="translate(${x} ${y}) scale(${z})" d="M2 0L-6 12H-1L-4 22L7 8H1L5 0Z" fill="#ffd45e"/>` : '';
    const bow = (x, y, r) => W ? '' : ['#ff5a3c', '#ffc52e', '#3fb56b', '#4b86f5'].map((c, k) => `<path d="M${x - r + k * 3} ${y}A${r - k * 3} ${r - k * 3} 0 0 1 ${x + r - k * 3} ${y}" fill="none" stroke="${c}" stroke-width="3"/>`).join('');
    if (i < 5) { const h = [8, 14, 20, 26][i - 1]; return mist(h, 2.4) + puff(0, -h - 3, .22 + i * .08); }
    if (i < 16) {
      const h = along(i, [5, 30], [11, 58], [15, 72]) * (W ? .78 : 1), z = along(i, [5, .5], [11, .9], [14, 1.45]);
      return (i > 13 ? bow(0, -h + 2, 40) : '') + mist(h, 4) + (i > 6 ? puff(-17, -h * .3, .5) : '') + (i > 8 ? puff(17, -h * .48, .55) : '') + (i > 11 || W ? rain(0, -h + 12 * z, i > 13 ? 5 : 3, 12 * z) : '') + (i > 8 ? bolt(-4, -h + 10 * z, z * .8) : '') + puff(0, -h, z, face(0, 1, .95)) + (i > 14 ? bird(-32, -2, '#4b86f5') : '');
    }
    const n = i - 16, tower = (x, y, h, c) => `<rect x="${x - 5}" y="${y - h}" width="10" height="${h}" fill="${C('#fff1d6')}"/>` + fill(`M${x - 7} ${y - h}L${x} ${y - h - 13}L${x + 7} ${y - h}Z`, c) + pane(x, y - h + 6, 2.2);
    const pile = [[0, -40, 1.5], [-18, -58, 1.05], [18, -60, 1.1], [0, -68, 1]].slice(0, n + 2);
    return `<path d="M-8 0Q8-14-6-28T0-44M8 0Q-6-14 8-28T4-44" fill="none" stroke="${shade}" stroke-width="7" stroke-linecap="round"/>` + (n > 1 ? bow(0, -46, 43) : '') + (n > 2 ? tower(-10, -74, 17, '#f0476a') + tower(10, -74, 14, '#4b86f5') + tower(0, -74, 23, '#ffc52e') : '') + pile.reverse().map(([x, y, z], k) => puff(x, y * (W ? .86 : 1), z, k == pile.length - 1 ? face(0, 1, .9) : '')).join('') + rain(0, -21, W ? 6 : 3, 20) + bolt(-16, -26, .9) + bolt(14, -24, .8) + lawn(.9);
  },
  // Bends like bamboo under its light; later a willow full of lanterns, with an owl.
  lantern(i) {
    const lamp = (lit = true) => (W || !lit ? '' : '<circle cy="9" r="15" fill="#ffd45e" opacity=".3"/>') + line('M0-3V1', DARK, 1.6) + `<ellipse cy="9" rx="8.5" ry="8.5" fill="${W || !lit ? '#8d7a68' : '#ff8f3c'}"/><ellipse cy="9" rx="4" ry="8.5" fill="${W || !lit ? '#a3907c' : '#ffd45e'}"/>` + line('M-4 1H4M-4 17H4', DARK, 2.4) + line('M0 18V23', '#f0476a', 2);
    const cane = (h, m, w) => { const x = m * (W ? 24 : 25), y = -h * (W ? .5 : .84), d = `M0 0Q${m * -5} ${n1(-h * (W ? 1 : 1.22))} ${x} ${n1(y)}`; return { x, y, art: line(d, '#7fa83e', w) + line(d, '#4f7a2a', w + .8, ` stroke-dasharray="1.6 ${n1(h * .14)}"`).replace('stroke-linecap="round" ', '') }; };
    const reed = (x, y, l, a) => at(x, y, fill(`M0 0Q${l * .4} -4 ${l} 0Q${l * .4} 3 0 0Z`, '#8fbf4a'), a);
    if (i < 5) { const h = [9, 15, 21, 27][i - 1], c = cane(h, .5, 2.6 + i * .2); return c.art + (W ? '' : `<circle cx="${c.x}" cy="${n1(c.y)}" r="${3 + i}" fill="#ffd45e" opacity=".35"/>`) + dot(c.x, c.y, 1.6 + i * .3, '#ff8f3c') + (i > 2 ? reed(0, -h * .5, 12, W ? 40 : -150) : ''); }
    if (i < 16) {
      const h = along(i, [5, 38], [11, 72], [15, 94]), c = cane(h, 1, 4.4), z = along(i, [5, .35], [11, .8], [14, 1.2]);
      return [[-150, .3], [-28, .42], [-160, .55], [-140, .7]].slice(0, i < 7 ? 2 : i < 10 ? 3 : 4).map(([a, q]) => reed(-2, -h * q * (W ? .7 : 1), 26, W ? (a < -90 ? 140 : 40) : a)).join('') + c.art + (i > 12 ? (b => b.art + at(b.x, b.y, lamp(), 0, .85))(cane(h * .66, -1.05, 3.4)) : '') + (i > 14 ? (b => b.art + at(b.x, b.y, lamp(), 0, .6))(cane(h * .36, 1.25, 2.6)) : '') + at(c.x, c.y, lamp(i > 9), 0, z) + (i > 13 ? butterfly(-6, -h - 6, '#d8c7f0', 20) : '');
    }
    const n = i - 16, z = [.76, .86, .94, 1][n], ends = [[-38, -26], [-28, -14], [-18, -34], [18, -30], [28, -16], [38, -28]];
    return at(0, 0, line('M-2 0Q-9-30 3-56Q8-68 2-80M2-56Q16-66 20-78M0-54Q-14-66-18-78', BARK, 7) + oval(0, -84, 32, 17, '#6f9f3a') + oval(-2, -88, 28, 13, '#8fbf4a') + [...ends, [-8, -46], [8, -44]].map(([x, y], k) => { const x0 = x * .78, d = `M${n1(x0)} -84Q${n1(x * 1.08)} -74 ${x} ${W ? Math.min(-6, y + 8) : y}`; return line(d, k % 2 ? '#6f9f3a' : '#8fbf4a', 5, ` stroke-dasharray="${W ? '1 9' : '1 6'}"`) + line(d, '#5d8a2f', 1.2); }).join('') + ends.slice(0, n + 3).map(([x, y], k) => at(x * .98, W ? Math.min(-14, y + 6) : y - 2, lamp(), 0, k % 2 ? .62 : .5)).join(''), 0, z)
      + (n > 2 ? line('M-3-42H-14', BARK, 3) + at(-11, -44, oval(0, -6, 5.5, 7.5, '#a8794f') + dot(-2.4, -9, 2.4, '#ffffff') + dot(2.4, -9, 2.4, '#ffffff') + (W ? '' : dot(-2.2, -9, 1.1, INK) + dot(2.2, -9, 1.1, INK)) + fill('M-1-7H1L0-5Z', '#ff9d3c')) : '') + lawn(.95);
  },
  // Cheerful from the first ball on, and always ready for a party.
  cactus(i) {
    const B = '#55b873', E = '#2f8550';
    const spine = (x, y) => line(`M${x} ${y}l-3-3M${x} ${y}l3-3`, '#f7f3d0', 1.4), bloom = (x, y, z) => at(x, y, R(5, k => petal(-6, 3.6, 7, k % 2 ? '#d9437c' : '#ff6fa3', -70 + k * 35)), 0, z);
    if (i < 5) { const r = [6, 9, 12, 15][i - 1]; return oval(0, -r * .85, r, r * (W ? .8 : 1), B) + spine(-r * .6, -r) + spine(r * .6, -r) + (i > 2 ? spine(0, -r * 1.6) : '') + face(0, -r * .9, .4 + i * .13); }
    const arm = (m, y, l, o) => line(`M0 ${y}H${m * o}V${y - l}`, m > 0 ? E : B, 11);
    const n = i - 16, H = along(i, [5, 28], [8, 38], [11, 50], [15, 62], [16, 68], [19, 88]) * (W ? .93 : 1), w = along(i, [5, 14], [15, 16], [19, 19]);
    const arms = [[1, -18, along(i, [7, 3], [11, 14]), 27, 7], [-1, -26, along(i, [9, 3], [13, 16]), 27, 9], [1, -52, along(i, [16, 4], [18, 13]), 31, 16], [-1, -58, along(i, [17, 4], [19, 14]), 31, 17]].filter(a => i >= a[4]);
    const balloon = (x, y, c) => W ? '' : line(`M27-36Q${x - 4} ${y + 26} ${x} ${y + 8}`, '#8f98a8', 1) + oval(x, y, 6, 7.5, c);
    return at(0, 0, (i > 18 ? balloon(38, -88, '#f0476a') + balloon(29, -100, '#ffd45e') : '') + arms.map(a => arm(...a)).join('') + `<rect x="${n1(-w)}" y="${n1(-H)}" width="${n1(w * 2)}" height="${n1(H + 1)}" rx="${n1(w)}" fill="${C(B)}"/>` + R(3, k => line(`M${n1((k - 1) * w * .55)} ${n1(-H + 9 + Math.abs(k - 1) * 4)}V-3`, '#46a463', 1.4)) + R(Math.floor(H / 16), k => spine(k % 2 ? 7 : -7, -8 - k * 11))
      + (i > 9 ? arms.slice(0, i > 11 ? 4 : 1).map(([m, y, l, o]) => bloom(m * o, y - l - 3, i < 12 ? .55 : .85)).join('') : '') + (i > 8 && i < 13 ? bloom(0, -H + 2, .5 + (i - 9) * .2) : '') + face(0, -H + 21, along(i, [5, .95], [19, 1.25]))
      + (i > 12 ? at(5, -H + 5, fill('M-9 0L0-20L9 0Z', '#4b86f5') + line('M-6-6L4-10M-8-1L6-5', '#ffd45e', 2.4) + dot(0, -20, 3.4, '#ff6fa3'), 12) : '') + (i > 17 ? door(0, 1, 1.1) : '') + (i > 18 ? pane(0, -27, 3.8) : ''), W ? (i > 15 ? 2 : 6) : 0) + (i > 14 ? ladybird(-34, -1) : '') + (i > 15 ? lawn(.95) : '');
  },
  // A button, a family, a cottage, and in the end a tower of caps.
  mushroom(i) {
    const cap = (x, y, r, c = '#ea4350', d = '#b32a35') => fill(`M${x - r} ${y}Q${x} ${n1(y + r * .36)} ${x + r} ${y}Z`, d) + fill(`M${x - r} ${y}C${x - r} ${n1(y - r * (W ? .8 : 1.3))} ${x + r} ${n1(y - r * (W ? .8 : 1.3))} ${x + r} ${y}Q${x} ${n1(y + r * .16)} ${x - r} ${y}Z`, c) + [[-.5, -.32, .13], [.05, -.62, .17], [.56, -.3, .12], [.02, -.15, .09]].map(p => dot(x + p[0] * r, y + p[1] * r * (W ? .65 : 1), p[2] * r, '#ffffff')).join('');
    const one = (x, h, r, tilt = 0, c, d) => at(x, 0, fill(`M${n1(-r * .42)} 0Q${n1(-r * .24)} ${n1(-h / 2)} ${n1(-r * .34)} ${-h}H${n1(r * .34)}Q${n1(r * .24)} ${n1(-h / 2)} ${n1(r * .42)} 0Z`, '#fff1d6') + cap(0, -h, r, c, d), W ? (tilt || 3) * 2 : tilt);
    if (i < 5) return one(0, [4, 7, 11, 15][i - 1], [6, 8, 10, 12][i - 1]) + (i > 2 ? one(13, i * 2, i * 1.8, 10, '#ff9d3c', '#d9702a') : '');
    if (i < 16) {
      const h = along(i, [5, 18], [11, 34], [15, 46]), r = along(i, [5, 14], [11, 23], [15, 31]);
      return (i > 6 ? one(-26, h * .45, r * .42, -6, '#b98cf0', '#8f5fd6') : '') + one(26, h * .34, r * .4, 7, '#ff9d3c', '#d9702a') + (i > 13 ? one(-37, 9, 7, -7) : '') + one(0, h, r) + face(0, -h * .66, along(i, [5, .55], [15, .95])) + (i > 11 ? door(0, 1, along(i, [12, .75], [15, 1.1])) : '') + (i > 12 ? ladybird(8, -h - r * .82) : '') + (i > 14 ? line('M38 0V-12', DARK, 1.6) + dot(38, -13, 3, '#ffe27a') : '');
    }
    const n = i - 16, tiers = [[[0, -34, 32], [0, -62, 24]], [[0, -34, 35], [0, -64, 26]], [[0, -32, 37], [0, -58, 28], [0, -80, 18]], [[0, -34, 40], [0, -62, 31], [0, -86, 21]]][n], C3 = [['#ea4350', '#b32a35'], ['#ff9d3c', '#d9702a'], ['#b98cf0', '#8f5fd6']];
    return fill(`M-15 0Q-9-20-10 ${tiers.at(-1)[1]}H10Q9-20 15 0Z`, '#fff1d6') + tiers.map(([x, y, r], k) => cap(W ? k * 4 : x, y, r, ...C3[k])).join('') + tiers.slice(1).map((t, k) => pane(W ? 3 : 0, tiers[k][1] - (tiers[k][1] - t[1]) + 13, 3.2)).join('') + door(0, 1, 1.05) + face(0, -23, .8) + (n > 0 ? one(-32, 13, 10, -5, '#ff9d3c', '#d9702a') : '') + (n > 1 ? one(33, 10, 9, 6, '#b98cf0', '#8f5fd6') : '') + (n > 2 ? spark(-32, -92) + spark(34, -88, .8) + bird(26, -78, '#4b86f5') : '') + lawn(1);
  },
  // A flytrap that means well. Grows heads, then a crown.
  flytrap(i) {
    const A = '#62b84a', B = '#3b8b3a';
    const trap = (gape = 1) => fill('M-15-3H15L12 6H-12Z', '#d93663') + fill('M-18-2C-18-22 18-22 18-2Q0-8-18-2Z', A) + at(0, gape * 2 - 2, fill('M-17 1Q0 7 17 1C15 15-15 15-17 1Z', B)) + fill(R(5, k => `M${n1(-13 + k * 5.4)} ${n1(-4 - (k % 4 ? 1.4 : 0))}l2.2 5l2.2-5Z`), '#ffffff') + (W ? line('M-10-13q3 2.4 6 0M4-13q3 2.4 6 0', INK, 1.7) : dot(-7, -16, 5, '#ffffff') + dot(7, -16, 5, '#ffffff') + dot(-6, -15, 2.2, INK) + dot(6, -15, 2.2, INK));
    const stalk = (x, y, z, w = 3.4) => { const q = W ? .62 : 1; return line(`M0 0C${n1(x * -.6)} ${n1(y * q * .4)} ${n1(x * 1.2)} ${n1(y * q * .5)} ${x} ${n1(y * q)}`, B, w) + at(x, y * q, trap(), W ? x * .5 + 18 : x * .35, z); };
    const paddle = (l, a) => at(0, 0, fill(`M0 0Q${l * .5} -3 ${l * .6} -7Q${l * 1.05} -8 ${l} 0Q${l * 1.05} 7 ${l * .6} 5Q${l * .5} 2 0 0Z`, a % 20 ? A : B), W ? (a < -90 ? -178 : -2) : a);
    if (i < 5) return (i > 1 ? paddle(10 + i * 2, -25) : '') + (i > 2 ? paddle(10 + i * 2, -155) : '') + stalk(0, -[7, 12, 18, 25][i - 1], .2 + i * .08, 2.6);
    if (i < 16) {
      const z = along(i, [5, .55], [11, .95], [14, 1.35]), h = along(i, [5, 34], [11, 54], [15, 66]);
      return [-15, -165, -40, -140].map(a => paddle(30, a)).join('') + (i > 7 ? stalk(-27, -h * .5, z * .55) : '') + (i > 10 ? stalk(28, -h * .62, z * .58) : '') + (i > 13 ? stalk(-15, -h * .28, .4) : '') + stalk(0, -h, z, 4.4) + (i > 12 && !W ? at(0, -h, line('M-4-22Q-9-30-13-24M4-22Q9-30 13-24', B, 1.8), 0, z) + bee(33, -h - 18, -1) : '') + (i > 14 ? bee(-34, -h - 8) : '');
    }
    const n = i - 16, z = [.8, .88, .95, 1][n], q = W ? 12 : 0, neck = (d, x, y, s, a) => line(d, B, 7) + line(d, A, 2.4) + at(x, y + q, trap(), W ? a + 25 : a, s);
    return at(0, 0, fill('M-15 0Q-6-10-7-34H7Q6-10 15 0Z', B) + line('M-6-6Q2-12-4-20M5-4Q-2-14 4-26', A, 2.4) + (n > 1 ? neck(`M-4-30Q-20-34-24 ${-66 + q}`, -26, -70, .72, -14) + neck(`M4-30Q22-32 25 ${-60 + q}`, 27, -64, .72, 14) : '') + neck('M-5-24Q-24-20-29-32', -30, -36, .66, -20) + (n > 0 ? neck('M5-22Q26-18 30-26', 31, -30, .62, 20) : '') + neck(`M0-30V${-74 + q}`, 0, -76, 1.45, 0) + (n > 2 ? at(W ? 8 : 0, -100 + q, fill('M-10 2L-12-9L-5-4L0-12L5-4L12-9L10 2Z', GOLD) + dot(0, -2, 1.8, '#f0476a')) + at(0, -56 + q, fill('M0 0L-8-5V5ZM0 0L8-5V5Z', '#4b86f5') + dot(0, 0, 2.2, '#ffd45e')) : ''), 0, z) + (n > 0 ? butterfly(-37, -90, '#ffc52e', -15) : '') + lawn(.9);
  },
  // Three leaves, white flowers, berries, and one day a berry big enough to live in.
  strawberry(i) {
    const saw = (x, y, l, a) => at(x, y, fill(`M0 0L${l * .25} ${-l * .3}L${l * .42} ${-l * .28}L${l * .55} ${-l * .38}L${l * .7} ${-l * .28}L${l * .85} ${-l * .25}L${l} 0L${l * .85} ${l * .25}L${l * .7} ${l * .28}L${l * .55} ${l * .38}L${l * .42} ${l * .28}L${l * .25} ${l * .3}Z`.replace(/\d+\.\d+/g, v => n1(+v)), G) + line(`M2 0H${n1(l * .8)}`, '#8fd18a', 1.3), a);
    const trefoil = (l, a, s) => { const b = W ? a * 1.8 : a; return at(0, 0, line(`M0 0V${-l}`, D, 2.4) + saw(0, -l, s, W ? 150 : -160) + saw(0, -l, s, W ? 30 : -20) + saw(0, -l, s, W ? 80 : -90), b); };
    if (i < 5) return trefoil([6, 11, 16, 21][i - 1], 0, 7 + i * 1.5) + (i > 2 ? trefoil(9 + i, -48, 8) : '') + (i > 3 ? trefoil(12, 48, 8) : '');
    const berry = art => fill('M0 23C-8 18-14 10-12 3C-10-2 10-2 12 3C14 10 8 18 0 23Z', '#ee3348') + [[-8, 5], [8, 5], [-5, 15], [5, 15]].map(p => oval(p[0], p[1], .9, 1.4, '#ffe08a')).join('') + fill('M-10 1L-3 0L0-5L3 0L10 1L4 4L0 3L-4 4Z', D) + art;
    const flower = (x, y, z) => at(x, y, R(5, k => { const a = k * 1.257; return dot(Math.sin(a) * 5, -Math.cos(a) * 5, 4.4, k % 2 ? '#ffffff' : '#e6ebfa'); }) + dot(0, 0, 3.4, GOLD), 0, z);
    if (i < 16) {
      const l = along(i, [5, 26], [11, 42], [15, 52]), n = i < 8 ? 3 : 5, z = along(i, [12, .55], [14, 1]);
      const hang = [[-27, -26, .95], [27, -29, .95], [0, -38, 1.2], [-13, -20, .7], [14, -18, .7]].slice(0, i < 12 ? 0 : i == 12 ? 2 : i < 15 ? 3 : 5);
      return R(n, k => { const m = k - (n - 1) / 2; return trefoil(l * (1 - Math.abs(m) * .12), m * (n > 3 ? 23 : 32), along(i, [5, 13], [11, 16])); }) + (i > 8 && i < 13 ? [[-15, -26], [16, -30], [1, -44], [27, -16]].slice(0, i - 8).map(([x, y]) => flower(x, y, .7 + (i - 9) * .12)).join('') : '') + hang.map(([x, y, s]) => line(`M0-34Q${n1(x * .9)} ${y - 16} ${x} ${y}`, D, 1.8) + at(x, y, berry(face(0, 8, .75)), 0, s * z)).join('') + (i > 13 ? ladybird(-38, -1) : '');
    }
    const n = i - 16, z = [2.2, 2.6, 2.95, 3.2][n], y = -[70, 80, 90, 97][n];
    const seeds = [[-7, 5], [7, 5], [0, 3.5], [-8.5, 10], [8.5, 10], [-4, 17], [4, 17]].map(p => oval(p[0], p[1], .55, .9, '#ffe08a')).join('');
    return line(`M0 0V${n1(y + 21 * z)}`, D, 9) + leaf(-2, -5, 26, W ? -178 : -152) + leaf(2, -5, 26, W ? -2 : -28) + at(0, y, fill('M0 23C-8 18-14 10-12 3C-10-2 10-2 12 3C14 10 8 18 0 23Z', '#ee3348') + fill('M0 23C8 18 14 10 12 3Q9 0 6 0Q12 12 0 23Z', '#cf2238') + seeds + (n > 1 ? at(0, 16.5, door(0, 0, .5, '#ffb03b')) : '') + fill('M-11 1L-3 1L0-4L3 1L11 1L5 4L0 3L-5 4Z', D) + face(0, 7.2, .5), W ? 6 : 0, z)
      + (n > 0 ? at(-34, -34, line('M20-6Q4-16 0 0', D, 2) + berry(''), 0, .62) : '') + (n > 1 ? at(35, -30, line('M-21-6Q-4-16 0 0', D, 2) + berry(''), 0, .56) : '') + (n > 2 ? line(`M-5 0V${n1(y + 16.5 * z)}M5 0V${n1(y + 16.5 * z)}` + R(6, k => `M-5 ${-5 - k * 6.5}H5`), '#d9a865', 1.7) + bird(20, -92, '#4b86f5') : '') + lawn(.9);
  },
};

const svg = (n, w, h, vb, b) => fs.writeFileSync(new URL(n + '.svg', out), `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="${vb}">${b}</svg>\n`);
const plant = (n, art) => svg(`plant_${n}${W ? '_wilted' : ''}`, 92, 114, '-46 -112 92 114', art);
plant('seed_0', `<g transform="scale(1.9)">${soil}<ellipse cy="-5" rx="5" ry="3.6" fill="#d9a865"/></g>`);
for (const [kind, draw] of Object.entries(PLANTS)) for (let i = 1; i < 20; i++) for (W of [false, true]) plant(`${kind}_${i}`, draw(i) + (i < 16 ? soil : ''));
const scene=(n,sky,hill,d)=>svg(n,720,340,'0 0 360 170',`<defs><linearGradient id="g" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${sky[0]}"/><stop offset="1" stop-color="${sky[1]}"/></linearGradient></defs><rect width="360" height="170" fill="url(#g)"/>${d}<path d="M0 118Q100 82 200 112T360 98V170H0Z" fill="${hill}"/><path d="M0 150H360V170H0Z" fill="#3d2519"/>`);
scene('scene_day',['#bfe4ee','#f1f6cd'],'#a5d294','<circle cx="306" cy="34" r="18" fill="#ffd45e"/>');
scene('scene_night',['#0f2740','#2d4f5b'],'#1d4a35','<circle cx="306" cy="34" r="14" fill="#f4efcf"/>'+[[40,24],[96,44],[150,18],[215,56],[260,24]].map(p=>`<circle cx="${p[0]}" cy="${p[1]}" r="1.6" fill="#ffffff"/>`).join(''));
