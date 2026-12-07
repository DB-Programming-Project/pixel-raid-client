/* 전장 렌더러 — 서버 snapshot 을 보간해서 그린다 */
(function () {
  const S = TLR.sprites, F = TLR.fx, D = TLR.DATA;
  const { px, ring, disc, glow, line, clamp, ease, RAINBOW, TAU } = F;
  const W = 960, H = 540;

  // ── 던전 바닥 (한 번만 생성)
  let floor = null;
  function buildFloor() {
    floor = document.createElement('canvas'); floor.width = W; floor.height = H; const g = floor.getContext('2d');
    let seed = 7; const r = () => ((seed = (seed * 16807) % 2147483647) / 2147483647);
    g.fillStyle = '#17131f'; g.fillRect(0, 0, W, H);
    // 벽
    for (let y = 0; y < 128; y += 16) for (let x = -(y / 16 % 2) * 16; x < W; x += 32) {
      const s = 34 + Math.floor(r() * 10); g.fillStyle = `rgb(${s},${s - 6},${s + 10})`; g.fillRect(x + 1, y + 1, 30, 14);
      g.fillStyle = `rgba(255,255,255,.05)`; g.fillRect(x + 1, y + 1, 30, 2);
    }
    g.fillStyle = '#0d0a12'; g.fillRect(0, 124, W, 8);
    g.fillStyle = '#2a2234'; g.fillRect(0, 118, W, 6);
    // 바닥 타일
    for (let y = 132; y < H; y += 24) for (let x = ((y / 24) % 2) * 12 - 12; x < W; x += 24) {
      const s = 40 + Math.floor(r() * 12), hue = r() < 0.08 ? 8 : 0;
      g.fillStyle = `rgb(${s + hue},${s - 4},${s + 8})`; g.fillRect(x + 1, y + 1, 22, 22);
      g.fillStyle = 'rgba(255,255,255,.045)'; g.fillRect(x + 1, y + 1, 22, 2);
      g.fillStyle = 'rgba(0,0,0,.18)'; g.fillRect(x + 1, y + 21, 22, 2);
      if (r() < 0.12) { g.fillStyle = 'rgba(10,8,14,.55)'; let cx = x + 4 + r() * 14, cy = y + 4 + r() * 14; for (let i = 0; i < 6; i++) { g.fillRect(Math.round(cx), Math.round(cy), 1, 1); cx += r() * 3 - 1; cy += r() * 3 - 1; } }
      if (r() < 0.05) { g.fillStyle = 'rgba(90,120,70,.35)'; g.fillRect(x + r() * 18, y + 18, 5, 3); }
    }
    // 뼈 무더기 장식
    for (let i = 0; i < 14; i++) { const x = 40 + r() * 880, y = 150 + r() * 370; g.fillStyle = 'rgba(214,204,182,.35)'; g.fillRect(Math.round(x), Math.round(y), 6, 2); g.fillRect(Math.round(x + 1), Math.round(y - 1), 2, 4); }
    // 비네트
    const v = g.createRadialGradient(W / 2, H * 0.6, 200, W / 2, H * 0.6, 640); v.addColorStop(0, 'rgba(0,0,0,0)'); v.addColorStop(1, 'rgba(0,0,0,.55)'); g.fillStyle = v; g.fillRect(0, 0, W, H);
  }
  const TORCH = [110, 330, 630, 850];
  function drawTorches(g, t) {
    TORCH.forEach((x, i) => {
      const y = 70; g.fillStyle = '#3b2c20'; g.fillRect(x - 3, y, 6, 18); g.fillStyle = '#5c4430'; g.fillRect(x - 6, y - 2, 12, 4);
      const fl = Math.sin(t * 13 + i * 2) * 1.5 + Math.sin(t * 7.3 + i) * 1;
      glow(g, x, y - 10, 110 + fl * 6, '255,150,60', 0.75);
      px(g, x - 4, y - 12 + fl * 0.3, '#ff7b2e', 8, 10); px(g, x - 3, y - 18 - fl, '#ffb347', 6, 9); px(g, x - 1, y - 22 - fl * 1.4, '#fff3c4', 3, 6);
    });
  }

  // ── 보간
  function lerpEnt(prev, cur, a) {
    if (!prev) return cur;
    const p = prev.find(o => o.id === cur.id); if (!p || Math.hypot(p.x - cur.x, p.y - cur.y) > 120) return cur;
    return Object.assign({}, cur, { x: p.x + (cur.x - p.x) * a, y: p.y + (cur.y - p.y) * a });
  }

  function hpBar(g, x, y, w, ratio, col, bg = '#1a1220') {
    g.fillStyle = '#0b0810'; g.fillRect(Math.round(x - w / 2 - 1), Math.round(y - 1), w + 2, 5);
    g.fillStyle = bg; g.fillRect(Math.round(x - w / 2), Math.round(y), w, 3);
    g.fillStyle = col; g.fillRect(Math.round(x - w / 2), Math.round(y), Math.round(w * clamp(ratio)), 3);
  }

  function render(g, V) {
    if (!floor) buildFloor();
    const snap = V.snap; const now = V.now; const t = now / 1000; const sNow = V.serverNow;
    const sh = F.shake; const ox = sh ? Math.round((Math.random() - 0.5) * sh) : 0, oy = sh ? Math.round((Math.random() - 0.5) * sh) : 0;
    g.save(); g.translate(ox, oy);
    g.drawImage(floor, 0, 0); drawTorches(g, t);
    if (!snap) { g.restore(); return; }
    const a = V.alpha;
    const players = snap.players.map(p => lerpEnt(V.prev && V.prev.players, p, a));
    const enemies = snap.enemies.map(e => lerpEnt(V.prev && V.prev.enemies, e, a));
    V.hit = [];

    // ── 장판 / 텔레그래프 (바닥층)
    for (const z of snap.zones) {
      const el = sNow - z.t0;
      if (z.kind === 'heal') { const k = el / z.dur; ring(g, z.x, z.y, z.r, z.r * 0.45, '#7dff9a', 2, 0.9 * (1 - k * 0.5)); disc(g, z.x, z.y, z.r, '#4dff88', 0.12 + 0.05 * Math.sin(t * 6), 0.45); for (let i = 0; i < 8; i++) { const an = t * 1.4 + i / 8 * TAU; px(g, z.x + Math.cos(an) * z.r * 0.7, z.y + Math.sin(an) * z.r * 0.3 - ((t * 40 + i * 9) % 30), '#c9ffd6', 2, 3, 0.8); } continue; }
      if (z.kind === 'line') { if (el > z.delay) continue; const k = el / z.delay; g.save(); g.translate(z.x, z.y); g.rotate(Math.atan2(z.y2 - z.y, z.x2 - z.x)); const L = Math.hypot(z.x2 - z.x, z.y2 - z.y); g.fillStyle = 'rgba(255,40,50,.16)'; g.fillRect(0, -z.w / 2, L, z.w); g.fillStyle = 'rgba(255,60,60,.45)'; g.fillRect(0, -z.w / 2, L * k, z.w); g.fillStyle = '#ff5a5a'; g.fillRect(0, -z.w / 2, L, 2); g.fillRect(0, z.w / 2 - 2, L, 2); g.restore(); continue; }
      if (z.kind === 'ring') { if (el < z.delay) { const k = el / z.delay; ring(g, z.x, z.y, 30 + k * 10, (30 + k * 10) / 1.4, '#ff3048', 3, 0.5 + k * 0.5); continue; } ring(g, z.x, z.y, z.r, z.r / 1.4, '#ff2a3c', 5, 0.95); ring(g, z.x, z.y, z.r - 6, (z.r - 6) / 1.4, '#ffb0b8', 2, 0.8); for (let i = 0; i < 24; i++) { const an = i / 24 * TAU + t; px(g, z.x + Math.cos(an) * z.r - 2, z.y + Math.sin(an) * z.r / 1.4 - 4, '#ff6070', 3, 5, 0.9); } continue; }
      if (el < z.delay) {
        const k = el / z.delay; const enemy = z.team === 'enemy';
        const col = enemy ? '255,50,60' : (z.fx === 'bolt' ? '140,200,255' : '255,227,162');
        disc(g, z.x, z.y, z.r, `rgba(${col},.14)`, 1, 0.8); disc(g, z.x, z.y, z.r * ease(k), `rgba(${col},.32)`, 1, 0.8);
        ring(g, z.x, z.y, z.r, z.r * 0.8, enemy ? '#ff4a5a' : '#ffe3a2', 2, 0.9);
        if (enemy && z.fx === 'fallsword') { const yy = z.y - 220 * (1 - k); px(g, z.x - 2, yy - 40, '#ff9aa6', 4, 30, 0.5 + k * 0.5); }
      } else if (!V.fired.has(z.id)) {
        V.fired.add(z.id);
        if (z.fx === 'bolt' || z.fx === 'elemental' && Math.random() < 0.3) F.bolt(z.x, z.y);
        else if (z.fx === 'hawk') F.hawk(z.x, z.y);
        else if (z.fx === 'elemental') F.explosion(z.x, z.y, 46, F.RAINBOW.slice(Math.floor(Math.random() * 4), 8));
        else if (z.fx === 'sword') F.swordFall(z.x, z.y, z.big);
        else if (z.fx === 'fallsword') { F.swordFall(z.x, z.y, false); F.explosion(z.x, z.y, z.r, ['#ffd0d6', '#ff5a6a', '#9b1c2c', '#3a0a14']); }
        else if (z.fx === 'bomb') F.explosion(z.x, z.y, z.r);
        else if (z.fx === 'spike') { F.burst(z.x, z.y, ['#9c8a7a', '#c9b8a0', '#5a4a3e'], 10, 110, 0.5); F.shockRing(z.x, z.y, z.r, '#c9b8a0'); }
        else F.explosion(z.x, z.y, z.r * 0.8);
      }
    }
    F.draw(g, 'under');

    // ── 포탈
    if (snap.portal && sNow >= snap.portal.readyAt) {
      const p = snap.portal; const pulse = Math.sin(t * 4) * 3;
      disc(g, p.x, p.y, 40, '#2a1a4a', 0.8, 0.45); glow(g, p.x, p.y - 20, 90, '140,110,255', 0.9);
      for (let i = 0; i < 3; i++) ring(g, p.x, p.y - 4, 34 - i * 9 + pulse, (34 - i * 9 + pulse) * 0.42, ['#c9b5ff', '#8f6bff', '#ffffff'][i], 2, 0.9);
      for (let i = 0; i < 14; i++) { const an = t * 2 + i / 14 * TAU, rr = 30 + Math.sin(t * 3 + i) * 6; px(g, p.x + Math.cos(an) * rr, p.y - 4 + Math.sin(an) * rr * 0.42 - ((t * 30 + i * 7) % 40), i % 2 ? '#fff' : '#b39bff', 2, 2, 0.9); }
      V.hit.push({ type: 'portal', id: 'portal', x: p.x - 40, y: p.y - 70, w: 80, h: 90 });
      g.font = '800 12px system-ui'; g.textAlign = 'center'; g.fillStyle = '#e6dcff'; g.fillText('다음 스테이지 ▶', p.x, p.y - 62);
    }

    // ── 엔티티 정렬
    const ents = [];
    snap.chests.forEach(c => ents.push({ y: c.y, k: 'chest', o: c }));
    players.forEach(p => ents.push({ y: p.y, k: 'player', o: p }));
    enemies.forEach(e => ents.push({ y: e.y, k: 'enemy', o: e }));
    ents.sort((A, B) => A.y - B.y);
    const me = players.find(p => p.id === V.meId);
    // 내 이동 목표 표시 / 공격 대상 링
    if (me && me.targetId) { const e = enemies.find(x => x.id === me.targetId); if (e && !e.dead) { const r0 = e.boss ? 48 : 26; ring(g, e.x, e.y, r0 + Math.sin(t * 8) * 2, (r0 + Math.sin(t * 8) * 2) * 0.4, '#ff5a5a', 2, 0.9); } }

    for (const it of ents) {
      if (it.k === 'chest') drawChest(g, it.o, V, t, sNow);
      else if (it.k === 'player') drawPlayer(g, it.o, V, t, sNow);
      else drawEnemy(g, it.o, V, t, sNow);
    }

    // ── 투사체
    for (const q of snap.projectiles) {
      const pq = V.prev && V.prev.projectiles.find(o => o.id === q.id); const x = pq ? pq.x + (q.x - pq.x) * a : q.x, y = pq ? pq.y + (q.y - pq.y) * a : q.y;
      drawProj(g, q, x, y, t);
    }
    F.draw(g, 'over');
    drawCombo(g, snap, players, V, t, sNow);
    F.draw(g, 'top');
    g.restore();
  }

  function drawChest(g, c, V, t, sNow) {
    const aw = V.chestAnim[c.id];
    let frame = 0, shakeX = 0;
    if (aw) { const k = (V.now - aw.t0) / 720; frame = Math.min(15, Math.floor(ease(k) * 15)); }
    else if (!c.opened) shakeX = Math.round(Math.sin(t * 30) * (Math.sin(t * 2.4) > 0.6 ? 1.5 : 0));
    else frame = 15;
    disc(g, c.x, c.y, 30, '#000', 0.4, 0.3);
    if (c.kind === 'CLASS' && !(aw && V.now - aw.t0 > 1800)) {
      // 무지갯빛 테두리
      const offs = [[-2, 0], [2, 0], [0, -2], [0, 2], [-1, -1], [1, 1], [1, -1], [-1, 1]];
      offs.forEach(([dx, dy], i) => S.chest(g, c.kind, frame, c.x + dx + shakeX, c.y + dy, 1, { tint: RAINBOW[(i + Math.floor(t * 10)) % 8], tintA: 1 }));
      glow(g, c.x, c.y - 30, 70, '255,200,255', 0.6 + 0.3 * Math.sin(t * 5));
    } else if (!c.opened) glow(g, c.x, c.y - 30, 50, '255,210,120', 0.5);
    S.chest(g, c.kind, frame, c.x + shakeX, c.y);
    if (!c.opened) {
      V.hit.push({ type: 'chest', id: c.id, x: c.x - 40, y: c.y - 70, w: 80, h: 76 });
      g.font = '800 12px system-ui'; g.textAlign = 'center'; g.fillStyle = c.kind === 'CLASS' ? '#ffd9ff' : '#ffe3a2';
      g.fillText(c.id === 'ground-weapon' ? (D.CLASSES[c.weaponClass]?.name ?? '무기') + ' · 줍기' : c.kind === 'CLASS' ? '직업 상자 · 클릭' : '보상 상자 · 클릭', c.x, c.y - 78 + Math.sin(t * 4) * 2);
    }
  }

  function drawPlayer(g, p, V, t, sNow) {
    const isMe = p.id === V.meId; const vis = V.visualClass(p);
    const col = vis.cls ? D.CLASSES[vis.cls].color : '#f2efe6';
    // 그림자 & 내 캐릭터 링
    disc(g, p.x, p.y, 20, '#000', 0.35, 0.32);
    if (isMe) ring(g, p.x, p.y, 22, 8, '#ffd35a', 2, 0.85);
    const buffs = p.buffs || []; const has = k => buffs.some(b => b.k === k && b.until > sNow);
    const flash = V.flash[p.id] && V.now < V.flash[p.id] ? (V.flash[p.id] - V.now) / 140 : 0;
    const fx = { flash: flash * 0.8 };
    if (p.dead) { fx.tint = '#4a4458'; fx.tintA = 0.75; fx.alpha = 0.55; }
    if (vis.dissolve != null) fx.dissolve = vis.dissolve;
    // 잔상(대시)
    const trail = V.trails[p.id] || [];
    const act = p.action; const el = act ? (sNow - act.t0) / 1000 : 0;
    const faceX = V.faceX(p);
    const drawBody = (x, y, extra) => {
      const f = Object.assign({}, fx, extra);
      if (!vis.cls) {
        const mode = act && act.type === 'punch' ? 'punch' : p.moving ? 'walk' : 'idle';
        S.novice(g, mode, p.dir, mode === 'punch' ? el : t + p.seat, x, y, 1, f);
      } else {
        const mode = act && (act.type === 'attack' || act.type === 'skill') && el < 0.5 ? 'attack' : p.moving ? 'walk' : 'idle';
        S.hero(g, vis.cls, mode, p.dir, faceX, mode === 'attack' ? el : t + p.seat * 0.3, x, y, 1, f);
      }
    };
    trail.forEach((tr, i) => drawBody(tr.x, tr.y, { tint: col, tintA: 0.9, alpha: 0.12 + i * 0.06 }));
    drawBody(p.x, p.y, {});
    if (vis.overlay) vis.overlay(g, p);
    // 버프 연출
    if (has('aegis')) { ring(g, p.x, p.y - 30, 30, 38, '#92d8ff', 2, 0.7 + 0.2 * Math.sin(t * 8)); disc(g, p.x, p.y - 30, 30, '#5fb6ff', 0.12, 1.25); }
    if (has('dr')) ring(g, p.x, p.y, 26, 10, '#ff8a5a', 2, 0.8);
    if (p.dead) { g.font = '800 11px system-ui'; g.textAlign = 'center'; g.fillStyle = '#c9cbd8'; g.fillText('쓰러짐', p.x, p.y - 74); }
    // 이름/체력
    g.font = `${isMe ? 800 : 600} ${isMe ? 11 : 10}px system-ui,sans-serif`; g.textAlign = 'center';
    const tag = isMe ? `Lv.${p.level} ${p.nick}` : p.nick.replace(' (AI)', '');
    g.save(); g.globalAlpha = isMe ? 1 : 0.8; g.lineWidth = 3; g.strokeStyle = '#0d0a12'; g.strokeText(tag, p.x, p.y - 64); g.fillStyle = isMe ? '#ffe3a2' : col; g.fillText(tag, p.x, p.y - 64); g.restore();
    hpBar(g, p.x, p.y - 59, isMe ? 40 : 30, p.hp / p.maxHp, isMe ? '#59e36b' : '#5fb6ff');
    V.hit.push({ type: 'player', id: p.id, x: p.x - 18, y: p.y - 62, w: 36, h: 64 });
  }

  function drawEnemy(g, e, V, t, sNow) {
    const m = D.MONSTERS[e.kind]; const s = m.scale;
    const act = e.action; const el = act ? (sNow - act.t0) / 1000 : 0;
    const fx = {};
    if (act && act.type === 'spawn') {
      if (sNow < act.t0) return; // 아직 등장 전
      const k = clamp(el / 0.9); fx.dissolve = 1 - k;
      if (k < 1) { disc(g, e.x, e.y, 26 * s, '#3a1d4a', 0.6 * (1 - k), 0.35); for (let i = 0; i < 4; i++) px(g, e.x - 20 + i * 12, e.y - k * 50 - i * 5, '#b48cff', 2, 4, 1 - k); }
    }
    if (e.dead) {
      const progress = clamp((sNow - e.diedAt) / 800);
      const skeleton = (V.snap.tier ?? 1) === 1;
      if (!V.deathFx.has(e.id)) {
        V.deathFx.add(e.id);
        if (e.boss) F.addShake(10);
        if (!skeleton) {
          F.burst(e.x, e.y - 30 * s, ['#e8dcc4', '#b9ab92', '#7a6e5e', '#3a3040'], e.boss ? 40 : 16, e.boss ? 180 : 110, 0.8, 260, 3);
          if (e.boss) F.explosion(e.x, e.y - 40, 120, ['#ffe3a2', '#c17bff', '#7a2c9c', '#1a0a24']);
        }
      }
      if (skeleton) {
        TLR.monsterEffects.death(g, e.kind, e.dir, e.x, e.y, progress, s);
        return;
      }
      if (progress >= 1) return;
      fx.dissolve = progress;
    }
    const flash = V.flash[e.id] && V.now < V.flash[e.id] ? (V.flash[e.id] - V.now) / 110 * 0.65 : 0; if (flash) fx.flash = flash;
    if (e.slowed) { fx.tint = '#7dc4ff'; fx.tintA = 0.35; }
    disc(g, e.x, e.y, 24 * s * (e.boss ? 1.4 : 1), '#000', 0.38, 0.32);
    if (e.taunted) ring(g, e.x, e.y, 24 * s, 9 * s, '#ff8a5a', 2, 0.6);
    let mode = 'idle', tt = t + (e.kind * 0.37);
    if (act && (act.type === 'attack' || act.type === 'cast') && el < act.dur / 1000) { mode = 'attack'; tt = el / (act.dur / 1000); }
    else if (act && act.type === 'charge') { mode = el < 0.7 ? 'attack' : 'walk'; tt = el < 0.7 ? 0.15 : t * 2; }
    else if (e.moving) mode = 'walk';
    if (act && act.type === 'cast' && el < act.dur / 1000) { glow(g, e.x, e.y - 50 * s, 60 * s, e.boss ? '190,90,255' : '160,120,255', 0.6 + 0.3 * Math.sin(t * 20)); }
    S.monster(g, e.kind, mode, e.dir, tt, e.x, e.y, s, fx);
    if (!e.dead && !(act && act.type === 'spawn' && el < 0.9)) {
      if (!e.boss) { hpBar(g, e.x, e.y - 86 * s, 34, e.hp / e.maxHp, '#ff4a5a'); }
      V.hit.push({ type: 'enemy', id: e.id, x: e.x - 30 * s * (e.boss ? 1.3 : 1), y: e.y - 92 * s, w: 60 * s * (e.boss ? 1.3 : 1), h: 96 * s });
    }
  }

  function drawProj(g, q, x, y, t) {
    const ang = Math.atan2(q.vy, q.vx), c = Math.cos(ang), s = Math.sin(ang);
    switch (q.kind) {
      case 'arrow': line(g, x - c * 16, y - s * 16, x, y, '#d8c49a', 2); px(g, x - 2, y - 2, '#ffffff', 4, 4); line(g, x - c * 16, y - s * 16, x - c * 12, y - s * 12, '#aef568', 3); break;
      case 'earrow': line(g, x - c * 14, y - s * 14, x, y, '#e8dcc4', 2); px(g, x - 2, y - 2, '#ff5a5a', 4, 4); break;
      case 'orb': glow(g, x, y, 22, '209,138,255', 1); disc(g, x, y, 6, '#d18aff'); disc(g, x, y, 3, '#fff'); for (let i = 1; i < 4; i++) px(g, x - c * i * 6, y - s * i * 6, '#c27bff', 3, 3, 1 - i / 4); break;
      case 'fire': glow(g, x, y, 36, '255,140,60', 1); disc(g, x, y, 10, '#ff5c2e'); disc(g, x + c * 2, y + s * 2, 6, '#ffb347'); disc(g, x + c * 3, y + s * 3, 3, '#fff3c4'); for (let i = 1; i < 6; i++) px(g, x - c * i * 6 + Math.sin(t * 40 + i) * 2, y - s * i * 6, i % 2 ? '#ff7b2e' : '#ffd35a', 4, 4, 1 - i / 6); break;
      case 'ice': g.save(); g.translate(x, y); g.rotate(ang); g.fillStyle = '#bfe8ff'; g.fillRect(-14, -2, 22, 4); g.fillStyle = '#fff'; g.fillRect(-6, -1, 14, 2); g.fillStyle = '#7dc4ff'; g.fillRect(6, -3, 4, 6); g.restore(); glow(g, x, y, 22, '150,210,255', 0.8); break;
      case 'bomb': disc(g, x, y, 7, '#2a2230'); px(g, x - 1, y - 9, '#ffad42', 2, 3); glow(g, x, y - 8, 12, '255,170,60', 1); break;
      case 'wave': g.save(); g.translate(x, y); g.rotate(ang); for (let i = -6; i <= 6; i++) { const yy = i * 4, xx = -Math.abs(i) * 1.4; g.fillStyle = Math.abs(i) < 3 ? '#ffffff' : '#ffb0b8'; g.fillRect(Math.round(xx), Math.round(yy), 5, 4); } g.restore(); glow(g, x, y, 30, '255,120,130', 0.7); break;
      case 'dark': glow(g, x, y, 20, '140,60,200', 1); disc(g, x, y, 6, '#4a1d6a'); disc(g, x, y, 3, '#c27bff'); break;
      case 'soul': glow(g, x, y, 18, '120,255,200', 0.9); disc(g, x, y, 5, '#bfffe0'); for (let i = 1; i < 5; i++) px(g, x - c * i * 5, y - s * i * 5 + Math.sin(t * 20 + i) * 2, '#7dffc4', 3, 3, 1 - i / 5); break;
      case 'cannon': glow(g, x, y, 50, '220,120,255', 1); disc(g, x, y, 16, '#5a1d7a'); disc(g, x, y, 10, '#c27bff'); disc(g, x, y, 5, '#ffe3a2'); for (let i = 1; i < 7; i++) px(g, x - c * i * 8 + Math.sin(t * 30 + i) * 3, y - s * i * 8, i % 2 ? '#c27bff' : '#ffe3a2', 4, 4, 1 - i / 7); break;
      default: disc(g, x, y, 4, '#fff');
    }
  }

  function drawCombo(g, snap, players, V, t, sNow) {
    const c = snap.combo; if (!c) return;
    const el = (sNow - c.t0) / 1000; const tank = players.find(p => p.id === c.ownerId) || { x: c.cx, y: c.cy };
    const cx = tank.x, cy = tank.y; const core = { x: cx + 40, y: cy - 110 };
    const ward = el < 0.6 ? ease(el / 0.6) : el > 3.8 ? 1 - ease((el - 3.8) / 0.8) : 1;
    // 절대방어 돔
    if (ward > 0) { g.save(); g.globalAlpha = 0.18 * ward; g.fillStyle = '#609cff'; g.beginPath(); g.ellipse(cx, cy - 20, 170 * ward, 120 * ward, 0, Math.PI, 0); g.lineTo(cx + 170 * ward, cy + 30); g.ellipse(cx, cy + 30, 170 * ward, 40 * ward, 0, 0, Math.PI); g.fill(); g.restore(); ring(g, cx, cy + 10, 170 * ward, 52 * ward, '#92d8ff', 2, 0.8 * ward); for (let i = 0; i < 18; i++) { const an = Math.PI + i / 17 * Math.PI; px(g, cx + Math.cos(an) * 170 * ward - 1, cy - 20 + Math.sin(an) * 120 * ward, '#cfeaff', 3, 3, 0.7 * ward); } }
    // 4인 마력 결속
    if (el > 0.8 && el < 3.6) {
      const pw = clamp((el - 0.8) / 1.4);
      players.filter(p => !p.dead && p.classId).forEach(p => { const col = D.CLASSES[p.classId].color; for (let j = 0; j <= 20; j++) { const k = j / 20; if (k > pw) break; const x = p.x + (core.x - p.x) * k, y = p.y - 36 + (core.y - p.y + 36) * k - Math.sin(k * Math.PI) * 30 + Math.sin(t * 20 + j) * 2; px(g, x, y, col, 3, 3, 0.9); } });
      glow(g, core.x, core.y, 30 + pw * 60, '255,225,160', 1); ring(g, core.x, core.y, 6 + pw * 16, 6 + pw * 16, '#fff3c4', 2, 1); disc(g, core.x, core.y, 4 + pw * 6, '#fff');
    }
    // 광선
    if (c.phase === 'fire' && el > 2.4 && el < 3.6 && c.tx != null) {
      const k = clamp((el - 2.4) / 0.25), fade = clamp((3.6 - el) / 0.3); const ex = core.x + (c.tx - core.x) * k, ey = core.y + (c.ty - 40 - core.y) * k;
      const w = 10 * fade; const cols = ['#b58bff', '#ffad59', '#fff3c4', '#ffffff'];
      cols.forEach((cc, i) => line(g, core.x, core.y, ex, ey, cc, Math.max(1, w * (1 - i * 0.24)), fade));
      glow(g, ex, ey, 80, '255,200,140', fade); F.addShake(4);
      if (V.comboBoom !== c.comboId && el > 3.25) { V.comboBoom = c.comboId; F.explosion(c.tx, c.ty - 20, 150, ['#ffffff', '#ffe3a2', '#c17bff', '#3a1a5a']); F.addShake(12); }
    }
    if (el < 2.4) { // 컷인 문구
      g.save(); g.globalAlpha = clamp(el / 0.3) * clamp((2.4 - el) / 0.3); g.font = '900 26px system-ui'; g.textAlign = 'center'; g.lineWidth = 6; g.strokeStyle = '#120d18'; g.strokeText('합동 필살기 · 결속의 대섬광', W / 2, 200); g.fillStyle = '#ffe3a2'; g.fillText('합동 필살기 · 결속의 대섬광', W / 2, 200); g.restore();
    }
  }

  TLR.world = { render, W, H };
})();
