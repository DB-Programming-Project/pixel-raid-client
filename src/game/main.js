/* THE LAST RAID · 클라이언트 진입점
 * 화면 전환(타이틀→로비→게임) · 서버 이벤트 → 연출 · 입력 → 서버 명령 · 렌더 루프
 */
(function () {
  const D = TLR.DATA, S = TLR.sprites, F = TLR.fx, H = TLR.hud, CFG = TLR.CONFIG;
  const $ = id => document.getElementById(id);
  const qs = new URLSearchParams(location.search); const DEBUG = CFG.DEBUG || qs.has('debug');
  const cv = $('cv'), g = cv.getContext('2d'); g.imageSmoothingEnabled = false;

  let onlineCards = null;
  let T = null, meId = null, lastStatus = null, lastBanner = 0, mouse = { x: 480, y: 300 }, hover = null, lastRun = null;
  const V = {
    snap: null, prev: null, recvAt: 0, prevRecvAt: 0, meId: null, now: 0, serverNow: 0, alpha: 1,
    flash: {}, trails: {}, chestAnim: {}, fired: new Set(), deathFx: new Set(), hit: [], awakening: {}, face: {},
    visualClass(p) {
      const aw = V.awakening[p.id]; if (!aw) return { cls: p.classId };
      const k = (V.now - aw.t0) / 1000;
      if (k < 1.9) return { cls: null, overlay: k > 1.45 ? (gg, pp) => F.glow(gg, pp.x, pp.y - 30, 70, '255,255,255', (k - 1.45) * 2) : null };
      if (k < 2.25) return { cls: null, dissolve: (k - 1.9) / 0.35 };
      if (k < 2.75) return { cls: aw.cls, dissolve: Math.max(0, 1 - (k - 2.25) / 0.45) };
      delete V.awakening[p.id]; return { cls: p.classId };
    },
    faceX(p) { if (p.dir === 'left') V.face[p.id] = -1; else if (p.dir === 'right') V.face[p.id] = 1; return V.face[p.id] || 1; },
  };
  const pos = id => { const s = V.snap; if (!s) return null; return s.players.find(p => p.id === id) || s.enemies.find(e => e.id === id); };

  // ───────── 화면 ─────────
  function screen(id) { document.querySelectorAll('.screen').forEach(s => s.classList.toggle('active', s.id === 'screen-' + id)); }

  // ───────── 부팅 ─────────
  S.load(p => { $('loadbar').style.width = (p * 100) + '%'; }).then(() => {
    $('loading').hidden = true; $('loginForm').hidden = false; $('nick').value = localStorage.getItem('tlr.nick') || ''; $('nick').focus();
    const onlineMode = $('onlineMode'), onlineInput = onlineMode.querySelector('input');
    const showOnlineAvailability = () => {
      onlineMode.classList.toggle('disabled', !CFG.SERVER_URL);
      onlineInput.disabled = !CFG.SERVER_URL;
      if (CFG.SERVER_URL) $('onlineHint').textContent = new URL(CFG.SERVER_URL, location.href).host;
    };
    showOnlineAvailability();
    void CFG.detectLocalServer().then(showOnlineAvailability);
  }).catch(e => { $('loadtxt').textContent = e.message + ' — index.html 과 assets 폴더가 같은 위치에 있는지 확인하세요.'; });
  document.querySelectorAll('input[name=mode]').forEach(r => r.onchange = () => { $('onlineFields').hidden = r.value !== 'online' || !r.checked; });
  $('nick').onkeydown = e => { if (e.key === 'Enter') $('btnEnter').click(); };
  $('btnEnter').onclick = async () => {
    const nick = ($('nick').value || '').trim() || '모험가'; try { localStorage.setItem('tlr.nick', nick); } catch (e) { }
    const mode = document.querySelector('input[name=mode]:checked').value;
    $('btnEnter').disabled = true; $('loginErr').textContent = '';
    try {
      T = mode === 'online'
        ? await TLR.net.createOnline({ serverUrl: CFG.SERVER_URL, token: $('accessToken').value, roomCode: $('roomCodeIn').value.trim() })
        : await TLR.net.createLocal(nick);
      meId = V.meId = T.playerId; $('roomCode').textContent = T.roomCode;
      $('btnBots').hidden = T.mode === 'online'; screen('lobby'); wire();
      if (T.mode === 'local') T.api.fillBots();
    } catch (e) { $('loginErr').textContent = e.message; } finally { $('btnEnter').disabled = false; }
  };

  // ───────── 로비 ─────────
  function portrait(c, i) { const pg = c.getContext('2d'); pg.imageSmoothingEnabled = false; pg.clearRect(0, 0, 96, 88); S.novice(pg, 'idle', 'down', i * 0.3, 44, 80, 1); }
  $('btnBots').onclick = () => T.api.fillBots();
  $('btnReady').onclick = () => { const me = lastRun && lastRun.players.find(p => p.id === meId); T.send('ready', { ready: !(me && me.ready) }); };
  $('btnStart').onclick = () => T.send('start_run', {});

  // ───────── 서버 이벤트 ─────────
  function wire() {
    T.on('run_state', s => {
      lastRun = s;
      if (s.status === 'LOBBY' || s.status === 'READY') H.lobby(s, meId, portrait);
    });
    T.on('snapshot', s => {
      if (V.snap?.attemptId !== s.attemptId) V.deathFx.clear();
      V.prev = V.snap; V.prevRecvAt = V.recvAt; V.snap = s; V.recvAt = performance.now();
      if (s.status !== lastStatus) onStatus(s.status, lastStatus); lastStatus = s.status;
      if (T.mode === 'online') {
        const combo = s.comboInput;
        const progress = combo?.players.find(player => player.userId === meId)?.count ?? 0;
        const key = combo?.keys[progress];
        $('comboHint').hidden = !combo;
        $('comboHint').textContent = key ? `합동 필살기 · 다음 키 ${key} · ${(combo.deadlineMs / 1000).toFixed(1)}초` : '팀원 입력 대기 중';
        const cards = s.cards ? JSON.stringify(s.cards) : null;
        if (cards !== onlineCards) {
          onlineCards = cards;
          if (cards) H.onlineAugment(s.cards, (index, slot) => T.api.pickCard(index, slot));
          else H.show('augmentModal', false);
        }
      }
      if (s.banner && s.banner.t0 !== lastBanner) { lastBanner = s.banner.t0; H.banner(s.banner.text, s.banner.sub); }
    });
    T.on('damage', d => {
      if (!(V.flash[d.targetId] > performance.now() - 60)) V.flash[d.targetId] = performance.now() + 110;
      const enemy = d.targetType === 'enemy';
      if (d.heal) { F.text(d.x, d.y - 40, '+' + d.amount, '#7dff9a', 12); return; }
      if (d.blocked) { F.text(d.x, d.y - 46, '막음', '#92d8ff', 12); return; }
      const mine = d.sourceId === meId;
      if (enemy) F.text(d.x, d.y - 52, (d.crit ? '치명! ' : '') + d.amount, d.crit ? '#ffd35a' : mine ? '#ffffff' : '#d8d2e6', d.crit ? 17 : mine ? 14 : 12);
      else F.text(d.x, d.y - 46, '-' + d.amount, d.targetId === meId ? '#ff5a6a' : '#ff9aa6', d.targetId === meId ? 15 : 12);
      const src = d.sourceId && pos(d.sourceId);
      const ang = src ? Math.atan2(d.y - src.y, d.x - src.x) : 0;
      if (d.kind === 'slash' || d.kind === 'assassin' || d.kind === 'heavy' || d.kind === 'lord') F.slash(d.x, d.y - 30, ang, enemy ? '#ffb0b8' : '#ff5a6a', d.kind === 'lord' ? 44 : 30);
      else F.hit(d.x + (Math.random() - 0.5) * 10, d.y - 32, enemy ? '#ffe3a2' : '#ff5a6a');
      if (d.targetId === meId) F.addShake(3);
      if (d.crit) F.addShake(2);
    });
    T.on('skill_cast', c => onSkillFx(c));
    T.on('enemy_skill', e => {
      const m = D.MONSTERS[e.kind];
      if (e.name) {
        F.label(e.x, e.y - (m.boss ? 150 : 96), e.name, m.boss ? '#ff9ad0' : '#ffb0b8', m.boss ? 1.8 : 1.3);
        if (m.boss) F.addShake(3);
      }
      const active = () => V.snap && V.snap.attemptId === e.attemptId && V.snap.status !== 'FAILED' && (!e.isActive || e.isActive());
      TLR.monsterEffects.cast(e, active);
    });
    T.on('projectile', shot => {
      if (shot.duration <= 0) return;
      const { x, y, dx, dy, style, impact } = shot;
      const color = style === 'fire' ? '#ff974a' : style === 'arcane' ? '#b6a0ff' : '#ffe8bf';
      F.add(shot.duration + (impact ? 0.22 : 0), (gg, _, elapsed) => {
        if (elapsed >= shot.duration && impact) {
          const fade = 1 - (elapsed - shot.duration) / 0.22;
          F.ring(gg, x + dx, y + dy - 15, Math.max(5, impact * (1 - fade)), impact * 0.45, color, 3, fade);
          return;
        }
        const progress = Math.min(1, elapsed / shot.duration);
        const sx = x + dx * progress, sy = y + dy * progress - 15;
        if (style === 'arrow') {
          const length = Math.hypot(dx, dy) || 1;
          F.line(gg, sx - 23 * dx / length, sy - 23 * dy / length, sx, sy, color, 3);
        } else if (style === 'fire' || style === 'arcane') {
          F.disc(gg, sx, sy, style === 'fire' ? 9 : 5, color, 0.85);
        }
        F.px(gg, sx - 3, sy - 2, '#fff0cc', 6, 4);
      });
    });
    T.on('fx', f => {
      if (f.kind === 'explode') { const pal = f.style === 'cannon' ? ['#ffe3a2', '#c27bff', '#6a2a9c', '#2a0a3a'] : f.style === 'ice' ? ['#fff', '#bfe8ff', '#7dc4ff', '#2f6fb8'] : undefined; F.explosion(f.x, f.y, f.r || 60, pal); }
      if (f.kind === 'blink') { F.smoke(f.x, f.y - 20, '#2a1a3a'); F.smoke(f.x2, f.y2 - 20, '#2a1a3a'); }
    });
    T.on('stage_cleared', c => { H.banner('STAGE CLEAR', { CLASS: '무지갯빛 직업 상자가 나타났다!', ITEM: '보상 상자가 나타났다!', AUGMENT: '해골 군주 처치! 전원 레벨 업' }[c.rewardType], 1800); });
    T.on('stage_failed', () => { });
    T.on('reward_claimed', r => onReward(r));
    T.on('level_up', l => l.players.forEach(p => { const q = pos(p.id); if (q) F.levelUp(q.x, q.y); }));
    T.on('augment_ready', o => { if (o.playerId !== meId) return; setTimeout(() => H.augment(o, opt => T.api.selectAugment(o.offerId, opt.optionId)), 1400); });
    T.on('skill_changed', s => { const sk = D.SKILLS[s.skillId]; const p = pos(s.playerId); if (s.playerId === meId) H.toast(`${s.isEvolved ? '진화' : '새 스킬'}: [${s.slot}] ${s.isEvolved ? sk.evo : sk.name}`, 'gold'); else if (p) H.chat('', `${p.nick} 님이 [${s.isEvolved ? sk.evo : sk.name}] 을(를) 선택했습니다.`, true); });
    T.on('combo_started', () => { H.toast('절대방어 전개! 결속의 대섬광 발동', 'gold'); });
    T.on('combo_resolved', result => H.toast(result.success ? '결속의 대섬광 성공!' : '합동 필살기 실패', result.success ? 'gold' : 'err'));
    T.on('game_over', () => H.banner('레이드 종료', '다시 시작하려면 새로고침하세요.', 5000));
    T.on('chat', c => H.chat(c.nick, c.message));
    T.on('error', e => { if (['TOO_FAR', 'CLASS_MISMATCH', 'COOLDOWN', 'NO_MP', 'SLOT_INVALID', 'GAUGE', 'INVALID_STATE', 'NOT_HOST', 'REWARD_PENDING', 'BUSY', 'RATE_LIMIT', 'BAD_REQUEST', 'COMBO_KEY_INVALID', 'COMBO_INACTIVE', 'STAGE_DRAFT', 'NO_MANA'].includes(e.code) && e.req !== 'move' && e.req !== 'basic_attack') H.toast(e.message, 'err'); });
  }

  function onStatus(st, prev) {
    if (st === 'LOBBY') return;
    if (!prev || prev === 'LOBBY' || prev === 'READY') { screen('game'); H.buildBar(slot => castAtMouse(slot)); H.chat('', '레이드 시작! 우클릭 이동, 좌클릭 공격 · H 키로 조작법', true); }
    H.show('failOverlay', st === 'FAILED');
    if (st === 'FAILED') { $('failSub').textContent = `STAGE ${V.snap.tier || 1}-${V.snap.stageNo} 에서 전멸했습니다.`; $('btnRetry').disabled = V.snap.hostId !== meId; }
    if (st === 'COMPLETED') setTimeout(() => H.result(V.snap, meId), 900);
  }

  // ───────── 연출: 스킬 ─────────
  function onSkillFx(c) {
    const s = D.SKILLS[c.skillId]; const name = c.evolved ? s.evo : s.name; const col = D.CLASSES[c.cls].color;
    const caster = () => pos(c.casterId) || c;
    F.label(c.x, c.y - 84, name, col, 1.1);
    const ang = Math.atan2(c.targetY - c.y, c.targetX - c.x);
    switch (s.type) {
      case 'spin': {
        const rad = s.radius * (c.evolved ? 1.25 : 1), dur = s.ticks > 1 ? 0.9 : 0.4;
        if (s.ticks === 1) { setTimeout(() => { const p = caster(); F.shockRing(p.x, p.y, rad, '#c9b8a0', 0.5, 4); F.burst(p.x, p.y, ['#9c8a7a', '#c9b8a0'], 18, 150, 0.5); F.addShake(4); }, 250); break; }
        F.add(dur, (gg, k, t) => { const p = caster(); for (let i = 0; i < 3; i++) { const a = t * 18 + i * 2.09; for (let j = 0; j < 8; j++) { const aa = a - j * 0.09; F.px(gg, p.x + Math.cos(aa) * rad * 0.8, p.y - 20 + Math.sin(aa) * rad * 0.35, j < 2 ? '#fff' : col, 3, 3, (1 - j / 8) * (1 - k * 0.5)); } } });
        break;
      }
      case 'cone': setTimeout(() => { const p = caster(); F.slash(p.x + Math.cos(ang) * 30, p.y - 26 + Math.sin(ang) * 20, ang, '#9fd8ff', s.radius * (c.evolved ? 1.3 : 1), 0.3); F.addShake(3); }, 200); break;
      case 'dash': F.add(0.35, (gg, k) => { const p = caster(); F.line(gg, c.x, c.y - 26, p.x, p.y - 26, '#ffffff', 3 * (1 - k), 1 - k); F.line(gg, c.x, c.y - 30, p.x, p.y - 30, col, 2, 1 - k); }); break;
      case 'taunt': for (let i = 0; i < 3; i++) setTimeout(() => { const p = caster(); F.shockRing(p.x, p.y, s.radius, '#ff8a5a', 0.5, 3); }, i * 140); break;
      case 'shield_party': (V.snap ? V.snap.players : []).forEach(p => F.shockRing(p.x, p.y, 60, '#92d8ff', 0.6, 3)); F.addShake(3); break;
      case 'heal_zone': F.burst(c.x, c.y - 40, ['#7dff9a', '#c9ffd6', '#fff'], 10, 80, 0.5); break;
      case 'leap_back': F.smoke(c.x, c.y, '#5a4a3e', 6); break;
      case 'rain': if (s.ult) { H.banner(name, `${(pos(c.casterId) || {}).nick || ''} 의 궁극기`, 1100); F.addShake(3); } break;
      case 'projectile': case 'fan': case 'wave': F.burst(c.x + Math.cos(ang) * 20, c.y - 26 + Math.sin(ang) * 20, ['#fff', col], 6, 60, 0.25, 0); break;
    }
  }

  // ───────── 연출: 보상 ─────────
  function onReward(r) {
    const chest = V.snap && V.snap.chests.find(c => c.rewardId === r.rewardId);
    const cx = chest ? chest.x : 480, cy = chest ? chest.y : 330; const now = performance.now();
    if (chest) V.chestAnim[chest.id] = { t0: now };
    const opener = pos(r.openedBy), rec = pos(r.recipientId);
    if (r.kind === 'CLASS') {
      const cls = r.classCode || D.CLASS_BY_ID[r.classId]; const C = D.CLASSES[cls];
      V.awakening[r.recipientId] = { t0: now + 0, cls };
      F.burst(cx, cy - 30, F.RAINBOW, 30, 160, 0.8, 120, 3); F.addShake(3);
      setTimeout(() => F.pillar(cx, cy - 10, '#ffd9ff', '255,200,255', 1.0), 600);
      setTimeout(() => F.add(0.95, (gg, k) => { const p = pos(r.recipientId) || { x: cx, y: cy }; for (let i = 0; i < 26; i++) { const u = Math.max(0, Math.min(1, k * 1.3 - i * 0.012)); const x = cx + (p.x - cx) * u + Math.sin(u * 12 + i) * 6, y = cy - 40 + (p.y - 40 - cy + 40) * u - Math.sin(u * Math.PI) * 70; F.px(gg, x, y, F.RAINBOW[i % 8], i % 5 ? 2 : 4, i % 5 ? 2 : 4, 1 - k * 0.3); } }), 700);
      setTimeout(() => { const p = pos(r.recipientId); if (p) { F.pillar(p.x, p.y, C.color, '255,255,255', 1.3); F.addShake(5); } }, 1500);
      setTimeout(() => { const p = pos(r.recipientId); if (p) { F.burst(p.x, p.y - 40, [C.color, '#fff', '#ffe3a2'], 34, 170, 0.8, 100, 3); F.text(p.x, p.y - 80, C.name + ' 각성!', C.color, 18, { dur: 1.8 }); } H.toast(`${rec ? rec.nick : '?'} → ${C.name} 각성!${opener && opener.id !== r.recipientId ? ` (상자: ${opener.nick})` : ''}`, 'gold'); if (r.recipientId === meId) H.banner(C.name + ' 각성!', T.mode === 'online' ? '스킬이 해금되었습니다' : 'Q · W 스킬이 해금되었습니다', 2000); }, 2300);
    } else if (r.kind === 'ITEM') {
      const item = D.ITEM_BY_ID[r.itemId]; const R = D.RARITY[item.rarity];
      F.burst(cx, cy - 30, ['#ffe3a2', '#ffad42', R.color], 22, 140, 0.7, 140, 3);
      setTimeout(() => { F.pillar(cx, cy - 10, R.color, '255,220,150', 0.9); const p = pos(r.recipientId); if (p) F.text(p.x, p.y - 82, item.name, R.color, 14, { dur: 1.8 }); H.toast(`${rec ? rec.nick : '?'} 님이 ${item.name} [${R.name}] 획득`, 'gold'); }, 750);
      if (r.recipientId === meId) setTimeout(() => { const me = pos(meId); H.itemModal(item, me && me.weapon ? D.ITEM_BY_ID[me.weapon] : null, () => T.api.equip(r.inventoryId).then(() => H.toast('장착 완료: ' + item.name, 'gold')).catch(err => H.toast(err.message, 'err'))); }, 1300);
    }
  }

  // ───────── 입력 ─────────
  function toWorld(e) { const r = cv.getBoundingClientRect(); return { x: (e.clientX - r.left) * 960 / r.width, y: (e.clientY - r.top) * 540 / r.height }; }
  function hitTest(p) { for (let i = V.hit.length - 1; i >= 0; i--) { const h = V.hit[i]; if (p.x >= h.x && p.x <= h.x + h.w && p.y >= h.y && p.y <= h.y + h.h && h.type !== 'player') return h; } return null; }
  function movePing(x, y) { F.add(0.58, (gg, k) => { const d = 22 * (1 - F.ease(k)); [[0, -1], [0, 1], [-1, 0], [1, 0]].forEach(([dx, dy]) => { const ax = x + dx * d, ay = y + dy * d * 0.55; F.px(gg, ax - 2, ay - 2, '#59e36b', 4, 4, 1 - k); F.px(gg, ax - dx * 4 - 1, ay - dy * 3 - 1, '#b6ffbf', 2, 2, 1 - k); }); }, 'under'); }
  cv.addEventListener('contextmenu', e => e.preventDefault());
  let lastPointer;
  document.addEventListener('mousemove', e => {
    lastPointer = { clientX: e.clientX, clientY: e.clientY };
    if (e.target === cv) mouse = toWorld(lastPointer);
  });
  cv.addEventListener('mousedown', e => {
    if (!V.snap) return; const p = toWorld(e); const h = hitTest(p);
    if (e.button === 2) {
      if (h && h.type === 'chest') return openChest(h.id);
      if (h && h.type === 'portal' && T.mode === 'online') return T.send('advance');
      const tx = h && h.type === 'portal' ? V.snap.portal.x : p.x, ty = h && h.type === 'portal' ? V.snap.portal.y : p.y;
      T.send('move', { x: Math.round(tx), y: Math.round(ty) }); movePing(tx, Math.max(150, ty));
    } else if (e.button === 0) {
      if (h && h.type === 'enemy') T.send('basic_attack', { targetId: h.id });
      else if (h && h.type === 'chest') openChest(h.id);
      else if (h && h.type === 'portal' && T.mode === 'online') T.send('advance');
      else if (h && h.type === 'portal') { T.send('move', { x: V.snap.portal.x, y: V.snap.portal.y }); movePing(V.snap.portal.x, V.snap.portal.y); }
    }
  });
  function openChest(id) { const c = V.snap.chests.find(q => q.id === id); if (!c || c.opened) return; T.api.openReward(c.rewardId, c.id); }
  function castAtMouse(slot) {
    const pointer = lastPointer && toWorld(lastPointer);
    const aim = pointer && pointer.x >= 0 && pointer.x <= 960 && pointer.y >= 0 && pointer.y <= 540 ? pointer : mouse;
    T.send('cast_skill', { slot, targetX: Math.round(aim.x), targetY: Math.round(aim.y) });
  }
  document.addEventListener('keydown', e => {
    if (!$('screen-game').classList.contains('active')) return;
    if (document.activeElement === $('chatIn')) { if (e.key === 'Enter') { const m = $('chatIn').value; if (m.trim()) T.send('chat', { message: m }); $('chatIn').value = ''; $('chatIn').blur(); } if (e.key === 'Escape') $('chatIn').blur(); return; }
    const code = e.code;
    if (T.mode === 'online' && V.snap?.comboInput && ['KeyQ', 'KeyW', 'KeyE', 'KeyR', 'KeyG'].includes(code)) {
      if (!e.repeat) T.send('combo_input', { comboId: V.snap.comboInput.comboId, key: code.slice(3) });
      e.preventDefault();
      return;
    }
    if (code === 'KeyQ' || code === 'KeyW' || code === 'KeyE' || code === 'KeyR') { castAtMouse(code.slice(3)); e.preventDefault(); }
    else if (code === 'KeyG' && !e.repeat) T.send('combo_start', {});
    else if (code === 'KeyI') toggleInv();
    else if (code === 'KeyH' || e.key === 'F1') { e.preventDefault(); H.show('helpPanel', $('helpPanel').hidden); }
    else if (e.key === 'Enter') { e.preventDefault(); $('chatIn').focus(); }
    else if (e.key === 'Escape') ['invPanel', 'helpPanel'].forEach(id => H.show(id, false));
    else if (e.key === 'F9' && DEBUG && T.mode === 'local') { e.preventDefault(); const sv = T.server; sv.run.enemies.forEach(en => { if (!en.dead) { en.spawnAt = 0; sv.killEnemy(en, null); en.diedAt -= 600; } }); }
    else if (e.key === 'F8' && DEBUG && T.mode === 'local') { T.server.run.gauge = 100; }
  });
  function equipFromInv(id) {
    T.api.equip(id).then(() => { H.toast('장착 완료', 'gold'); setTimeout(renderInventory, 120); })
      .catch(err => H.toast(err.message, 'err'));
  }
  function renderInventory() {
    const player = pos(meId);
    H.inventory(player, equipFromInv);
    if (T.mode === 'online') H.onlineSlots(player?.ownedSkills || [], V.snap?.status === 'REWARD', async (id, slot) => {
      await T.api.assignSkill(id, slot);
      setTimeout(renderInventory, 120);
    });
  }
  function toggleInv() { const on = $('invPanel').hidden; if (on) renderInventory(); H.show('invPanel', on); }
  $('btnInv').onclick = toggleInv; $('btnHelp').onclick = () => H.show('helpPanel', $('helpPanel').hidden);
  document.querySelectorAll('[data-close]').forEach(b => b.onclick = () => H.show(b.dataset.close, false));
  $('slotG').onclick = () => T.send('combo_start', {});
  $('btnRetry').onclick = () => T.send('retry', {});
  $('btnAgain').onclick = () => location.reload();

  // ───────── 렌더 루프 ─────────
  let last = performance.now(), hudT = 0;
  function frame(now) {
    const dt = Math.min(0.05, (now - last) / 1000); last = now; V.now = now;
    if (V.snap && $('screen-game').classList.contains('active')) {
      const span = (V.recvAt - V.prevRecvAt) || 50; V.alpha = Math.max(0, Math.min(1, (now - V.recvAt) / span));
      V.serverNow = V.snap.serverTime + (now - V.recvAt);
      // 대시 잔상
      V.snap.players.forEach(p => { const a = p.action; const s = a && a.skillId && D.SKILLS[a.skillId]; const tr = V.trails[p.id] = V.trails[p.id] || []; if (s && (s.type === 'dash' || s.type === 'leap_back') && V.serverNow - a.t0 < 380) { if (!tr.t || now - tr.t > 30) { tr.push({ x: p.x, y: p.y }); tr.t = now; if (tr.length > 5) tr.shift(); } } else if (tr.length) { if (now - (tr.t || 0) > 60) { tr.shift(); tr.t = now; } } });
      F.update(dt);
      TLR.world.render(g, V);
      hover = hitTest(mouse);
      cv.className = hover ? (hover.type === 'enemy' ? 'c-combat' : 'c-interact') : 'c-normal';
      hudT -= dt; if (hudT <= 0) { hudT = 0.08; H.update(V.snap, meId, V.awakening); }
    }
    requestAnimationFrame(frame);
  }
  requestAnimationFrame(frame);

  // 디버그 핸들 (개발용)
  window.TLR_DEBUG = { V, get T() { return T; } };
})();
