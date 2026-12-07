/* 네트워크 어댑터
 * 게임 화면(main.js)은 이 인터페이스만 사용한다:
 *   t.on(event, fn)              // S→C 이벤트 구독 (snapshot, damage, reward_claimed ...)
 *   t.send(event, payload)       // C→S 실시간 명령 (move, basic_attack, cast_skill ...)
 *   t.api.openReward(...)        // 보상 명령
 * mode 'local'  : LocalServer (오프라인 · AI 동료)
 * mode 'online' : 현재 게임 서버의 /api/rooms 및 Socket.IO 연동
 */
(function () {
  function createLocal(nickname) {
    const server = new TLR.LocalServer();
    const info = server.createRun(nickname);
    const t = {
      mode: 'local', server, runId: info.runId, roomCode: info.roomCode, playerId: info.playerId,
      on: (e, fn) => server.on(e, fn),
      send: (e, p) => server.send(e, p),
      api: {
        fillBots: () => server.fillBots(),
        openReward: (rewardId, chestId) => Promise.resolve(server.openReward(chestId, info.playerId)),
        equip: inventoryId => Promise.resolve(server.equip(info.playerId, inventoryId)),
        selectAugment: (offerId, optionId) => Promise.resolve(server.selectAugment(info.playerId, offerId, optionId)),
      },
      close: () => server.stop(),
    };
    return Promise.resolve(t);
  }

  const toView = ({ x, y }) => ({ x: x * 0.75, y: 110 + y * 0.58 });
  const fromServerSlot = slot => ({ E: 'W', C: 'E' })[slot] ?? slot;
  const toServerSlot = slot => ({ W: 'E', E: 'C' })[slot] ?? slot;
  const enemyDirections = ['right', 'down', 'down', 'down', 'left', 'up', 'up', 'up'];
  const toServer = ({ x, y }) => ({
    x: Math.max(0, Math.min(1280, Math.round(x / 0.75))),
    y: Math.max(0, Math.min(720, Math.round((y - 110) / 0.58))),
  });

  // The normal attack model uses a class range plus the target's body radius.
  const attackRanges = { swordsman: 34, tank: 30, mage: 300, archer: 340 };
  const skeletonRadii = [0, 18, 20, 18, 18, 19, 20, 19, 22, 18, 24];

  function attackPosition(player, enemy) {
    const from = toServer(player);
    const aim = toServer(enemy);
    const dx = from.x - aim.x, dy = from.y - aim.y;
    const distance = Math.hypot(dx, dy);
    const baseRadius = skeletonRadii[enemy.monsterId] ?? 28;
    const radius = enemy.mini ? Math.round(baseRadius * 0.61) : baseRadius;
    const ranged = player.classId === 'mage' || player.classId === 'archer';
    const reach = (attackRanges[player.classId] ?? 30) + radius + (ranged ? 0 : 28);
    if (distance <= reach - 2) return { aim };
    const fraction = (reach - 4) / distance;
    return { move: { x: Math.round(aim.x + dx * fraction), y: Math.round(aim.y + dy * fraction) } };
  }

  function tokenUserId(token) {
    try {
      const raw = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
      const info = JSON.parse(new TextDecoder().decode(Uint8Array.from(atob(raw), c => c.charCodeAt(0))));
      const id = typeof info.sub === 'string' ? Number(info.sub) : info.userId;
      if (Number.isSafeInteger(id) && id > 0) return id;
    } catch (_) {}
    throw new Error('서버에서 발급한 JWT를 입력하세요.');
  }

  let socketLibrary;
  function loadSocketClient(serverUrl) {
    if (window.io) return Promise.resolve();
    if (!socketLibrary) {
      socketLibrary = new Promise((resolve, reject) => {
        const script = document.createElement('script');
        script.src = serverUrl + '/socket.io/socket.io.js';
        script.onload = () => window.io ? resolve() : reject(new Error('Socket.IO 클라이언트를 불러올 수 없습니다.'));
        script.onerror = () => reject(new Error('게임 서버에 접속할 수 없습니다. 서버 주소를 확인하세요.'));
        document.head.append(script);
      }).catch(error => { socketLibrary = null; throw error; });
    }
    return socketLibrary;
  }

  async function createOnline({ serverUrl, token, roomCode }) {
    serverUrl = serverUrl.replace(/\/+$/, '');
    token = token.trim();
    const playerId = tokenUserId(token);
    await loadSocketClient(serverUrl);
    const socket = window.io(serverUrl, { auth: { token }, autoConnect: false });
    const handlers = new Map(), replay = new Map();
    let roomId, publicRoomCode, runState, snapshot, attemptId, seq = -1, chest, portal, zone;
    let enemyAction;
    const playerActions = new Map();
    let joined = false, closed = false;
    let attackTargetId = null, nextAttackCheck = 0, chasing = false;
    let rewardTarget = null;

    function updateRewardInteraction(now = Date.now()) {
      if (!joined || !rewardTarget || rewardTarget.busy || now < rewardTarget.nextAt) return;
      const target = rewardTarget;
      const entry = snapshot?.chests.find(chest => chest.id === target.id && chest.rewardId === target.rewardId);
      const me = snapshot?.players.find(p => p.id === playerId);
      if (!entry || !me || me.dead || snapshot.status !== 'REWARD') {
        rewardTarget = null;
        return;
      }
      const pickup = entry.id === 'ground-weapon';
      if (pickup && entry.weaponClass && entry.weaponClass !== me.classId) {
        rewardTarget = null;
        publish('error', { code: 'CLASS_MISMATCH', message: '이 무기는 해당 직업만 주울 수 있습니다.' });
        return;
      }
      const destination = toServer(entry), current = toServer(me);
      target.nextAt = now + 200;
      if (Math.hypot(destination.x - current.x, destination.y - current.y) > (pickup ? 45 : 55)) {
        socket.emit('input:move', { attemptId, seq: ++seq, ...destination });
        return;
      }
      target.busy = true;
      const event = pickup ? 'loot:pickup' : 'chest:open';
      emitAck(event, { attemptId, ...(pickup ? { rewardId: entry.rewardId } : {}) }).then(() => {
        if (rewardTarget === target) rewardTarget = null;
      }).catch(err => {
        if (rewardTarget !== target) return;
        if (['TOO_FAR', 'INVALID_STATE'].includes(err.code) && Date.now() - target.startedAt < 8000) {
          target.busy = false;
          return;
        }
        rewardTarget = null;
        report(err);
      });
    }
    function updateTargetAttack(now = Date.now()) {
      if (!joined || !attemptId || attackTargetId === null || now < nextAttackCheck) return;
      const player = snapshot?.players.find(p => p.id === playerId);
      const enemy = snapshot?.enemies.find(e => e.id === attackTargetId && !e.dead);
      if (!player || player.dead || !enemy || snapshot.status !== 'COMBAT') {
        if (chasing && player && !player.dead) socket.emit('input:move', { attemptId, seq: ++seq, dx: 0, dy: 0 });
        attackTargetId = null;
        chasing = false;
        return;
      }
      nextAttackCheck = now + 100;
      const { move, aim } = attackPosition(player, enemy);
      if (move) {
        chasing = true;
        socket.emit('input:move', { attemptId, seq: ++seq, ...move });
      } else {
        if (chasing || player.moving) socket.emit('input:move', { attemptId, seq: ++seq, dx: 0, dy: 0 });
        chasing = false;
        socket.emit('input:attack', { attemptId, seq: ++seq, aimX: aim.x, aimY: aim.y });
      }
    }
    const publish = (name, value, retain = false) => {
      if (retain) replay.set(name, value);
      for (const fn of handlers.get(name) || []) fn(value);
    };
    const emitAck = (event, payload) => new Promise((resolve, reject) => {
      socket.timeout(3000).emit(event, payload, (err, result) => {
        if (err) return reject(new Error('서버 응답이 지연되고 있습니다.'));
        if (!result?.ok) return reject(Object.assign(new Error(result?.error?.message || '요청을 완료할 수 없습니다.'),
          { code: result?.error?.code }));
        resolve(result.data);
      });
    });
    const report = err => publish('error', { message: err.message, code: err.code || 'INVALID_STATE' });
    const useAttempt = id => {
      if (!id || id === attemptId) return;
      attemptId = id; seq = -1; chest = null; portal = null; zone = null;
      enemyAction = null;
      playerActions.clear();
      attackTargetId = null; chasing = false; nextAttackCheck = 0; rewardTarget = null;
    };
    const join = async () => {
      const data = await emitAck('room:join', { roomId });
      roomId = data?.roomId ?? roomId;
      publicRoomCode = data?.roomCode ?? publicRoomCode;
      useAttempt(data?.attemptId);
      if (data?.attemptId === attemptId && Number.isSafeInteger(data?.nextSeq)) seq = Math.max(seq, data.nextSeq - 1);
      joined = true;
    };

    socket.on('room:state', state => {
      runState = {
        hostId: state.hostUserId,
        status: state.status === 'ready' ? 'READY' : state.status === 'playing' ? 'COMBAT' : 'LOBBY',
        players: state.members.map((p, i) => ({ id: p.userId, nick: p.nickname, seat: i, ready: p.ready })),
      };
      publish('run_state', runState, true);
    });
    socket.on('stage:start', state => useAttempt(state.attemptId));
    socket.on('chest:spawn', point => { chest = point; });
    socket.on('portal:open', point => { portal = point; });
    socket.on('game:snapshot', state => {
      useAttempt(state.attemptId);
      const now = Date.now();
      const phase = state.phase;
      const tier = Math.ceil(state.stage / 10), stageNo = (state.stage - 1) % 10 + 1;
      const status = phase === 'failed' ? 'FAILED' : ['cleared', 'loot', 'portal'].includes(phase) ? 'REWARD' : 'COMBAT';
      const previousEnemies = snapshot?.attemptId === attemptId ? snapshot.enemies : [];
      const serverEnemies = state.enemies ?? (state.boss ? [{
        ...state.boss, id: 'boss', alive: state.boss.hp > 0, boss: state.boss.isBoss,
      }] : []);
      const effect = state.coop?.effect;
      let combo = null;
      if (effect) {
        const center = toView({ x: effect.cx, y: effect.cy });
        const target = effect.tx == null ? {} : toView({ x: effect.tx, y: effect.ty });
        combo = {
          comboId: effect.comboId, ownerId: effect.ownerId, phase: effect.phase, t0: now - effect.elapsed * 1000,
          cx: center.x, cy: center.y, tx: target.x, ty: target.y,
        };
      }
      snapshot = {
        status, tier, stageNo, attemptId, serverTime: now, hostId: runState?.hostId,
        players: state.players.map((p, i) => {
          if (p.id === playerId && Number.isSafeInteger(p.lastInputSeq)) seq = Math.max(seq, p.lastInputSeq);
          const skills = {}, evolved = {};
          for (const skill of p.skills || []) {
            if (skill.slot && TLR.DATA.SKILLS[skill.skillId]) skills[fromServerSlot(skill.slot)] = skill.skillId;
            evolved[skill.skillId] = skill.isEvolved;
          }
          const eventAction = playerActions.get(p.id);
          const action = eventAction && now < eventAction.t0 + eventAction.dur ? eventAction : null;
          return {
            action: p.hp > 0 ? action : null,
            targetId: p.id === playerId ? attackTargetId : null,
            ...toView(p), id: p.id, nick: runState?.players.find(m => m.id === p.id)?.nick || '',
            seat: i + 1, classId: p.classId, hp: p.hp, maxHp: p.maxHp, level: p.lv,
            maxMp: p.maxMp ?? 0, mp: p.mp ?? 0, dead: p.hp <= 0,
            moving: p.anim === 'walk', dir: p.face < 0 ? 'left' : 'right',
            skills, ownedSkills: (p.skills || []).map(skill => ({ ...skill, slot: fromServerSlot(skill.slot) })),
            evolved, cds: Object.fromEntries(Object.entries(p.cd || {}).map(([slot, value]) => [fromServerSlot(slot), value])), weapon: p.weapon?.weaponDefId,
            inventory: (p.inventory || []).map(item => ({ inventoryId: item.inventoryId, itemId: item.weaponDefId,
              isEquipped: p.weapon?.inventoryId === item.inventoryId })),
            buffs: [],
          };
        }),
        enemies: serverEnemies.map(enemy => {
          const pos = toView(enemy);
          const previous = previousEnemies.find(entry => entry.id === enemy.id);
          const kind = TLR.DATA.MONSTERS[enemy.monsterId] ? enemy.monsterId : enemy.boss ? 10 : 1;
          return {
            ...pos, id: enemy.id, kind, monsterId: enemy.monsterId, mini: Boolean(enemy.mini), name: enemy.name ?? TLR.DATA.MONSTERS[kind].name,
            hp: enemy.hp, maxHp: enemy.maxHp, dead: !enemy.alive,
            diedAt: enemy.alive ? null : previous?.diedAt ?? now,
            boss: Boolean(enemy.boss), slowed: enemy.slow > 0,
            dir: enemy.direction ?? enemyDirections[enemy.dir] ?? 'down',
            moving: Boolean(previous && Math.hypot(pos.x - previous.x, pos.y - previous.y) > 0.5),
            action: enemy.act ? { type: 'attack', t0: now - enemy.act.t * 1000,
              dur: (TLR.monsterEffects.duration(enemy.act.sk, enemy.act.basic) ?? 1) * 1000 } :
              enemy.id === 'boss' && status === 'COMBAT' ? enemyAction : null,
          };
        }),
        mode: state.mode,
        chests: state.groundDrop ? [{
          ...toView(state.groundDrop), id: 'ground-weapon', rewardId: state.groundDrop.rewardId,
          kind: 'ITEM', weaponClass: state.groundDrop.weapon?.classId,
        }] : chest && phase === 'loot' && !state.reward ? [{
          ...toView(chest), id: 'stage-chest', rewardId: 'stage-chest', kind: state.stage <= 4 ? 'CLASS' : 'ITEM',
        }] : [],
        portal: portal && phase === 'portal' ? { ...toView(portal), readyAt: 0 } : null,
        zones: zone && now < zone.t0 + zone.dur && phase === 'combat' ? [zone] : [],
        projectiles: [], gauge: state.coop?.gauge || 0,
        comboInput: state.coop?.combo, barrier: state.coop?.barrier, combo, cards: state.players.find(p => p.id === playerId)?.cards?.map(card => ({ ...card, slots: card.slots.map(fromServerSlot) })) ?? null,
      };
      updateTargetAttack(now);
      updateRewardInteraction(now);
      publish('snapshot', snapshot, true);
    });
    socket.on('fx:hit', data => publish('damage', {
      ...toView(data), targetId: data.target, targetType: typeof data.target === 'string' ? 'enemy' : 'player',
      amount: data.amount, heal: data.heal, crit: data.crit,
    }));
    socket.on('fx:attack', data => {
      if (data.hit !== 0 || !snapshot || snapshot.status !== 'COMBAT') return;
      const player = snapshot.players.find(p => p.id === data.attackerId);
      if (!player || player.dead) return;
      const action = { type: player.classId ? 'attack' : 'punch', t0: Date.now(), dur: player.classId ? 480 : 650 };
      playerActions.set(player.id, action);
      player.action = action;
      if (Number.isFinite(data.angle)) {
        player.dir = Math.cos(data.angle) >= 0 ? 'right' : 'left';
        const range = player.classId === 'archer' ? 340 : player.classId === 'mage' ? 300 : 0;
        if (range) publish('projectile', { x: player.x, y: player.y,
          dx: Math.cos(data.angle) * range * 0.75, dy: Math.sin(data.angle) * range * 0.58,
          duration: 0.2, style: player.classId === 'archer' ? 'arrow' : 'arcane' });
      }
    });
    socket.on('monster:action', ({ enemyId, act }) => {
      const enemy = snapshot?.enemies.find(e => e.id === enemyId && !e.dead);
      if (!enemy || !act) return;
      const duration = TLR.monsterEffects.duration(act.sk, act.basic);
      if (!duration) return;
      const t0 = Date.now() - act.t * 1000;
      enemy.action = { type: 'attack', t0, dur: duration * 1000 };
      const effect = act.sk >= 9 ? TLR.DATA.LORD_SKILLS[act.sk - 9] : TLR.DATA.MONSTER_SKILL[act.sk + 1];
      const target = toView({ x: act.tx, y: act.ty });
      const attackAttempt = attemptId;
      publish('enemy_skill', { attemptId, kind: enemy.kind, basic: act.basic, effect,
        x: enemy.x, y: enemy.y, targetX: target.x, targetY: target.y, duration,
        isActive: () => attemptId === attackAttempt && snapshot?.enemies.some(e => e.id === enemyId && !e.dead) });
    });
    socket.on('boss:attack', data => {
      const now = Date.now();
      zone = { id: now, ...toView(data), kind: 'ring', t0: now,
        delay: data.warn * 1000, dur: (data.warn + data.act) * 1000, r: data.range * 0.75 };
      const enemy = snapshot?.enemies[0];
      if (!enemy || snapshot.tier !== 1 || snapshot.attemptId !== attemptId) return;
      const action = { type: 'attack', t0: now, dur: zone.dur };
      enemyAction = action;
      const basic = data.basic ?? (data.kind === 'strike');
      const effect = data.sk >= 9 ? TLR.DATA.LORD_SKILLS[data.sk - 9] :
        data.sk >= 0 ? TLR.DATA.MONSTER_SKILL[data.sk + 1] :
        data.kind === 'fire' ? TLR.DATA.LORD_SKILLS[0] : data.kind === 'tail' ? TLR.DATA.LORD_SKILLS[2] : undefined;
      if (!basic && !effect) return;
      const origin = data.originX == null ? toView(data) : toView({ x: data.originX, y: data.originY });
      const reach = basic ? data.range : Math.min(data.range, 380);
      const target = data.originX != null ? toView(data) : data.kind === 'tail' ? origin : toView({
        x: data.x + Math.cos(data.angle) * reach,
        y: data.y + Math.sin(data.angle) * reach,
      });
      publish('enemy_skill', { attemptId, kind: enemy.kind, basic, effect, ...origin,
        targetX: target.x, targetY: target.y, duration: zone.dur / 1000,
        isActive: () => enemyAction === action });
    });
    socket.on('boss:stunned', () => { zone = null; enemyAction = null; });
    socket.on('boss:dead', () => { enemyAction = null; });
    socket.on('fx:cast', data => {
      const player = snapshot?.players.find(p => p.id === data.userId);
      const skillId = data.skillId ?? data.skillDefId;
      if (player?.classId && TLR.DATA.SKILLS[skillId]) {
        const source = toView(data);
        const target = toView({ x: data.aimX, y: data.aimY });
        const evolved = data.isEvolved ?? data.evolved;
        const action = { type: 'skill', skillId, t0: Date.now(), dur: 480 };
        playerActions.set(player.id, action);
        player.action = action;
        publish('skill_cast', { ...source, casterId: data.userId, cls: player.classId,
          skillId, evolved, targetX: target.x, targetY: target.y });
        if (skillId === 201) {
          publish('projectile', { ...source, dx: target.x - source.x, dy: target.y - source.y,
            duration: evolved ? 1.05 : 0.55, style: 'fire', impact: evolved ? 71 : 41 });
        } else if (skillId === 401) {
          const dx = data.aimX - data.x;
          const dy = data.aimY - data.y;
          const scale = (evolved ? 1300 : 440) / Math.hypot(dx, dy);
          publish('projectile', { ...source, dx: (target.x - source.x) * scale,
            dy: (target.y - source.y) * scale, duration: evolved ? 0.95 : 0.28, style: 'arrow' });
        }
      }
    });
    socket.on('fx:projectile', data => publish('projectile', {
      ...toView(data), dx: Math.cos(data.angle) * data.range * 0.75,
      dy: Math.sin(data.angle) * data.range * 0.58, duration: data.range / data.speed,
    }));
    socket.on('fx:explosion', data => publish('fx', { ...toView(data), kind: 'explode', r: data.radius * 0.75 }));
    socket.on('chat', data => publish('chat', data));
    socket.on('combo_started', data => publish('combo_started', data));
    socket.on('combo_resolved', data => publish('combo_resolved', data));
    socket.on('game:over', data => publish('game_over', data));
    socket.on('loot:result', reward => publish('reward_claimed', {
      ...reward, classCode: reward.kind === 'CLASS' ? reward.classId : undefined, rewardId: 'stage-chest',
    }));
    socket.on('error', data => publish('error', { ...data, req: data.event === 'input:move' ? 'move' : data.event === 'input:attack' ? 'basic_attack' : data.event }));
    socket.on('disconnect', () => { joined = false; });
    socket.on('connect', () => {
      if (roomId && !closed) join().catch(report);
    });

    try {
      await new Promise((resolve, reject) => {
        const timer = setTimeout(() => reject(new Error('게임 서버 연결 시간이 초과됐습니다.')), 5000);
        socket.once('connect', () => { clearTimeout(timer); resolve(); });
        socket.once('connect_error', error => { clearTimeout(timer); reject(error); });
        socket.connect();
      });
      if (roomCode) roomId = roomCode;
      else {
        const response = await fetch(serverUrl + '/api/rooms', { method: 'POST',
          headers: { Authorization: 'Bearer ' + token, 'Content-Type': 'application/json' }, body: '{}' });
        const result = await response.json();
        if (!response.ok || !result.ok) throw new Error(result.error?.message || '방을 만들 수 없습니다.');
        roomId = result.data.roomId;
        publicRoomCode = result.data.roomCode;
      }
      await join();
    } catch (error) {
      socket.close();
      throw error;
    }

    const request = (event, payload = {}) => {
      if (!joined) return Promise.reject(new Error('게임 서버에 다시 연결 중입니다.'));
      return emitAck(event, payload);
    };
    const commands = { ready: 'lobby:ready', start_run: 'game:start', retry: 'stage:retry', chat: 'chat' };
    return {
      mode: 'online', runId: roomId, roomCode: publicRoomCode ?? roomId, playerId,
      on(name, fn) {
        if (!handlers.has(name)) handlers.set(name, new Set());
        handlers.get(name).add(fn);
        if (replay.has(name)) fn(replay.get(name));
      },
      send(name, payload = {}) {
        if (commands[name]) {
          request(commands[name], { ...payload, attemptId }).catch(report);
          return;
        }
        if (!joined || !attemptId) return;
        if (name === 'basic_attack') {
          if (snapshot?.status !== 'COMBAT' || !snapshot.enemies.some(e => e.id === payload.targetId && !e.dead)) return;
          if (attackTargetId !== payload.targetId) nextAttackCheck = 0;
          rewardTarget = null;
          attackTargetId = payload.targetId;
          updateTargetAttack();
          return;
        }
        const input = { attemptId, seq: ++seq };
        if (name === 'move') {
          attackTargetId = null; chasing = false; rewardTarget = null;
          socket.emit('input:move', { ...input, ...toServer(payload) });
        } else if (name === 'combo_start' || name === 'combo_input') {
          socket.emit(name, { ...input, ...payload });
        } else if (name === 'cast_skill') {
          const point = toServer({ x: payload.targetX, y: payload.targetY });
          socket.emit('input:cast', { ...input, slot: toServerSlot(payload.slot), aimX: point.x, aimY: point.y });
        }
      },
      api: {
        openReward(rewardId, chestId) {
          if (!joined || !attemptId) return;
          attackTargetId = null;
          chasing = false;
          rewardTarget = { id: chestId, rewardId, startedAt: Date.now(), nextAt: 0, busy: false };
          updateRewardInteraction();
        },
        equip: inventoryId => request('loot:equip', { attemptId, inventoryId }),
        pickCard: (index, slot) => request('card:pick', { attemptId, index, slot: toServerSlot(slot) }),
        assignSkill: (skillId, slot) => request('skill:slot', { attemptId, skillId, slot: toServerSlot(slot) }),
      },
      close() { closed = true; socket.close(); },
    };
  }

  TLR.net = { createLocal, createOnline };
})();
