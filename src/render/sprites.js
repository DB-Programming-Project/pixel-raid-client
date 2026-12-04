/* 스프라이트 로더 & 드로잉
 * 시트 규격 (캐릭터 랩 / 몬스터 랩 원본 그대로):
 *  - 무직 용사  heroes/novice_{idle|walk|punch}.png : 96x88 셀, 행 = 아래·위·왼쪽·오른쪽, 발 기준 (44,77)
 *  - 직업 용사  heroes/{cls}_{side|up|down|attack|idle}.png : 120x92 셀, side/attack 은 오른쪽 기준(왼쪽은 반전), 발 기준 (57,80)
 *  - 해골 몬스터 monsters/skel_NN_walk.png 104 셀 16열x4행 (발 y=96) / _attack.png 128 셀 5열x4행 (발 y=108)
 * file:// 에서도 동작하도록 getImageData(픽셀 읽기)는 사용하지 않는다.
 */
(function () {
  const A = {}; const CLS = ['swordsman', 'mage', 'tank', 'archer'];
  const list = [];
  ['idle', 'walk', 'punch'].forEach(m => list.push(['novice_' + m, 'assets/heroes/novice_' + m + '.png']));
  CLS.forEach(c => ['side', 'up', 'down', 'attack', 'idle'].forEach(k => list.push([c + '_' + k, `assets/heroes/${c}_${k}.png`])));
  for (let i = 1; i <= 10; i++) { const n = String(i).padStart(2, '0'); list.push(['mon' + i + '_walk', `assets/monsters/skel_${n}_walk.png`], ['mon' + i + '_attack', `assets/monsters/skel_${n}_attack.png`]); }
  ['chest_class', 'chest_item', 'reward', 'logo', 'cursor_normal', 'cursor_interact', 'cursor_combat'].forEach(k => list.push([k, `assets/ui/${k}.png`]));

  function load(onProgress) {
    let done = 0;
    return Promise.all(list.map(([k, src]) => new Promise((res, rej) => {
      const im = new Image(); im.onload = () => { A[k] = im; onProgress && onProgress(++done / list.length); res(); };
      im.onerror = () => rej(new Error('이미지 로드 실패: ' + src)); im.src = src;
    })));
  }

  // 임시 캔버스 (틴트 / 디졸브)
  const tmp = document.createElement('canvas'); tmp.width = tmp.height = 160; const tg = tmp.getContext('2d');
  // 디졸브 마스크: 2px 블록 노이즈를 10단계로 미리 만든다
  const MASKS = []; (function () {
    const N = 80, vals = []; for (let i = 0; i < N * N; i++) vals.push(Math.random());
    for (let lv = 0; lv <= 10; lv++) { const c = document.createElement('canvas'); c.width = c.height = 160; const g = c.getContext('2d'); g.fillStyle = '#000';
      for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { const bias = (y / N) * 0.35; if (vals[y * N + x] * 0.65 + bias > lv / 10) g.fillRect(x * 2, y * 2, 2, 2); }
      MASKS.push(c); }
  })();

  // fx: { flash:0..1 흰색, tint:'#rrggbb', tintA, alpha, dissolve:0..1(0=온전) , flip }
  function blit(g, im, sx, sy, sw, sh, dx, dy, dw, dh, fx = {}) {
    const flip = fx.flip;
    if (!fx.flash && !fx.tint && !(fx.dissolve > 0)) {
      g.save(); if (fx.alpha != null) g.globalAlpha *= fx.alpha;
      if (flip) { g.translate(dx + dw, dy); g.scale(-1, 1); g.drawImage(im, sx, sy, sw, sh, 0, 0, dw, dh); }
      else g.drawImage(im, sx, sy, sw, sh, dx, dy, dw, dh);
      g.restore(); return;
    }
    tg.clearRect(0, 0, 160, 160); tg.globalCompositeOperation = 'source-over'; tg.globalAlpha = 1;
    tg.drawImage(im, sx, sy, sw, sh, 0, 0, sw, sh);
    if (fx.dissolve > 0) { tg.globalCompositeOperation = 'destination-in'; tg.drawImage(MASKS[Math.min(10, Math.round(fx.dissolve * 10))], 0, 0); }
    if (fx.tint) { tg.globalCompositeOperation = 'source-atop'; tg.globalAlpha = fx.tintA == null ? 0.6 : fx.tintA; tg.fillStyle = fx.tint; tg.fillRect(0, 0, sw, sh); tg.globalAlpha = 1; }
    if (fx.flash) { tg.globalCompositeOperation = 'source-atop'; tg.globalAlpha = Math.min(1, fx.flash); tg.fillStyle = '#ffffff'; tg.fillRect(0, 0, sw, sh); tg.globalAlpha = 1; }
    tg.globalCompositeOperation = 'source-over';
    g.save(); if (fx.alpha != null) g.globalAlpha *= fx.alpha;
    if (flip) { g.translate(dx + dw, dy); g.scale(-1, 1); g.drawImage(tmp, 0, 0, sw, sh, 0, 0, dw, dh); }
    else g.drawImage(tmp, 0, 0, sw, sh, dx, dy, dw, dh);
    g.restore();
  }

  const ROW = { down: 0, up: 1, left: 2, right: 3 };
  // 무직 용사. mode: idle|walk|punch  t: 초 (punch 는 행동 경과 초)
  function novice(g, mode, dir, t, x, y, s = 1, fx) {
    const im = A['novice_' + mode]; const n = mode === 'idle' ? 6 : mode === 'walk' ? 12 : 18;
    const f = mode === 'punch' ? Math.min(17, Math.floor(t * 20)) : Math.floor(t * (mode === 'idle' ? 6 : 14)) % n;
    blit(g, im, f * 96, ROW[dir] * 88, 96, 88, Math.round(x - 44 * s), Math.round(y - 77 * s), 96 * s, 88 * s, fx);
  }
  const ATK_D = [50, 50, 50, 50, 65, 65, 75, 75];
  // 직업 용사. mode: idle|walk|attack
  function hero(g, cls, mode, dir, faceX, t, x, y, s = 1, fx = {}) {
    let im, f = 0, flip = false;
    if (mode === 'attack') {
      im = A[cls + '_attack']; let ms = t * 1000, acc = 0; f = 7; for (let i = 0; i < 8; i++) { acc += ATK_D[i]; if (ms < acc) { f = i; break; } }
      flip = faceX < 0;
    } else if (dir === 'up' || dir === 'down') {
      im = A[cls + '_' + dir]; f = mode === 'walk' ? Math.floor(t * 7) % 4 : 0;
    } else if (mode === 'walk') { im = A[cls + '_side']; f = Math.floor(t * 14) % 12; flip = dir === 'left'; }
    else { im = A[cls + '_idle']; flip = dir === 'left'; }
    const bob = mode === 'idle' ? Math.round(Math.sin(t * 3) * 0.6) : 0;
    blit(g, im, f * 120, 0, 120, 92, Math.round(x - 57 * s), Math.round(y - 80 * s + bob), 120 * s, 92 * s, Object.assign({}, fx, { flip }));
  }
  // 해골 몬스터. mode: walk|idle|attack
  function monster(g, kind, mode, dir, t, x, y, s = 1, fx) {
    if (mode === 'attack') {
      const im = A['mon' + kind + '_attack']; const f = Math.min(4, Math.max(0, Math.floor(t * 5)));
      blit(g, im, f * 128, ROW[dir] * 128, 128, 128, Math.round(x - 64 * s), Math.round(y - 108 * s), 128 * s, 128 * s, fx);
    } else {
      const im = A['mon' + kind + '_walk']; const f = mode === 'walk' ? Math.floor(t * 16) % 16 : (Math.floor(t * 4) % 4) * 4;
      blit(g, im, f * 104, ROW[dir] * 104, 104, 104, Math.round(x - 52 * s), Math.round(y - 96 * s), 104 * s, 104 * s, fx);
    }
  }
  function chest(g, kind, frame, x, y, s = 1, fx) {
    const im = A[kind === 'CLASS' ? 'chest_class' : 'chest_item'];
    blit(g, im, Math.min(15, frame) * 80, 0, 80, 80, Math.round(x - 40 * s), Math.round(y - 70 * s), 80 * s, 80 * s, fx);
  }

  TLR.sprites = { load, A, novice, hero, monster, chest, blit, CLS };
})();
