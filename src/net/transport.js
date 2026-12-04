/* 네트워크 어댑터
 * 게임 화면(main.js)은 이 인터페이스만 사용한다:
 *   t.on(event, fn)              // S→C 이벤트 구독 (snapshot, damage, reward_claimed ...)
 *   t.send(event, payload)       // C→S 실시간 명령 (move, basic_attack, cast_skill ...)
 *   t.api.openReward(...)        // REST (A 서비스)
 * mode 'local'  : LocalServer (오프라인 · AI 동료)
 * mode 'online' : Socket.IO + REST (/api/v1)  ← B/A 서버 준비되면 config.js 의 SERVER_URL 만 채우면 됨
 */
(function () {
  const uuid = () => (crypto.randomUUID ? crypto.randomUUID() : 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, c => { const r = Math.random() * 16 | 0; return (c === 'x' ? r : (r & 3 | 8)).toString(16); }));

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

  // ───── 온라인 (실서버 연동용 골격 · 서버 기능 정의서 06/07장 기준) ─────
  async function createOnline({ serverUrl, loginId, password, nickname, roomCode }) {
    if (!window.io) throw new Error('socket.io 클라이언트가 로드되지 않았습니다. index.html 의 socket.io 스크립트 주석을 해제하세요.');
    let token = null;
    const rest = async (method, path, body, idem = true) => {
      const headers = { 'Content-Type': 'application/json' };
      if (token) headers.Authorization = 'Bearer ' + token;
      if (idem && method !== 'GET') headers['Idempotency-Key'] = uuid();
      const res = await fetch(serverUrl + '/api/v1' + path, { method, headers, body: body ? JSON.stringify(body) : undefined });
      const json = await res.json().catch(() => ({}));
      if (!res.ok) throw Object.assign(new Error((json.error && json.error.message) || res.statusText), { code: json.error && json.error.code });
      return json;
    };
    const auth = await rest('POST', '/auth/login', { loginId, password }, false);
    token = auth.accessToken;
    const run = roomCode ? await rest('POST', '/runs/join', { roomCode }) : await rest('POST', '/runs', {});
    const socket = window.io(serverUrl + '/raid', { auth: { token }, transports: ['websocket'] });
    let seq = 0; let lastEventSeq = '0';
    socket.on('connect', () => socket.emit('join_run', { runId: run.runId, lastEventSeq }));
    socket.onAny((e, p) => { if (p && p.eventSeq) lastEventSeq = p.eventSeq; });
    let attemptId = null; socket.on('snapshot', s => { if (s.attemptId) attemptId = s.attemptId; });
    return {
      mode: 'online', runId: run.runId, roomCode: run.roomCode, playerId: run.playerId,
      on: (e, fn) => (e === '*' ? socket.onAny(fn) : socket.on(e, fn)),
      send: (e, p = {}) => {
        const realtime = ['move', 'basic_attack', 'cast_skill', 'combo_start', 'combo_input'];
        const payload = Object.assign({ runId: run.runId }, p, realtime.includes(e) ? { attemptId, seq: ++seq } : { requestId: uuid() });
        socket.emit(e, payload);
      },
      api: {
        fillBots: () => {},
        openReward: rewardId => rest('POST', `/runs/${run.runId}/rewards/${rewardId}/open`, {}),
        equip: inventoryId => rest('POST', `/runs/${run.runId}/inventory/${inventoryId}/equip`, {}),
        selectAugment: (offerId, optionId) => rest('POST', `/runs/${run.runId}/augments/${offerId}/select`, { optionId }),
      },
      close: () => socket.close(),
    };
  }

  TLR.net = { createLocal, createOnline };
})();
