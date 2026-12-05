/* THE LAST RAID · LocalServer (브라우저 내장 "가짜 서버")
 *
 * 개발자 B(실시간 게임 서버) + A(저장 서비스)가 준비되기 전까지 프론트를 실제로 플레이/검증하기 위한 시뮬레이터.
 * - 서버 기능 정의서 07장 Socket.IO 이벤트 이름과 페이로드를 그대로 따름 (C→S: move, basic_attack, cast_skill, combo_start,
 *   ready, start_run, advance, retry, chat / S→C: snapshot, damage, skill_cast, stage_cleared, stage_failed, run_state,
 *   reward_claimed, level_up, augment_ready, skill_changed, combo_started, combo_resolved, chat, ack, error)
 * - REST 대응(06장): openReward(=POST /runs/{runId}/rewards/{rewardId}/open), equip, selectAugment
 * - 서버 권위(authoritative): 피해·보상·직업 추첨은 전부 여기서 결정, 클라이언트는 결과만 렌더.
 * - 'fx' 이벤트는 연출 전용 [제안 이벤트] (실서버 합의 필요)
 * - 3명의 AI 동료(bot)는 오프라인 테스트용. 실서버에서는 실제 플레이어.
 */
(function () {
  const D = TLR.DATA, W = D.WORLD;
  const TICK = 50; // 20Hz (정의서 권장 10~20Hz)
  const rnd = (a, b) => a + Math.random() * (b - a);
  const pick = a => a[Math.floor(Math.random() * a.length)];
  const dist = (a, b) => Math.hypot(a.x - b.x, a.y - b.y);
  const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
  const dirOf = (dx, dy) => (Math.abs(dx) > Math.abs(dy) ? (dx < 0 ? 'left' : 'right') : (dy < 0 ? 'up' : 'down'));
  const segDist = (px, py, ax, ay, bx, by) => {
    const vx = bx - ax, vy = by - ay, l2 = vx * vx + vy * vy || 1;
    const t = clamp(((px - ax) * vx + (py - ay) * vy) / l2, 0, 1);
    return Math.hypot(px - (ax + vx * t), py - (ay + vy * t));
  };

  class LocalServer {
    constructor() {
      this.listeners = {};
      this.seq = 0; this.idc = 1; this.now = 0; this.timer = null;
      this.run = null;
    }
    // ───────── transport ─────────
    on(evt, fn) { (this.listeners[evt] = this.listeners[evt] || []).push(fn); }
    emitClient(evt, payload) {
      payload = Object.assign({ type: evt, eventSeq: String(++this.seq) }, payload);
      (this.listeners[evt] || []).forEach(fn => fn(payload));
      (this.listeners['*'] || []).forEach(fn => fn(evt, payload));
    }
    id(prefix) { return prefix + '-' + (this.idc++); }

    // ───────── REST 대응 (A 서비스) ─────────
    createRun(nickname) {
      const code = Math.random().toString(36).slice(2, 6).toUpperCase();
      this.run = {
        runId: String(1000 + Math.floor(Math.random() * 9000)), roomCode: code, status: 'LOBBY', version: 1,
        stageNo: 1, attemptId: null, hostId: null, players: [], enemies: [], projectiles: [], zones: [], chests: [],
        portal: null, gauge: 0, combo: null, reward: null, startedAt: 0, stageStart: 0, banner: null, augments: {},
        kills: 0,
      };
      const me = this.addPlayer(nickname, false);
      this.run.hostId = me.id; this.meId = me.id;
      this.start();
      return { runId: this.run.runId, roomCode: code, playerId: me.id };
    }
    addPlayer(nick, isBot) {
      const seat = this.run.players.length;
      const p = {
        id: String(2001 + seat), nick, isBot, seat, ready: isBot ? false : false, classId: null, level: 1,
        x: 150, y: 240 + seat * 70, tx: null, ty: null, dir: 'right', moving: false, targetId: null,
        hp: 1, maxHp: 1, mp: 0, maxMp: 0, atk: 1, dead: false, action: null, cds: { Q: 0, W: 0, E: 0, R: 0, A: 0 },
        skills: { Q: null, W: null, E: null, R: null }, evolved: {}, weapon: null, inventory: [], buffs: [],
        stats: { dmg: 0, kills: 0, deaths: 0, heal: 0 }, ai: { think: 0, chestWait: 0 },
      };
      this.run.players.push(p); this.recalc(p, true);
      return p;
    }
    fillBots() {
      const r = this.run; if (r.status !== 'LOBBY') return;
      const names = D.BOT_NAMES.slice().sort(() => Math.random() - 0.5);
      while (r.players.length < 4) {
        const b = this.addPlayer(names.pop() + ' (AI)', true);
        setTimeout(() => { b.ready = true; this.pushRunState(); }, 400 + Math.random() * 900);
      }
      this.pushRunState();
    }
    openReward(chestId, actorId) { return this.cmd(actorId, 'open_reward', { chestId }); }
    equip(playerId, inventoryId) { return this.cmd(playerId, 'equip', { inventoryId }); }
    selectAugment(playerId, offerId, optionId) { return this.cmd(playerId, 'augment_select', { offerId, optionId }); }

    // ───────── socket C→S ─────────
    send(evt, payload) { return this.cmd(this.meId, evt, payload || {}); }
    cmd(pid, evt, m) {
      const r = this.run; const p = r && r.players.find(q => q.id === pid);
      const err = (code, message) => { if (pid === this.meId) this.emitClient('error', { code, message, req: evt }); return { error: { code, message } }; };
      if (!p) return err('UNAUTHORIZED', '참가자가 아닙니다.');
      switch (evt) {
        case 'ready':
          if (r.status !== 'LOBBY') return err('INVALID_STATE', '대기실 상태가 아닙니다.');
          p.ready = !!m.ready; this.pushRunState(); return { ok: true };
        case 'start_run': {
          if (p.id !== r.hostId) return err('NOT_HOST', '방장만 시작할 수 있습니다.');
          if (r.players.length < 4) return err('INVALID_STATE', '4명이 모여야 시작할 수 있습니다.');
          if (!r.players.every(q => q.ready)) return err('INVALID_STATE', '모든 참가자가 준비해야 합니다.');
          r.status = 'READY'; this.pushRunState();
          r.startedAt = this.now; this.beginStage(1); return { ok: true };
        }
        case 'move':
          if (p.dead || !['COMBAT', 'REWARD'].includes(r.status)) return err('INVALID_STATE', '이동할 수 없습니다.');
          if (p.action && p.action.lock && this.now < p.action.t0 + p.action.dur) return { ok: false };
          if (p.action && !p.action.lock) p.action = null;
          p.tx = clamp(+m.x, W.minX, W.maxX); p.ty = clamp(+m.y, W.minY, W.maxY); p.targetId = null; p.chestId = null;
          return { ok: true };
        case 'basic_attack': {
          if (p.dead || r.status !== 'COMBAT') return err('INVALID_STATE', '공격할 수 없습니다.');
          const e = r.enemies.find(q => q.id === m.targetId && !q.dead);
          if (!e) return err('TARGET_NOT_FOUND', '대상이 없습니다.');
          p.targetId = e.id; p.tx = p.ty = null; return { ok: true };
        }
        case 'cast_skill': return this.castSkill(p, m.slot, +m.targetX, +m.targetY, err);
        case 'combo_start': return this.comboStart(p, err);
        case 'open_reward': {
          const c = r.chests.find(q => q.id === m.chestId);
          if (r.status !== 'REWARD' || !c) return err('INVALID_STATE', '열 수 있는 상자가 없습니다.');
          if (c.opened) return { ok: true, already: true, result: c.result };
          if (dist(p, c) > 120) { p.chestId = c.id; p.tx = c.x - 50; p.ty = c.y + 10; p.targetId = null; return { ok: true, moving: true }; }
          return this.claimReward(c, p);
        }
        case 'equip': {
          const inv = p.inventory.find(i => i.inventoryId === m.inventoryId);
          if (!inv) return err('NOT_OWNER', '내 아이템이 아닙니다.');
          p.inventory.forEach(i => (i.isEquipped = false)); inv.isEquipped = true; p.weapon = inv.itemId;
          this.recalc(p); r.version++; return { ok: true, inventoryId: inv.inventoryId, isEquipped: true };
        }
        case 'augment_select': {
          const off = r.augments[p.id];
          if (!off || off.offerId !== m.offerId || off.selected) return err('INVALID_STATE', '선택할 증강이 없습니다.');
          const o = off.options.find(x => x.optionId === m.optionId); if (!o) return err('INVALID_INPUT', '잘못된 선택');
          off.selected = o.optionId;
          if (o.kind === 'NEW') p.skills[o.slot] = o.skillId; else p.evolved[o.skillId] = true;
          this.emitClient('skill_changed', { playerId: p.id, skillId: o.skillId, slot: o.slot, isEvolved: o.kind === 'EVOLVE' });
          this.checkAugmentsDone(); return { ok: true, skillId: o.skillId, slot: o.slot };
        }
        case 'advance': {
          if (p.id !== r.hostId) return err('NOT_HOST', '방장만 다음 스테이지로 이동할 수 있습니다.');
          if (r.status !== 'REWARD' || !r.portal) return err('REWARD_PENDING', '보상을 먼저 확인하세요.');
          this.beginStage(r.stageNo + 1); return { ok: true };
        }
        case 'retry': {
          if (p.id !== r.hostId) return err('NOT_HOST', '방장만 재도전할 수 있습니다.');
          if (r.status !== 'FAILED') return err('INVALID_STATE', '재도전 상태가 아닙니다.');
          this.beginStage(r.stageNo, true); return { ok: true };
        }
        case 'chat': {
          const msg = String(m.message || '').slice(0, 80); if (!msg.trim()) return { ok: false };
          this.emitClient('chat', { playerId: p.id, nick: p.nick, message: msg }); if (!p.isBot) this.botReply(msg); return { ok: true };
        }
        case 'ping': this.emitClient('pong', { clientTime: m.clientTime, serverTime: this.now }); return { ok: true };
      }
      return err('INVALID_INPUT', '알 수 없는 명령');
    }

    // ───────── 스탯 ─────────
    recalc(p, full) {
      const base = p.classId ? D.CLASSES[p.classId] : D.NOVICE;
      const w = p.weapon ? D.ITEM_BY_ID[p.weapon].stats : {};
      const lv = 1 + D.LEVEL_SCALE * (p.level - 1);
      const oldMax = p.maxHp;
      p.maxHp = Math.round((base.hp + (w.hp || 0)) * lv);
      p.maxMp = base.mp; p.atk = (base.atk + (w.atk || 0) * 0.6) * lv;
      p.crit = 0.05 + (w.crit || 0) / 100; p.spd = (w.spd || 0) / 100; p.cdr = (w.cdr || 0) / 100; p.vamp = (w.vamp || 0) / 100;
      p.range = base.range; p.speed = base.speed;
      if (full) { p.hp = p.maxHp; p.mp = p.maxMp; } else if (oldMax) p.hp = Math.min(p.maxHp, p.hp + Math.max(0, p.maxHp - oldMax));
    }

    // ───────── 스테이지 ─────────
    beginStage(no, retry) {
      const r = this.run; const st = D.STAGES[no - 1];
      if (!st) { r.status = 'COMPLETED'; this.pushRunState(); return; }
      r.stageNo = no; r.attemptId = String(3000 + Math.floor(Math.random() * 6000));
      r.enemies = []; r.projectiles = []; r.zones = []; r.chests = []; r.portal = null; r.reward = null; r.combo = null;
      r.players.forEach((p, i) => {
        if (retry || p.dead) { p.dead = false; p.hp = p.maxHp; }
        if (retry) p.hp = p.maxHp;
        p.mp = p.maxMp; p.x = 120 + (i % 2) * 40; p.y = 250 + i * 62; p.tx = p.ty = null; p.targetId = null; p.action = null; p.buffs = [];
        p.dir = 'right'; p.cds = { Q: 0, W: 0, E: 0, R: 0, A: 0 };
      });
      let k = 0;
      st.spawn.forEach(([kind, n]) => { for (let i = 0; i < n; i++) this.spawnEnemy(kind, 640 + (k % 3) * 85 + rnd(-15, 15), 210 + ((k * 97) % 270) + rnd(-10, 10), 700 + k++ * 220); });
      if (st.main === 10) { const b = r.enemies.find(e => e.kind === 10); b.x = 760; b.y = 330; }
      r.status = 'COMBAT'; r.stageStart = this.now; r.version++;
      r.banner = { text: `STAGE 1-${no}`, sub: D.MONSTERS[st.main].name + (st.main === 10 ? ' · 보스' : ''), t0: this.now };
      this.pushRunState();
    }
    spawnEnemy(kind, x, y, delay = 0, summoned) {
      const m = D.MONSTERS[kind]; const r = this.run;
      const hpMul = m.boss ? 1 : 1; // 4인 기준 (임시)
      const e = {
        id: this.id('enemy'), kind, name: m.name, x, y, dir: 'left', hp: Math.round(m.hp * hpMul), maxHp: Math.round(m.hp * hpMul),
        atkCd: rnd(0.5, 1.5), skillCd: rnd(2, 4), action: { type: 'spawn', t0: this.now + delay, dur: 900 }, spawnAt: this.now + delay,
        dead: false, slowUntil: 0, tauntBy: null, tauntUntil: 0, moving: false, summoned: !!summoned, phase: 0, boss: !!m.boss,
      };
      r.enemies.push(e); return e;
    }

    // ───────── 메인 루프 ─────────
    start() { if (this.timer) return; this.now = performance.now(); this.timer = setInterval(() => this.tick(), TICK); }
    stop() { clearInterval(this.timer); this.timer = null; }
    tick() {
      const t = performance.now(); const dt = Math.min(0.1, (t - this.now) / 1000); this.now = t;
      const r = this.run; if (!r) return;
      if (['COMBAT', 'REWARD', 'FAILED', 'COMPLETED'].includes(r.status)) {
        r.players.forEach(p => this.updatePlayer(p, dt));
        if (r.status === 'COMBAT') {
          r.enemies.forEach(e => this.updateEnemy(e, dt));
          this.updateCombo(dt);
        }
        this.updateProjectiles(dt); this.updateZones(dt); this.separate();
        r.enemies = r.enemies.filter(e => !e.dead || this.now - e.diedAt < 900);
        if (r.status === 'COMBAT') this.checkStage();
        if (r.status === 'REWARD') this.updateReward(dt);
      }
      this.emitClient('snapshot', this.snapshot());
    }

    snapshot() {
      const r = this.run;
      const P = p => ({
        id: p.id, nick: p.nick, isBot: p.isBot, seat: p.seat, ready: p.ready, classId: p.classId, level: p.level,
        x: Math.round(p.x), y: Math.round(p.y), dir: p.dir, moving: p.moving, hp: Math.round(p.hp), maxHp: p.maxHp,
        mp: Math.round(p.mp), maxMp: p.maxMp, dead: p.dead, action: p.action, targetId: p.targetId, cds: Object.assign({}, p.cds),
        skills: Object.assign({}, p.skills), evolved: Object.assign({}, p.evolved), weapon: p.weapon, buffs: p.buffs.map(b => ({ k: b.k, until: b.until })),
        inventory: p.id === this.meId ? p.inventory.map(i => Object.assign({}, i)) : undefined, // 본인 전용 데이터 분리
        stats: p.stats, atk: Math.round(p.atk),
      });
      return {
        runId: r.runId, attemptId: r.attemptId, roomCode: r.roomCode, status: r.status, stageNo: r.stageNo, hostId: r.hostId,
        serverTime: this.now, version: String(r.version), gauge: Math.round(r.gauge), banner: r.banner, startedAt: r.startedAt,
        players: r.players.map(P),
        enemies: r.enemies.map(e => ({ id: e.id, kind: e.kind, name: e.name, x: Math.round(e.x), y: Math.round(e.y), dir: e.dir, hp: Math.max(0, Math.round(e.hp)), maxHp: e.maxHp, dead: e.dead, diedAt: e.diedAt, action: e.action, moving: e.moving, boss: e.boss, slowed: e.slowUntil > this.now, taunted: e.tauntUntil > this.now })),
        projectiles: r.projectiles.map(q => ({ id: q.id, x: Math.round(q.x), y: Math.round(q.y), vx: q.vx, vy: q.vy, kind: q.kind, team: q.team, r: q.r })),
        zones: r.zones.map(z => Object.assign({}, z, { hitSet: undefined })),
        chests: r.chests.map(c => ({ id: c.id, kind: c.kind, x: c.x, y: c.y, opened: c.opened, openedAt: c.openedAt })),
        portal: r.portal, combo: r.combo, kills: r.kills,
      };
    }
    pushRunState() {
      const r = this.run;
      this.emitClient('run_state', { runId: r.runId, status: r.status, stageNo: r.stageNo, attemptId: r.attemptId, version: String(++r.version), players: r.players.map(p => ({ id: p.id, nick: p.nick, ready: p.ready, isBot: p.isBot, seat: p.seat })), hostId: r.hostId, roomCode: r.roomCode });
    }

    // ───────── 플레이어 ─────────
    hasBuff(p, k) { return p.buffs.some(b => b.k === k && b.until > this.now); }
    updatePlayer(p, dt) {
      const r = this.run;
      p.buffs = p.buffs.filter(b => b.until > this.now);
      for (const k in p.cds) p.cds[k] = Math.max(0, p.cds[k] - dt);
      if (p.dead) { p.moving = false; return; }
      p.mp = Math.min(p.maxMp, p.mp + (p.classId === 'mage' ? 7 : 4) * dt);
      if (p.isBot) this.botThink(p, dt);
      // 진행 중인 행동
      const a = p.action;
      if (a && this.now >= a.t0 + a.dur) { p.action = null; if (a.after) a.after(); }
      if (p.action && p.action.update) p.action.update(dt);
      if (p.action && p.action.lock) { p.moving = false; return; }
      // 공격 대상 추적
      let goal = null;
      if (p.targetId) {
        const e = r.enemies.find(q => q.id === p.targetId && !q.dead);
        if (!e || r.status !== 'COMBAT') p.targetId = null;
        else {
          const d = dist(p, e); const reach = p.range + (e.boss ? 30 : 10);
          if (d > reach) goal = e; else { p.dir = dirOf(e.x - p.x, e.y - p.y); if (!p.action) this.basicAttack(p, e); }
        }
      }
      if (!goal && p.tx != null) goal = { x: p.tx, y: p.ty };
      if (p.chestId) { const c = r.chests.find(q => q.id === p.chestId); if (c && !c.opened && dist(p, c) < 120) { p.chestId = null; p.tx = p.ty = null; this.claimReward(c, p); goal = null; } }
      if (goal && !(p.action && p.action.type !== 'move')) {
        const dx = goal.x - p.x, dy = goal.y - p.y, d = Math.hypot(dx, dy);
        const sp = p.speed * (this.hasBuff(p, 'haste') ? 1.4 : 1) * dt;
        if (d <= sp || d < 2) { p.x = goal.x; p.y = goal.y; if (!p.targetId) p.tx = p.ty = null; p.moving = false; }
        else { p.x += dx / d * sp; p.y += dy / d * sp; p.dir = dirOf(dx, dy); p.moving = true; }
        p.x = clamp(p.x, W.minX, W.maxX); p.y = clamp(p.y, W.minY, W.maxY);
      } else p.moving = false;
      // 포탈 진입 (방장)
      if (r.status === 'REWARD' && r.portal && this.now >= r.portal.readyAt && p.id === r.hostId && dist(p, r.portal) < 46) this.cmd(p.id, 'advance', {});
    }
    basicAttack(p, e) {
      if (p.cds.A > 0) return;
      const cls = p.classId;
      if (!cls) { // 무직: 원투 2타
        const dur = D.NOVICE.punchMs; p.cds.A = dur / 1000;
        const act = { type: 'punch', t0: this.now, dur, lock: false, hits: 0 };
        act.update = () => {
          const el = this.now - act.t0;
          while (act.hits < 2 && el >= D.NOVICE.hitAt[act.hits]) {
            const tgt = this.run.enemies.find(q => q.id === e.id && !q.dead);
            if (tgt && dist(p, tgt) <= p.range + 22 + (tgt.boss ? 30 : 0)) this.hitEnemy(p, tgt, p.atk * (act.hits ? 1.25 : 1), { kind: 'punch' });
            act.hits++;
          }
        };
        p.action = act; return;
      }
      const c = D.CLASSES[cls]; const dur = 480; p.cds.A = c.atkMs / 1000 * (1 - p.spd);
      const act = { type: 'attack', t0: this.now, dur, lock: false, done: false };
      act.update = () => {
        if (act.done || this.now - act.t0 < 200) return; act.done = true;
        const tgt = this.run.enemies.find(q => q.id === e.id && !q.dead); if (!tgt) return;
        if (c.ranged) this.spawnProj(p, 'player', tgt.x, tgt.y - 20, { kind: cls === 'mage' ? 'orb' : 'arrow', speed: cls === 'mage' ? 460 : 640, dmg: p.atk, homing: tgt.id, r: 10 });
        else {
          this.hitEnemy(p, tgt, p.atk, { kind: 'slash' });
          if (cls === 'swordsman') this.run.enemies.forEach(o => { if (o !== tgt && !o.dead && dist(p, o) < 80) this.hitEnemy(p, o, p.atk * 0.5, { kind: 'slash' }); });
        }
      };
      p.action = act;
    }
    castSkill(p, slot, tx, ty, err) {
      const r = this.run;
      if (p.dead || r.status !== 'COMBAT') return err('INVALID_STATE', '지금은 스킬을 쓸 수 없습니다.');
      const sid = p.skills[slot]; if (!sid) return err('SLOT_INVALID', '아직 획득하지 않은 스킬입니다.');
      const s = D.SKILLS[sid]; if (p.cds[slot] > 0) return err('COOLDOWN', '재사용 대기 중');
      if (p.mp < s.mp) return err('NO_MP', 'MP가 부족합니다.');
      if (p.action && p.action.lock && this.now < p.action.t0 + p.action.dur) return err('BUSY', '다른 행동 중');
      if (!isFinite(tx) || !isFinite(ty)) { tx = p.x + 100; ty = p.y; }
      const evo = !!p.evolved[sid]; const mult = (s.mult || 0) * (evo ? 1.6 : 1) * p.atk;
      p.mp -= s.mp; p.cds[slot] = s.cd * (1 - p.cdr); p.targetId = null; p.tx = p.ty = null;
      const ang = Math.atan2(ty - p.y, tx - p.x); p.dir = dirOf(tx - p.x, ty - p.y);
      const act = { type: 'skill', skillId: sid, t0: this.now, dur: 480, lock: true, ang };
      p.action = act;
      this.emitClient('skill_cast', { casterId: p.id, skillId: sid, slot, x: p.x, y: p.y, targetX: tx, targetY: ty, evolved: evo, skillType: s.type, cls: p.classId });
      const hitAll = (fn, k) => r.enemies.forEach(e => { if (!e.dead && this.now >= e.spawnAt && fn(e)) this.hitEnemy(p, e, mult, { kind: k || s.type, slow: s.slow }); });
      switch (s.type) {
        case 'dash': {
          const dd = s.dist * (evo ? 1.3 : 1); const sx = p.x, sy = p.y;
          const ex = clamp(p.x + Math.cos(ang) * dd, W.minX, W.maxX), ey = clamp(p.y + Math.sin(ang) * dd, W.minY, W.maxY);
          act.dur = 260; act.inv = true; p.buffs.push({ k: 'inv', until: this.now + 320 });
          const hit = new Set(); const mul = sid === 108 ? 1 : 1;
          act.update = () => {
            const k = clamp((this.now - act.t0) / 220, 0, 1); const px = p.x, py = p.y;
            p.x = sx + (ex - sx) * k; p.y = sy + (ey - sy) * k;
            r.enemies.forEach(e => { if (!e.dead && !hit.has(e.id) && segDist(e.x, e.y - 20, px, py - 20, p.x, p.y - 20) < 46 + (e.boss ? 25 : 0)) { hit.add(e.id); this.hitEnemy(p, e, mult * mul, { kind: 'slash' }); } });
          };
          break;
        }
        case 'spin': {
          const ticks = s.ticks + (evo ? 2 : 0), rad = s.radius * (evo ? 1.25 : 1), dur = ticks > 1 ? 900 : 380; act.dur = dur; let n = 0;
          act.update = () => { const el = this.now - act.t0; while (n < ticks && el >= (ticks > 1 ? n * dur / ticks : 250)) { n++; hitAll(e => dist(p, e) < rad + (e.boss ? 30 : 0)); } };
          break;
        }
        case 'cone': {
          act.dur = 480; let done = false; const rad = s.radius * (evo ? 1.3 : 1), arc = evo ? Math.PI * 2 : s.arc;
          act.update = () => { if (done || this.now - act.t0 < 220) return; done = true; hitAll(e => { const d = dist(p, e); let da = Math.abs(((Math.atan2(e.y - p.y, e.x - p.x) - ang + Math.PI * 3) % (Math.PI * 2)) - Math.PI); return d < rad + (e.boss ? 30 : 0) && da < arc / 2; }); };
          break;
        }
        case 'projectile': case 'wave': {
          const kind = s.type === 'wave' ? 'wave' : (s.fx || 'orb');
          act.dur = 360;
          setTimeout(() => {
            const n = s.type === 'wave' && evo ? 5 : 1;
            for (let i = 0; i < n; i++) { const a = ang + (i - (n - 1) / 2) * 0.22; this.spawnProj(p, 'player', p.x + Math.cos(a) * 400, p.y - 20 + Math.sin(a) * 400, { kind, speed: s.speed, dmg: mult, pierce: s.pierce, aoe: s.aoe ? s.aoe * (evo ? 1.5 : 1) : 0, slow: s.slow, r: s.type === 'wave' ? 30 : 14, life: 1.4 }); }
          }, 150);
          break;
        }
        case 'fan': {
          act.dur = 360; const n = s.count + (evo ? 4 : 0);
          setTimeout(() => { for (let i = 0; i < n; i++) { const a = ang + (i - (n - 1) / 2) * (s.spread / (n - 1)) * (evo ? 1.6 : 1); this.spawnProj(p, 'player', p.x + Math.cos(a) * 400, p.y - 20 + Math.sin(a) * 400, { kind: 'arrow', speed: s.speed, dmg: mult, r: 10, life: 0.8 }); } }, 150);
          break;
        }
        case 'leap_back': {
          const sx = p.x, sy = p.y, ex = clamp(p.x - Math.cos(ang) * s.dist * (evo ? 1.4 : 1), W.minX, W.maxX), ey = clamp(p.y - Math.sin(ang) * s.dist * (evo ? 1.4 : 1), W.minY, W.maxY);
          act.dur = 380; p.buffs.push({ k: 'inv', until: this.now + 380 });
          act.update = () => { const k = clamp((this.now - act.t0) / 320, 0, 1); p.x = sx + (ex - sx) * k; p.y = sy + (ey - sy) * k; };
          setTimeout(() => this.spawnProj(p, 'player', tx, ty - 20, { kind: 'arrow', speed: 700, dmg: mult, r: 12, pierce: evo }), 160);
          break;
        }
        case 'heal_zone': {
          const dd = Math.min(260, Math.hypot(tx - p.x, ty - p.y)); const zx = p.x + Math.cos(ang) * dd, zy = p.y + Math.sin(ang) * dd;
          const rad = s.radius * (evo ? 1.4 : 1);
          r.zones.push({ id: this.id('zone'), kind: 'heal', team: 'player', x: zx, y: zy, r: rad, t0: this.now, delay: 0, dur: (s.dur + (evo ? 2 : 0)) * 1000, tickMs: 500, nextTick: this.now, heal: s.heal * (evo ? 1.4 : 1), ownerId: p.id });
          break;
        }
        case 'taunt': {
          const dur = s.dur * 1000 * (evo ? 1.4 : 1);
          r.enemies.forEach(e => { if (!e.dead && dist(p, e) < s.radius * (evo ? 1.3 : 1)) { e.tauntBy = p.id; e.tauntUntil = this.now + dur; } });
          p.buffs.push({ k: 'dr', v: evo ? 0.4 : s.dr, until: this.now + dur });
          break;
        }
        case 'shield_party': {
          r.players.forEach(q => { if (!q.dead) q.buffs.push({ k: 'aegis', v: s.dr, until: this.now + s.dur * 1000 * (evo ? 1.3 : 1) }); });
          break;
        }
        case 'rain': {
          const n = s.count + (evo ? 6 : 0), rad = s.radius;
          const cx = tx, cy = ty;
          const targets = s.fx === 'bolt' ? r.enemies.filter(e => !e.dead).sort((a, b) => Math.hypot(a.x - cx, a.y - cy) - Math.hypot(b.x - cx, b.y - cy)) : null;
          for (let i = 0; i < n; i++) {
            let x, y;
            if (targets && targets.length) { const e = targets[i % Math.min(3, targets.length)]; x = e.x; y = e.y; }
            else { const a = Math.random() * Math.PI * 2, d = Math.sqrt(Math.random()) * rad; x = cx + Math.cos(a) * d; y = cy + Math.sin(a) * d * 0.7; }
            const big = s.ult && i === n - 1;
            r.zones.push({ id: this.id('zone'), kind: 'strike', fx: s.fx || 'sword', team: 'player', x, y, r: big ? 110 : 52, t0: this.now, delay: 250 + i * (s.dur * 1000 / n), dur: 450, dmg: big ? mult * 3 : mult, ownerId: p.id, big });
          }
          act.dur = s.ult ? 700 : 480;
          break;
        }
      }
      return { ok: true };
    }
    comboStart(p, err) {
      const r = this.run;
      if (r.status !== 'COMBAT') return err('INVALID_STATE', '전투 중이 아닙니다.');
      if (r.combo) return err('INVALID_STATE', '이미 발동 중');
      if (r.gauge < 100) return err('GAUGE', '합동 게이지가 부족합니다.');
      if (r.players.some(q => !q.classId)) return err('INVALID_STATE', '4명 모두 직업을 얻어야 합니다.');
      const tank = r.players.find(q => q.classId === 'tank' && !q.dead);
      if (!tank) return err('INVALID_STATE', '탱커가 살아 있어야 절대방어를 펼칠 수 있습니다.');
      r.gauge = 0;
      r.combo = { comboId: this.id('combo'), t0: this.now, phase: 'guard', ownerId: tank.id, cx: tank.x, cy: tank.y, by: p.id };
      r.players.forEach(q => { if (!q.dead) q.buffs.push({ k: 'aegis', v: 1, until: this.now + 5200 }); });
      this.emitClient('combo_started', { comboId: r.combo.comboId, ownerId: tank.id, radius: 150, durationMs: 4600 });
      return { ok: true };
    }
    updateCombo() {
      const r = this.run, c = r.combo; if (!c) return;
      const el = this.now - c.t0;
      if (c.phase === 'guard' && el > 2400) {
        c.phase = 'fire';
        const tgt = r.enemies.filter(e => !e.dead && this.now >= e.spawnAt);
        const boss = tgt.find(e => e.boss); c.tx = boss ? boss.x : (tgt[0] ? tgt[0].x : 800); c.ty = boss ? boss.y : (tgt[0] ? tgt[0].y : 300);
      }
      if (c.phase === 'fire' && el > 3300 && !c.hit) {
        c.hit = true;
        r.enemies.forEach(e => { if (!e.dead && this.now >= e.spawnAt) this.hitEnemy(r.players.find(q => q.id === c.by), e, e.boss ? e.maxHp * 0.18 : 400, { kind: 'combo', noGauge: true }); });
        this.emitClient('combo_resolved', { comboId: c.comboId, success: true });
      }
      if (el > 4600) r.combo = null;
    }

    hitEnemy(p, e, amount, o = {}) {
      if (!e || e.dead || this.now < e.spawnAt) return;
      const m = D.MONSTERS[e.kind];
      let dmg = amount * rnd(0.9, 1.1); let crit = false;
      if (p && Math.random() < (p.crit || 0.05)) { dmg *= 1.6; crit = true; }
      if (m.guard && p) { const fx = e.dir === 'left' ? -1 : e.dir === 'right' ? 1 : 0, fy = e.dir === 'up' ? -1 : e.dir === 'down' ? 1 : 0; if ((p.x - e.x) * fx + (p.y - e.y) * fy > 0) dmg *= 1 - m.guard; }
      dmg = Math.max(1, Math.round(dmg));
      e.hp -= dmg; if (o.slow) e.slowUntil = this.now + 2500;
      if (p) { p.stats.dmg += dmg; if (p.vamp) p.hp = Math.min(p.maxHp, p.hp + dmg * p.vamp); }
      if (!o.noGauge && this.run.players.every(q => q.classId)) this.run.gauge = Math.min(100, this.run.gauge + dmg * 0.045);
      this.emitClient('damage', { attackId: this.id('atk'), targetId: e.id, targetType: 'enemy', sourceId: p && p.id, amount: dmg, crit, hp: Math.max(0, e.hp), kind: o.kind || 'hit', x: e.x, y: e.y });
      if (e.hp <= 0) this.killEnemy(e, p);
    }
    killEnemy(e, p) {
      e.dead = true; e.diedAt = this.now; e.action = { type: 'die', t0: this.now, dur: 800 }; e.hp = 0;
      this.run.kills++; if (p) p.stats.kills++;
      if (e.boss) this.run.enemies.forEach(o => { if (!o.dead) { o.dead = true; o.diedAt = this.now; o.action = { type: 'die', t0: this.now, dur: 800 }; } });
    }
    hitPlayer(p, amount, src, kind) {
      if (!p || p.dead) return;
      if (this.hasBuff(p, 'inv')) return;
      let dr = p.classId === 'tank' ? 0.15 : 0;
      p.buffs.forEach(b => { if ((b.k === 'dr' || b.k === 'aegis') && b.until > this.now) dr = Math.max(dr, b.v); });
      const dmg = Math.max(1, Math.round(amount * D.ENEMY_DMG * rnd(0.9, 1.1) * (1 - dr)));
      if (dr >= 1) { this.emitClient('damage', { targetId: p.id, targetType: 'player', amount: 0, blocked: true, hp: p.hp, kind, x: p.x, y: p.y }); return; }
      p.hp -= dmg;
      this.emitClient('damage', { attackId: this.id('atk'), targetId: p.id, targetType: 'player', sourceId: src && src.id, amount: dmg, hp: Math.max(0, Math.round(p.hp)), kind, x: p.x, y: p.y });
      if (p.hp <= 0) { p.hp = 0; p.dead = true; p.action = null; p.targetId = null; p.tx = p.ty = null; p.stats.deaths++; p.diedAt = this.now; }
    }

    // ───────── 적 AI (임시 패턴) ─────────
    updateEnemy(e, dt) {
      const r = this.run; if (e.dead) return;
      if (this.now < e.spawnAt + 600) { e.moving = false; return; }
      const m = D.MONSTERS[e.kind]; const alive = r.players.filter(p => !p.dead);
      if (!alive.length) return;
      e.atkCd -= dt; e.skillCd -= dt;
      let tgt = null;
      if (e.tauntUntil > this.now) tgt = alive.find(p => p.id === e.tauntBy);
      if (!tgt) tgt = alive.reduce((a, b) => (dist(e, a) < dist(e, b) ? a : b));
      const d = dist(e, tgt);
      const a = e.action;
      if (a && a.type !== 'spawn' && this.now < a.t0 + a.dur) { if (a.update) a.update(dt); e.moving = false; return; }
      if (a && a.after && !a.afterDone) { a.afterDone = true; a.after(); }
      e.action = null;
      const speed = m.speed * (e.slowUntil > this.now ? 0.5 : 1);
      const moveTo = (x, y, sp = speed) => { const dx = x - e.x, dy = y - e.y, l = Math.hypot(dx, dy) || 1; e.x = clamp(e.x + dx / l * sp * dt, W.minX, W.maxX); e.y = clamp(e.y + dy / l * sp * dt, W.minY, W.maxY); e.dir = dirOf(dx, dy); e.moving = true; };
      const face = () => (e.dir = dirOf(tgt.x - e.x, tgt.y - e.y));
      const melee = (mul = 1, k = 'slash') => { face(); e.atkCd = m.atkMs / 1000; this.enemyAct(e, 'attack', 620, () => { if (!tgt.dead && dist(e, tgt) < m.range + 30) this.hitPlayer(tgt, m.atk * mul, e, k); }, 320); };
      const shoot = (kind, mul = 1, speed2 = 330) => { face(); e.atkCd = m.atkMs / 1000; this.enemyAct(e, 'attack', 620, () => { this.spawnProj(e, 'enemy', tgt.x, tgt.y - 18, { kind, speed: speed2, dmg: m.atk * mul, r: 12, life: 2 }); }, 330); };
      e.moving = false;
      switch (m.ai) {
        case 'archer': case 'caster':
          if (d < 130) moveTo(e.x - (tgt.x - e.x), e.y - (tgt.y - e.y), speed * 0.9);
          else if (d > m.range) moveTo(tgt.x, tgt.y);
          else if (m.ai === 'caster' && e.skillCd <= 0) { e.skillCd = 7; face(); this.enemySkill(e, tgt); this.enemyAct(e, 'cast', 800, () => { for (let i = 0; i < 3; i++) setTimeout(() => !e.dead && this.spawnProj(e, 'enemy', tgt.x + rnd(-30, 30), tgt.y - 18 + rnd(-30, 30), { kind: 'soul', speed: 260, dmg: m.atk * 0.8, r: 12, life: 2.4, homing: tgt.id, team: 'enemy' }), i * 180); }, 500); }
          else if (m.ai === 'archer' && e.skillCd <= 0) { e.skillCd = 6; face(); this.enemySkill(e, tgt); this.enemyAct(e, 'attack', 700, () => { for (let i = -1; i <= 1; i++) { const ang = Math.atan2(tgt.y - e.y, tgt.x - e.x) + i * 0.18; this.spawnProj(e, 'enemy', e.x + Math.cos(ang) * 300, e.y - 18 + Math.sin(ang) * 300, { kind: 'earrow', speed: 380, dmg: m.atk, r: 10, life: 1.6 }); } }, 380); }
          else if (e.atkCd <= 0) shoot(m.ai === 'archer' ? 'earrow' : 'dark', 1, m.ai === 'archer' ? 380 : 260);
          break;
        case 'charger':
          if (e.skillCd <= 0 && d > 110 && d < 340) {
            e.skillCd = 5.5; face(); this.enemySkill(e, tgt);
            const ang = Math.atan2(tgt.y - e.y, tgt.x - e.x), L = 300; const sx = e.x, sy = e.y, ex = clamp(sx + Math.cos(ang) * L, W.minX, W.maxX), ey = clamp(sy + Math.sin(ang) * L, W.minY, W.maxY);
            r.zones.push({ id: this.id('zone'), kind: 'line', team: 'enemy', x: sx, y: sy, x2: ex, y2: ey, w: 44, t0: this.now, delay: 700, dur: 0, dmg: 0, tele: true });
            const hit = new Set();
            this.enemyAct(e, 'charge', 1150, null, 0, (dt2) => { const el = this.now - e.action.t0; if (el < 700) return; const k = clamp((el - 700) / 400, 0, 1); e.x = sx + (ex - sx) * k; e.y = sy + (ey - sy) * k; r.players.forEach(p => { if (!p.dead && !hit.has(p.id) && dist(p, e) < 46) { hit.add(p.id); this.hitPlayer(p, m.atk * 1.6, e, 'spear'); } }); });
          } else if (d > m.range) moveTo(tgt.x, tgt.y); else if (e.atkCd <= 0) melee();
          break;
        case 'bomber':
          if (d > m.range) moveTo(tgt.x, tgt.y, speed);
          else if (!e.fuse) {
            e.fuse = true; this.enemySkill(e, e); const zx = e.x, zy = e.y;
            r.zones.push({ id: this.id('zone'), kind: 'aoe', fx: 'bomb', team: 'enemy', x: zx, y: zy, r: 78, t0: this.now, delay: 900, dur: 300, dmg: m.atk, sourceId: e.id });
            this.enemyAct(e, 'attack', 950, () => { if (!e.dead) this.killEnemy(e, null); }, 880);
          }
          break;
        case 'priest':
          if (e.skillCd <= 0) {
            e.skillCd = 8; this.enemySkill(e, e);
            const mine = r.enemies.filter(o => o.summonedBy === e.id && !o.dead).length;
            this.enemyAct(e, 'cast', 1100, () => {
              if (mine < 2) { const s = this.spawnEnemy(1, clamp(e.x + rnd(-60, 60), W.minX, W.maxX), clamp(e.y + rnd(-50, 50), W.minY, W.maxY), 0, true); s.summonedBy = e.id; }
              const hurt = r.enemies.filter(o => !o.dead && o.hp < o.maxHp).sort((a, b) => a.hp / a.maxHp - b.hp / b.maxHp)[0];
              if (hurt) { hurt.hp = Math.min(hurt.maxHp, hurt.hp + 40); this.emitClient('damage', { targetId: hurt.id, targetType: 'enemy', amount: 40, heal: true, hp: hurt.hp, kind: 'heal', x: hurt.x, y: hurt.y }); }
            }, 700);
          } else if (d < 150) moveTo(e.x - (tgt.x - e.x), e.y - (tgt.y - e.y), speed);
          else if (d > m.range) moveTo(tgt.x, tgt.y); else if (e.atkCd <= 0) shoot('dark', 1, 240);
          break;
        case 'knight':
          if (e.skillCd <= 0 && d < 260) {
            e.skillCd = 6; face(); this.enemySkill(e, tgt);
            const ang = Math.atan2(tgt.y - e.y, tgt.x - e.x);
            for (let i = 1; i <= 5; i++) r.zones.push({ id: this.id('zone'), kind: 'aoe', fx: 'spike', team: 'enemy', x: e.x + Math.cos(ang) * i * 48, y: e.y + Math.sin(ang) * i * 48, r: 34, t0: this.now, delay: 700 + i * 90, dur: 350, dmg: m.atk * 1.2 });
            this.enemyAct(e, 'attack', 900, null, 0);
          } else if (d > m.range) moveTo(tgt.x, tgt.y); else if (e.atkCd <= 0) melee(1.1, 'heavy');
          break;
        case 'assassin':
          if (e.skillCd <= 0 && d < 320) {
            e.skillCd = 5; this.enemySkill(e, tgt);
            const bx = clamp(tgt.x + (tgt.dir === 'left' ? 40 : tgt.dir === 'right' ? -40 : 0), W.minX, W.maxX), by = clamp(tgt.y + (tgt.dir === 'up' ? 30 : tgt.dir === 'down' ? -30 : 0), W.minY, W.maxY);
            this.emitClient('fx', { kind: 'blink', x: e.x, y: e.y, x2: bx, y2: by });
            e.x = bx; e.y = by; melee(1.5, 'assassin');
          } else if (d > m.range) moveTo(tgt.x, tgt.y); else if (e.atkCd <= 0) melee();
          break;
        case 'lord': this.lordAI(e, tgt, d, dt, moveTo, melee, m); break;
        default:
          if (d > m.range) moveTo(tgt.x, tgt.y);
          else if (e.atkCd <= 0) {
            if (e.skillCd <= 0) { e.skillCd = 6; this.enemySkill(e, tgt); }
            melee();
          }
      }
    }
    enemyAct(e, type, dur, onHit, hitAt = 300, update) {
      const act = { type, t0: this.now, dur, hit: false };
      act.update = (dt) => { if (update) update(dt); if (!act.hit && onHit && this.now - act.t0 >= hitAt) { act.hit = true; if (!e.dead) onHit(); } };
      e.action = act;
    }
    enemySkill(e, target, name = D.MONSTER_SKILL[e.kind]) {
      this.emitClient('enemy_skill', { attemptId: this.run.attemptId, kind: e.kind, name,
        x: e.x, y: e.y, targetX: target.x, targetY: target.y });
    }
    lordAI(e, tgt, d, dt, moveTo, melee, m) {
      const r = this.run; const hpr = e.hp / e.maxHp; const alive = r.players.filter(p => !p.dead);
      if ((e.phase === 0 && hpr < 0.65) || (e.phase === 1 && hpr < 0.3)) {
        e.phase++; this.enemySkill(e, e, '망자 소환');
        this.enemyAct(e, 'cast', 1100, () => { [[1, -70], [1, 70], [3, 0]].forEach(([k, oy]) => this.spawnEnemy(k, clamp(e.x + 60, W.minX, W.maxX), clamp(e.y + oy, W.minY, W.maxY), 0, true)); }, 700);
        return;
      }
      const enrage = hpr < 0.3 ? 0.7 : 1;
      if (e.skillCd <= 0) {
        e.lordIdx = ((e.lordIdx || 0) + 1) % 3; const which = e.lordIdx; e.skillCd = 4.6 * enrage;
        this.enemySkill(e, which === 2 ? e : tgt, D.LORD_SKILLS[which]); e.dir = dirOf(tgt.x - e.x, tgt.y - e.y);
        if (which === 0) { // 영혼 수확: 대형 마력포
          this.enemyAct(e, 'cast', 1300, () => { const tt = tgt.dead ? pick(alive) : tgt; if (tt) this.spawnProj(e, 'enemy', tt.x, tt.y - 18, { kind: 'cannon', speed: 300, dmg: m.atk * 1.8, r: 22, aoe: 70, life: 3 }); }, 900);
        } else if (which === 1) { // 낙검
          const spots = alive.map(p => [p.x, p.y]); while (spots.length < 6) spots.push([rnd(W.minX + 60, W.maxX - 60), rnd(W.minY + 40, W.maxY - 30)]);
          spots.forEach(([x, y], i) => r.zones.push({ id: this.id('zone'), kind: 'aoe', fx: 'fallsword', team: 'enemy', x, y, r: 58, t0: this.now, delay: 1250 + i * 70, dur: 500, dmg: m.atk * 1.9 }));
          this.enemyAct(e, 'cast', 1200, null, 0);
        } else { // 혈륜: 퍼지는 고리 3개
          for (let i = 0; i < 3; i++) r.zones.push({ id: this.id('zone'), kind: 'ring', team: 'enemy', x: e.x, y: e.y, r: 0, r0: 30, speed: 210, band: 18, maxR: 420, t0: this.now, delay: 700 + i * 650, dur: 1900, dmg: m.atk * 1.3, hitSet: {} });
          this.enemyAct(e, 'cast', 1100, null, 0);
        }
        return;
      }
      if (d > m.range + 20) moveTo(tgt.x, tgt.y); else if (e.atkCd <= 0) { e.atkCd = m.atkMs / 1000 * enrage; melee(1.2, 'lord'); }
    }

    // ───────── 투사체 / 장판 ─────────
    spawnProj(src, team, tx, ty, o) {
      const sy = src.y - 22; const ang = Math.atan2(ty - sy, tx - src.x);
      this.run.projectiles.push({ id: this.id('proj'), x: src.x + Math.cos(ang) * 20, y: sy, vx: Math.cos(ang) * o.speed, vy: Math.sin(ang) * o.speed, speed: o.speed, kind: o.kind, team, dmg: o.dmg, r: o.r || 10, pierce: o.pierce, aoe: o.aoe, slow: o.slow, homing: o.homing, life: o.life || 1.6, ownerId: src.id, hit: new Set() });
    }
    updateProjectiles(dt) {
      const r = this.run; const out = [];
      for (const q of r.projectiles) {
        q.life -= dt;
        if (q.homing) {
          const pool = q.team === 'player' ? r.enemies : r.players; const t = pool.find(o => o.id === q.homing && !o.dead);
          if (t) { const ang = Math.atan2(t.y - 22 - q.y, t.x - q.x), cur = Math.atan2(q.vy, q.vx); let da = ((ang - cur + Math.PI * 3) % (Math.PI * 2)) - Math.PI; const turn = q.team === 'player' ? 12 : 1.6; const na = cur + clamp(da, -turn * dt, turn * dt); q.vx = Math.cos(na) * q.speed; q.vy = Math.sin(na) * q.speed; }
        }
        q.x += q.vx * dt; q.y += q.vy * dt;
        let dead = q.life <= 0 || q.x < 0 || q.x > W.w || q.y < 60 || q.y > W.h;
        if (!dead) {
          if (q.team === 'player') {
            for (const e of r.enemies) {
              if (e.dead || q.hit.has(e.id) || this.now < e.spawnAt) continue;
              const rr = (e.boss ? 46 : 26) + q.r;
              if (Math.hypot(e.x - q.x, e.y - 30 - q.y) < rr) {
                q.hit.add(e.id); const owner = r.players.find(p => p.id === q.ownerId);
                if (q.aoe) { this.explode(q, owner); dead = true; break; }
                this.hitEnemy(owner, e, q.dmg, { kind: q.kind, slow: q.slow }); if (!q.pierce) { dead = true; break; }
              }
            }
          } else {
            for (const p of r.players) {
              if (p.dead || q.hit.has(p.id)) continue;
              if (Math.hypot(p.x - q.x, p.y - 26 - q.y) < 18 + q.r) {
                q.hit.add(p.id);
                if (q.aoe) { this.explode(q, null); } else this.hitPlayer(p, q.dmg, null, q.kind);
                dead = true; break;
              }
            }
          }
        }
        if (dead && q.aoe && !q.exploded && q.life <= 0) this.explode(q, r.players.find(p => p.id === q.ownerId));
        if (!dead) out.push(q);
      }
      r.projectiles = out;
    }
    explode(q, owner) {
      if (q.exploded) return; q.exploded = true; const r = this.run;
      this.emitClient('fx', { kind: 'explode', x: q.x, y: q.y + 22, r: q.aoe, style: q.kind, team: q.team });
      if (q.team === 'player') r.enemies.forEach(e => { if (!e.dead && Math.hypot(e.x - q.x, e.y - 22 - q.y) < q.aoe + (e.boss ? 30 : 0)) this.hitEnemy(owner, e, q.dmg, { kind: q.kind }); });
      else r.players.forEach(p => { if (!p.dead && Math.hypot(p.x - q.x, p.y - 22 - q.y) < q.aoe) this.hitPlayer(p, q.dmg, null, q.kind); });
    }
    updateZones() {
      const r = this.run; const keep = [];
      for (const z of r.zones) {
        const el = this.now - z.t0;
        if (z.kind === 'heal') {
          if (el > z.dur) continue;
          if (this.now >= z.nextTick) { z.nextTick += z.tickMs; r.players.forEach(p => { if (!p.dead && Math.hypot(p.x - z.x, p.y - z.y) < z.r && p.hp < p.maxHp) { const h = Math.round(p.maxHp * z.heal); p.hp = Math.min(p.maxHp, p.hp + h); const o = r.players.find(q => q.id === z.ownerId); if (o) o.stats.heal += h; this.emitClient('damage', { targetId: p.id, targetType: 'player', amount: h, heal: true, hp: p.hp, kind: 'heal', x: p.x, y: p.y }); } }); }
          keep.push(z); continue;
        }
        if (z.kind === 'ring') {
          if (el < z.delay) { keep.push(z); continue; }
          z.r = z.r0 + (el - z.delay) / 1000 * z.speed;
          if (z.r > z.maxR) continue;
          if (r.status === 'COMBAT') r.players.forEach(p => { if (!p.dead && !z.hitSet[p.id] && Math.abs(Math.hypot((p.x - z.x), (p.y - z.y) * 1.4) - z.r) < z.band) { z.hitSet[p.id] = 1; this.hitPlayer(p, z.dmg, null, 'ring'); } });
          keep.push(z); continue;
        }
        if (!z.fired && el >= z.delay) {
          z.fired = true;
          if (z.kind === 'line') { /* 텔레그래프 전용 */ }
          else if (z.team === 'enemy') { if (r.status === 'COMBAT') r.players.forEach(p => { if (!p.dead && Math.hypot(p.x - z.x, (p.y - z.y) * 1.25) < z.r) this.hitPlayer(p, z.dmg, null, z.fx); }); }
          else { const owner = r.players.find(p => p.id === z.ownerId); r.enemies.forEach(e => { if (!e.dead && Math.hypot(e.x - z.x, (e.y - z.y) * 1.25) < z.r + (e.boss ? 30 : 8)) this.hitEnemy(owner, e, z.dmg, { kind: z.fx }); }); }
        }
        if (el < z.delay + (z.dur || 0)) keep.push(z);
      }
      r.zones = keep;
    }
    separate() {
      const sep = (list, min) => { for (let i = 0; i < list.length; i++) for (let j = i + 1; j < list.length; j++) { const a = list[i], b = list[j]; if (a.dead || b.dead) continue; const dx = b.x - a.x, dy = b.y - a.y, d = Math.hypot(dx, dy) || 0.01; const mm = min * ((a.boss || b.boss) ? 2.2 : 1); if (d < mm) { const push = (mm - d) / 2; a.x -= dx / d * push; a.y -= dy / d * push; b.x += dx / d * push; b.y += dy / d * push; } } };
      sep(this.run.enemies.filter(e => this.now >= e.spawnAt), 34); sep(this.run.players, 26);
      [...this.run.enemies, ...this.run.players].forEach(o => { o.x = clamp(o.x, W.minX, W.maxX); o.y = clamp(o.y, W.minY, W.maxY); });
    }

    // ───────── 승패 · 보상 (A 트랜잭션 대응) ─────────
    checkStage() {
      const r = this.run;
      if (r.players.every(p => p.dead)) {
        r.status = 'FAILED'; r.projectiles = []; r.zones = []; r.combo = null;
        this.emitClient('stage_failed', { attemptId: r.attemptId, stageId: `1-${r.stageNo}`, status: 'FAILED', version: String(++r.version) });
        this.pushRunState(); return;
      }
      if (r.enemies.length && r.enemies.every(e => e.dead) && !r.enemies.some(e => this.now - e.diedAt < 500)) {
        const st = D.STAGES[r.stageNo - 1];
        r.status = 'REWARD'; r.projectiles = []; r.zones = r.zones.filter(z => z.team === 'player'); r.combo = null;
        r.players.forEach(p => { if (p.dead) { p.dead = false; p.hp = Math.round(p.maxHp * 0.4); } else p.hp = Math.min(p.maxHp, p.hp + p.maxHp * 0.3); p.targetId = null; p.action = null; });
        this.emitClient('stage_cleared', { attemptId: r.attemptId, stageId: `1-${r.stageNo}`, stageNo: r.stageNo, status: 'CLEARED', rewardType: st.reward, version: String(++r.version), clearMs: this.now - r.stageStart });
        r.reward = { rewardId: String(4000 + r.stageNo), kind: st.reward, status: 'PENDING', t0: this.now };
        if (st.reward === 'CLASS' || st.reward === 'ITEM') r.chests.push({ id: 'chest-' + r.reward.rewardId, rewardId: r.reward.rewardId, kind: st.reward, x: 480, y: 330, opened: false });
        if (st.reward === 'AUGMENT') this.levelUpAll();
        this.pushRunState();
      }
    }
    claimReward(c, p) {
      const r = this.run; if (c.opened) return { ok: true, result: c.result };
      c.opened = true; c.openedAt = this.now; c.openedBy = p.id; r.reward.status = 'CLAIMED';
      let res;
      if (c.kind === 'CLASS') {
        const free = r.players.filter(q => !q.classId);
        const taken = r.players.map(q => q.classId).filter(Boolean);
        const classes = Object.keys(D.CLASSES).filter(k => !taken.includes(k));
        const recipient = pick(free), cls = pick(classes);
        recipient.classId = cls; recipient.skills = Object.assign({ E: null, R: null }, D.STARTER_SKILLS[cls]);
        recipient.weapon = null; this.recalc(recipient, true);
        res = { rewardId: c.rewardId, kind: 'CLASS', recipientId: recipient.id, classId: D.CLASSES[cls].id, classCode: cls, openedBy: p.id };
      } else {
        const recipient = pick(r.players.filter(q => q.classId));
        const roll = Math.random() * 100; let acc = 0, rar = 'COMMON';
        for (const [k, w] of Object.entries(D.LOOT_WEIGHTS)) { acc += w; if (roll < acc) { rar = k; break; } }
        const pool = D.ITEMS.filter(i => i.cls === recipient.classId && i.rarity === rar);
        const item = pick(pool);
        const inv = { inventoryId: String(5000 + Math.floor(Math.random() * 9000)), itemId: item.id, isEquipped: false, sourceRewardId: c.rewardId };
        recipient.inventory.push(inv);
        const cur = recipient.weapon ? D.ITEM_BY_ID[recipient.weapon].stats.atk : 0;
        if (recipient.isBot && item.stats.atk > cur) { recipient.inventory.forEach(i => (i.isEquipped = false)); inv.isEquipped = true; recipient.weapon = item.id; this.recalc(recipient); }
        res = { rewardId: c.rewardId, kind: 'ITEM', recipientId: recipient.id, itemId: item.id, inventoryId: inv.inventoryId, openedBy: p.id };
      }
      c.result = res; r.version++;
      this.emitClient('reward_claimed', Object.assign({ version: String(r.version) }, res));
      r.portal = { x: 870, y: 330, readyAt: this.now + (c.kind === 'CLASS' ? 5200 : 2600) };
      return { ok: true, result: res };
    }
    levelUpAll() {
      const r = this.run;
      r.players.forEach(p => { p.level++; this.recalc(p, true); });
      this.emitClient('level_up', { players: r.players.map(p => ({ id: p.id, level: p.level, maxHp: p.maxHp })) });
      r.players.forEach(p => {
        const cls = p.classId; if (!cls) return;
        const opts = [];
        ['E', 'R'].forEach(slot => { if (!p.skills[slot]) D.AUGMENT_POOL[cls][slot].forEach(sid => opts.push({ kind: 'NEW', slot, skillId: sid })); });
        ['Q', 'W'].forEach(slot => { const sid = p.skills[slot]; if (sid && !p.evolved[sid]) opts.push({ kind: 'EVOLVE', slot, skillId: sid }); });
        const options = opts.sort(() => Math.random() - 0.5).slice(0, 3).map((o, i) => Object.assign({ optionId: String(i + 1) }, o));
        r.augments[p.id] = { offerId: String(6000 + p.seat), options, selected: null };
        if (p.id === this.meId) this.emitClient('augment_ready', { offerId: r.augments[p.id].offerId, options, playerId: p.id });
        else setTimeout(() => this.cmd(p.id, 'augment_select', { offerId: r.augments[p.id].offerId, optionId: pick(options).optionId }), 1200 + Math.random() * 1500);
      });
    }
    checkAugmentsDone() {
      const r = this.run;
      if (r.players.every(p => r.augments[p.id] && r.augments[p.id].selected)) {
        // 2단계 이후는 publish_status = DRAFT (미발행) → 단계 1 완료로 처리
        setTimeout(() => { r.status = 'COMPLETED'; r.completedAt = this.now; this.pushRunState(); }, 600);
      }
    }
    updateReward() {
      const r = this.run; const c = r.chests.find(q => !q.opened);
      if (c && this.now - r.reward.t0 > 9000) { // 사람이 9초간 안 열면 AI 동료가 연다
        const bot = r.players.find(p => p.isBot && !p.dead);
        if (bot) this.claimReward(c, bot);
      }
    }

    // ───────── AI 동료 (오프라인 전용) ─────────
    botThink(p, dt) {
      const r = this.run; p.ai.think -= dt; if (p.ai.think > 0) return; p.ai.think = 0.25 + Math.random() * 0.15;
      if (r.status === 'REWARD') {
        const human = r.players.find(q => q.id === this.meId);
        const spot = r.portal ? { x: r.portal.x - 70 - p.seat * 10, y: r.portal.y - 60 + p.seat * 40 } : { x: 400 + p.seat * 30, y: 250 + p.seat * 50 };
        if (dist(p, spot) > 30 && !p.action) { p.tx = spot.x; p.ty = spot.y; }
        if (r.portal && human && human.dead) { /* 방장 대기 */ }
        return;
      }
      if (r.status !== 'COMBAT') return;
      const enemies = r.enemies.filter(e => !e.dead && this.now >= e.spawnAt);
      // 위험 장판 회피
      for (const z of r.zones) {
        if (z.team !== 'enemy' || z.fired || z.kind === 'ring') continue;
        if (z.kind === 'line') { if (segDist(p.x, p.y, z.x, z.y, z.x2, z.y2) < z.w + 10) { const nx = -(z.y2 - z.y), ny = z.x2 - z.x, l = Math.hypot(nx, ny) || 1; const s = ((p.x - z.x) * nx + (p.y - z.y) * ny) > 0 ? 1 : -1; p.tx = clamp(p.x + nx / l * 90 * s, W.minX, W.maxX); p.ty = clamp(p.y + ny / l * 90 * s, W.minY, W.maxY); p.targetId = null; return; } continue; }
        if (Math.hypot(p.x - z.x, (p.y - z.y) * 1.25) < z.r + 14) { const a = Math.atan2(p.y - z.y, p.x - z.x) + rnd(-0.4, 0.4); p.tx = clamp(z.x + Math.cos(a) * (z.r + 50), W.minX, W.maxX); p.ty = clamp(z.y + Math.sin(a) * (z.r + 50), W.minY, W.maxY); p.targetId = null; p.ai.think = 0.4; return; }
      }
      if (!enemies.length) return;
      if (r.gauge >= 100 && !r.combo && r.players.every(q => q.classId) && enemies.some(e => e.boss) && p.seat === 3) this.cmd(p.id, 'combo_start', {});
      const near = enemies.reduce((a, b) => (dist(p, a) < dist(p, b) ? a : b));
      const boss = enemies.find(e => e.boss);
      const tgt = boss && Math.random() < 0.6 ? boss : near;
      const cls = p.classId; const sk = s => p.skills[s] && p.cds[s] <= 0 && p.mp >= D.SKILLS[p.skills[s]].mp;
      const use = (slot, x, y) => { this.cmd(p.id, 'cast_skill', { slot, targetX: x, targetY: y }); };
      const lowAlly = r.players.filter(q => !q.dead && q.hp / q.maxHp < 0.55).sort((a, b) => a.hp / a.maxHp - b.hp / b.maxHp)[0];
      const busy = p.action && p.action.lock;
      if (!busy && cls) {
        const dT = dist(p, tgt); const crowd = enemies.filter(e => dist(p, e) < 120).length;
        if (cls === 'mage' && lowAlly && sk('W') && dist(p, lowAlly) < 260) return use('W', lowAlly.x, lowAlly.y);
        if (cls === 'tank' && sk('Q') && enemies.filter(e => dist(p, e) < 220).length >= 2) return use('Q', p.x, p.y);
        if (cls === 'tank' && sk('R') && lowAlly) return use('R', p.x, p.y);
        if (cls === 'archer' && sk('W') && dist(p, near) < 90) return use('W', near.x, near.y);
        if (sk('R') && (boss || enemies.length >= 4)) return use('R', tgt.x, tgt.y);
        if (sk('E') && dT < 320) return use('E', tgt.x, tgt.y);
        if (cls === 'swordsman' && sk('W') && crowd >= 2) return use('W', p.x, p.y);
        if (cls === 'swordsman' && sk('Q') && dT < 190 && dT > 70) return use('Q', tgt.x, tgt.y);
        if (cls === 'mage' && sk('Q') && dT < 380) return use('Q', tgt.x, tgt.y - 20);
        if (cls === 'tank' && sk('W') && dT < 100) return use('W', tgt.x, tgt.y);
        if (cls === 'archer' && sk('Q') && dT < 340) return use('Q', tgt.x, tgt.y);
      }
      // 원거리는 거리 유지
      if (cls && D.CLASSES[cls].ranged && dist(p, near) < 110) { const a = Math.atan2(p.y - near.y, p.x - near.x); p.tx = clamp(p.x + Math.cos(a) * 100, W.minX, W.maxX); p.ty = clamp(p.y + Math.sin(a) * 100, W.minY, W.maxY); p.targetId = null; return; }
      if (p.targetId !== tgt.id) { p.targetId = tgt.id; p.tx = p.ty = null; }
    }
    botReply(msg) {
      const bots = this.run.players.filter(p => p.isBot); if (!bots.length || Math.random() < 0.4) return;
      const b = pick(bots); const lines = ['좋아요!', '가자!', 'ㅋㅋ 오케이', '힐 필요하면 말해요', '상자 열어주세요~', '보스 패턴 조심!', '👍'];
      setTimeout(() => this.emitClient('chat', { playerId: b.id, nick: b.nick, message: pick(lines) }), 700 + Math.random() * 1200);
    }
  }

  TLR.LocalServer = LocalServer;
})();
