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
    let enemyAction, deathTime;
    let joined = false, closed = false;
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
      enemyAction = null; deathTime = null;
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
        players: state.members.map((p, i) => ({ id: p.userId, nick: p.nickname, seat: i + 1, ready: p.ready })),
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
      const art = TLR.DATA.MONSTERS[state.boss?.monsterId] ? state.boss.monsterId : (state.boss?.isBoss ? 10 : 1);
      const status = phase === 'failed' ? 'FAILED' : ['cleared', 'loot', 'portal'].includes(phase) ? 'REWARD' : 'COMBAT';
      const enemy = state.boss && toView(state.boss);
      const previousEnemy = snapshot?.attemptId === attemptId ? snapshot.enemies[0] : null;
      if (state.boss?.hp <= 0) deathTime ??= now;
      snapshot = {
        status, tier, stageNo, attemptId, serverTime: now, hostId: runState?.hostId,
        players: state.players.map((p, i) => {
          if (p.id === playerId && Number.isSafeInteger(p.lastInputSeq)) seq = Math.max(seq, p.lastInputSeq);
          const skills = {}, evolved = {};
          for (const skill of p.skills || []) {
            if (skill.slot && TLR.DATA.SKILLS[skill.skillId]) skills[fromServerSlot(skill.slot)] = skill.skillId;
            evolved[skill.skillId] = skill.isEvolved;
          }
          return {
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
        enemies: state.boss ? [{
          ...enemy, id: 'boss', kind: art, name: TLR.DATA.MONSTERS[art].name,
          hp: state.boss.hp, maxHp: state.boss.maxHp, dead: state.boss.hp <= 0, diedAt: deathTime,
          boss: state.boss.isBoss, slowed: state.boss.slow > 0, dir: enemyDirections[state.boss.dir] || 'down',
          moving: previousEnemy && Math.hypot(enemy.x - previousEnemy.x, enemy.y - previousEnemy.y) > 0.5,
          action: tier === 1 && status === 'COMBAT' ? enemyAction : null,
        }] : [],
        mode: state.mode,
        chests: state.groundDrop ? [{
          ...toView(state.groundDrop), id: 'ground-weapon', rewardId: state.groundDrop.rewardId,
          kind: 'ITEM',
        }] : chest && phase === 'loot' && !state.reward ? [{
          ...toView(chest), id: 'stage-chest', rewardId: 'stage-chest', kind: state.stage <= 4 ? 'CLASS' : 'ITEM',
        }] : [],
        portal: portal && phase === 'portal' ? { ...toView(portal), readyAt: 0 } : null,
        zones: zone && now < zone.t0 + zone.dur && phase === 'combat' ? [zone] : [],
        projectiles: [], gauge: state.coop?.gauge || 0,
        comboInput: state.coop?.combo, barrier: state.coop?.barrier, combo: null, cards: state.players.find(p => p.id === playerId)?.cards?.map(card => ({ ...card, slots: card.slots.map(fromServerSlot) })) ?? null,
      };
      publish('snapshot', snapshot, true);
    });
    socket.on('fx:hit', data => publish('damage', {
      ...toView(data), targetId: data.target, targetType: typeof data.target === 'string' ? 'enemy' : 'player',
      amount: data.amount, heal: data.heal, crit: data.crit,
    }));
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
    socket.on('boss:dead', () => { deathTime ??= Date.now(); enemyAction = null; });
    socket.on('fx:cast', data => {
      const player = snapshot?.players.find(p => p.id === data.userId);
      if (player?.classId && TLR.DATA.SKILLS[data.skillDefId]) {
        const target = toView({ x: data.aimX, y: data.aimY });
        publish('skill_cast', { ...toView(data), casterId: data.userId, cls: player.classId,
          skillId: data.skillDefId, evolved: data.evolved, targetX: target.x, targetY: target.y });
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
        const input = { attemptId, seq: ++seq };
        if (name === 'move') socket.emit('input:move', { ...input, ...toServer(payload) });
        else if (name === 'basic_attack') {
          const target = snapshot?.enemies.find(enemy => enemy.id === payload.targetId && !enemy.dead);
          if (target) {
            const point = toServer(target);
            socket.emit('input:attack', { ...input, aimX: point.x, aimY: point.y });
          }
        } else if (name === 'combo_start' || name === 'combo_input') {
          socket.emit(name, { ...input, ...payload });
        } else if (name === 'cast_skill') {
          const point = toServer({ x: payload.targetX, y: payload.targetY });
          socket.emit('input:cast', { ...input, slot: toServerSlot(payload.slot), aimX: point.x, aimY: point.y });
        }
      },
      api: {
        openReward: (rewardId, chestId) => (chestId === 'ground-weapon'
          ? request('loot:pickup', { attemptId, rewardId })
          : request('chest:open', { attemptId })).catch(report),
        equip: inventoryId => request('loot:equip', { attemptId, inventoryId }),
        pickCard: (index, slot) => request('card:pick', { attemptId, index, slot: toServerSlot(slot) }),
        assignSkill: (skillId, slot) => request('skill:slot', { attemptId, skillId, slot: toServerSlot(slot) }),
      },
      close() { closed = true; socket.close(); },
    };
  }

  TLR.net = { createLocal, createOnline };
})();
