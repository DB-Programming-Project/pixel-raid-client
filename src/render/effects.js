/* 픽셀 이펙트 (클라이언트 전용 연출 — 판정과 무관) */
(function () {
  const TAU = Math.PI * 2;
  const clamp = (v, a = 0, b = 1) => Math.max(a, Math.min(b, v));
  const ease = t => { t = clamp(t); return t * t * (3 - 2 * t); };
  const px = (g, x, y, c, w = 2, h = w, a = 1) => { if (a <= 0) return; g.globalAlpha = clamp(a); g.fillStyle = c; g.fillRect(Math.round(x), Math.round(y), w, h); g.globalAlpha = 1; };
  const ring = (g, x, y, rx, ry, c, w = 2, a = 1, step) => { if (rx <= 0 || a <= 0) return; const n = Math.max(16, Math.ceil(rx * 0.9)); for (let i = 0; i < n; i++) { const t = i / n * TAU; px(g, x + Math.cos(t) * rx - w / 2, y + Math.sin(t) * ry - w / 2, c, w, w, a); } };
  const disc = (g, x, y, r, c, a = 1, sy = 1) => { if (r <= 0 || a <= 0) return; g.save(); g.globalAlpha = clamp(a); g.fillStyle = c; g.beginPath(); g.ellipse(Math.round(x), Math.round(y), r, r * sy, 0, 0, TAU); g.fill(); g.restore(); };
  const glow = (g, x, y, r, rgb, a = 1) => { if (r <= 1 || a <= 0) return; g.save(); g.globalCompositeOperation = 'lighter'; const gr = g.createRadialGradient(x, y, 0, x, y, r); gr.addColorStop(0, `rgba(${rgb},${0.55 * a})`); gr.addColorStop(0.45, `rgba(${rgb},${0.22 * a})`); gr.addColorStop(1, `rgba(${rgb},0)`); g.fillStyle = gr; g.fillRect(x - r, y - r, r * 2, r * 2); g.restore(); };
  const line = (g, x1, y1, x2, y2, c, w = 2, a = 1) => { const n = Math.max(1, Math.ceil(Math.hypot(x2 - x1, y2 - y1) / 2)); for (let i = 0; i <= n; i++) px(g, x1 + (x2 - x1) * i / n - w / 2, y1 + (y2 - y1) * i / n - w / 2, c, w, w, a); };
  const RAINBOW = ['#ff5c7a', '#ffad42', '#ffe45c', '#7dff8e', '#5ce1ff', '#6b8bff', '#c17bff', '#ff7ae0'];

  const list = [];
  let shake = 0;
  function add(dur, draw, layer = 'over') { const e = { t: 0, dur, draw, layer }; list.push(e); return e; }
  function update(dt) { for (const e of list) e.t += dt; for (let i = list.length - 1; i >= 0; i--) if (list[i].t >= list[i].dur) list.splice(i, 1); shake = Math.max(0, shake - dt * 18); }
  function draw(g, layer) { for (const e of list) if (e.layer === layer) e.draw(g, e.t / e.dur, e.t); }
  function addShake(v) { shake = Math.max(shake, v); }

  // ── 데미지 숫자
  function text(x, y, str, color = '#fff', size = 14, o = {}) {
    const dx = (Math.random() - 0.5) * 16;
    add(o.dur || 0.9, (g, k) => {
      const yy = y - 18 - ease(k * 1.4) * 26, s = k < 0.12 ? 1 + (0.12 - k) * 4 : 1;
      g.save(); g.globalAlpha = 1 - clamp((k - 0.7) / 0.3); g.font = `900 ${Math.round(size * s)}px "Galmuri11","Press Start 2P",system-ui,sans-serif`; g.textAlign = 'center';
      g.lineWidth = 4; g.strokeStyle = '#120d18'; g.strokeText(str, x + dx, yy); g.fillStyle = color; g.fillText(str, x + dx, yy); g.restore();
    }, 'top');
  }
  function label(x, y, str, color = '#ffe3a2', dur = 1.4) {
    add(dur, (g, k) => {
      g.save(); g.globalAlpha = 1 - clamp((k - 0.75) / 0.25); g.font = '800 12px system-ui,sans-serif'; g.textAlign = 'center';
      const w = g.measureText(str).width + 14; const yy = y - 6 * ease(k * 3);
      g.fillStyle = 'rgba(16,10,22,.82)'; g.fillRect(Math.round(x - w / 2), Math.round(yy - 13), Math.round(w), 18); g.fillStyle = color; g.fillRect(Math.round(x - w / 2), Math.round(yy + 4), Math.round(w), 1);
      g.fillStyle = color; g.fillText(str, x, yy); g.restore();
    }, 'top');
  }
  // ── 파편
  function burst(x, y, colors, n = 12, spd = 90, life = 0.5, grav = 160, size = 2) {
    const ps = []; for (let i = 0; i < n; i++) { const a = Math.random() * TAU, v = spd * (0.3 + Math.random() * 0.8); ps.push({ vx: Math.cos(a) * v, vy: Math.sin(a) * v - spd * 0.4, c: colors[i % colors.length], s: Math.random() < 0.25 ? size + 1 : size }); }
    add(life, (g, k, t) => { for (const p of ps) px(g, x + p.vx * t, y + p.vy * t + grav * t * t / 2, p.c, p.s, p.s, 1 - k); });
  }
  function slash(x, y, ang, color = '#ffffff', r = 34, dur = 0.22) {
    add(dur, (g, k) => { const a0 = ang - 1.1, a1 = ang - 1.1 + 2.2 * ease(k * 1.6); for (let i = 0; i < 18; i++) { const a = a0 + (a1 - a0) * i / 17; const rr = r * (0.75 + 0.25 * Math.sin(i / 17 * Math.PI)); px(g, x + Math.cos(a) * rr, y + Math.sin(a) * rr * 0.7, i > 12 ? '#ffffff' : color, 3, 3, 1 - k); } });
  }
  function hit(x, y, color = '#fff') {
    add(0.18, (g, k) => { const r = 4 + k * 14; for (let i = 0; i < 8; i++) { const a = i / 8 * TAU; line(g, x + Math.cos(a) * r * 0.4, y + Math.sin(a) * r * 0.4, x + Math.cos(a) * r, y + Math.sin(a) * r, i % 2 ? color : '#fff', 2, 1 - k); } });
  }
  function shockRing(x, y, r, color = '#ffe3a2', dur = 0.45, w = 3) { add(dur, (g, k) => { ring(g, x, y, r * ease(k * 1.3), r * 0.42 * ease(k * 1.3), color, w, 1 - k); }, 'under'); }
  function explosion(x, y, r = 60, pal = ['#fff3c4', '#ffad59', '#ff5c3a', '#6b2c2c']) {
    addShake(r > 70 ? 5 : 3);
    add(0.55, (g, k) => { disc(g, x, y, r * 0.42 * ease(k * 2.5), pal[1], 0.75 * (1 - k), 0.6); disc(g, x, y - 4, r * 0.25 * ease(k * 3), pal[0], 0.9 * (1 - k * 1.4), 0.7); ring(g, x, y, r * ease(k * 1.4), r * 0.45 * ease(k * 1.4), pal[0], 3, 1 - k); glow(g, x, y - 10, r * 1.3, '255,170,80', 1 - k); }, 'over');
    burst(x, y - 8, pal, 22, r * 2.2, 0.6, 200, 3);
  }
  function bolt(x, y, color = '#bfe8ff') {
    addShake(2);
    const pts = [[x + (Math.random() - 0.5) * 30, 60]]; for (let i = 1; i < 8; i++) pts.push([x + (Math.random() - 0.5) * 26 * (1 - i / 8), 60 + (y - 60) * i / 8]); pts.push([x, y]);
    add(0.32, (g, k) => { for (let i = 1; i < pts.length; i++) { line(g, pts[i - 1][0], pts[i - 1][1], pts[i][0], pts[i][1], color, 4, 1 - k); line(g, pts[i - 1][0], pts[i - 1][1], pts[i][0], pts[i][1], '#fff', 2, 1 - k); } glow(g, x, y, 60, '170,220,255', 1 - k); });
    burst(x, y, ['#fff', color, '#7dc4ff'], 12, 120, 0.4);
  }
  function swordFall(x, y, big) {
    const s = big ? 2.2 : 1;
    add(0.5, (g, k) => {
      const yy = y - (1 - ease(Math.min(1, k * 3))) * 160;
      g.save(); g.globalAlpha = 1 - clamp((k - 0.7) / 0.3);
      g.fillStyle = '#e9eef8'; g.fillRect(Math.round(x - 2 * s), Math.round(yy - 46 * s), Math.round(4 * s), Math.round(40 * s));
      g.fillStyle = '#ffffff'; g.fillRect(Math.round(x - 1 * s), Math.round(yy - 46 * s), Math.round(1 * s), Math.round(40 * s));
      g.fillStyle = '#ffd35a'; g.fillRect(Math.round(x - 8 * s), Math.round(yy - 8 * s), Math.round(16 * s), Math.round(3 * s)); g.fillRect(Math.round(x - 1.5 * s), Math.round(yy - 6 * s), Math.round(3 * s), Math.round(8 * s));
      g.restore();
      if (k > 0.33) ring(g, x, y, 18 * s + 30 * s * (k - 0.33), 8 * s + 12 * s * (k - 0.33), '#fff3c4', 2, 1 - k);
    });
    setTimeout(() => { burst(x, y, ['#fff', '#ffe3a2', '#c9cbd8'], big ? 26 : 10, big ? 200 : 110, 0.45); if (big) addShake(7); }, 170);
  }
  function hawk(x, y) {
    add(0.5, (g, k) => { const sx = x + 160 * (1 - k), sy = y - 180 * (1 - k); g.save(); g.globalAlpha = 1 - clamp((k - 0.8) / 0.2); g.fillStyle = '#d9c27a'; g.beginPath(); g.moveTo(sx, sy); g.lineTo(sx + 26, sy - 10); g.lineTo(sx + 12, sy + 2); g.lineTo(sx + 30, sy + 12); g.closePath(); g.fill(); g.restore(); for (let i = 1; i < 5; i++) px(g, sx + i * 10, sy - i * 11, '#fff6c2', 2, 2, (1 - k) * 0.6); });
    setTimeout(() => burst(x, y, ['#fff6c2', '#d9c27a', '#aef568'], 14, 140, 0.45), 380);
  }
  function smoke(x, y, color = '#3a2d4a', n = 10) { const ps = []; for (let i = 0; i < n; i++) ps.push({ dx: (Math.random() - 0.5) * 40, dy: -Math.random() * 30, r: 5 + Math.random() * 8 }); add(0.6, (g, k) => { for (const p of ps) disc(g, x + p.dx * k, y + p.dy * k, p.r * (1 + k), color, 0.6 * (1 - k), 0.8); }); }
  function pillar(x, y, color = '#ffe3a2', rgb = '255,227,162', dur = 1.2) {
    add(dur, (g, k) => { const w = 26 * (k < 0.2 ? ease(k / 0.2) : 1 - ease((k - 0.6) / 0.4)); if (w > 0) { g.save(); g.globalAlpha = 0.5; g.fillStyle = color; g.fillRect(Math.round(x - w), 0, Math.round(w * 2), Math.round(y)); g.globalAlpha = 0.8; g.fillStyle = '#fff'; g.fillRect(Math.round(x - w / 4), 0, Math.round(w / 2), Math.round(y)); g.restore(); } glow(g, x, y - 30, 90, rgb, 1 - k); for (let i = 0; i < 10; i++) px(g, x + Math.sin(i * 7.1 + k * 6) * 24, y - ((k * 220 + i * 31) % 200), i % 2 ? '#fff' : color, 2, 3, 1 - k); });
  }
  function levelUp(x, y) { pillar(x, y, '#ffe36b', '255,227,107', 1.4); text(x, y - 70, 'LEVEL UP!', '#ffe36b', 15, { dur: 1.5 }); }

  TLR.fx = { add, update, draw, text, label, burst, slash, hit, shockRing, explosion, bolt, swordFall, hawk, smoke, pillar, levelUp, addShake, get shake() { return shake; }, px, ring, disc, glow, line, clamp, ease, RAINBOW, TAU };
})();
