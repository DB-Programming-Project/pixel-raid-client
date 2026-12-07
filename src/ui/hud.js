/* DOM HUD — snapshot 을 받아 파티창·스킬바·보스바·모달을 갱신 */
(function () {
  const D = TLR.DATA; const $ = id => document.getElementById(id);
  const esc = s => String(s).replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
  const clsName = c => (c ? D.CLASSES[c].name : '무직');
  const clsColor = c => (c ? D.CLASSES[c].color : '#f2efe6');
  const WEAPON_ICON = { swordsman: '🗡️', mage: '🪄', tank: '🛡️', archer: '🏹' };

  function toast(msg, kind = '') {
    const el = document.createElement('div'); el.className = 'toast ' + kind; el.textContent = msg; $('toasts').appendChild(el);
    setTimeout(() => el.remove(), kind === 'err' ? 1600 : 2800);
    while ($('toasts').children.length > 4) $('toasts').firstChild.remove();
  }
  function chat(nick, msg, sys) {
    const el = document.createElement('div'); el.innerHTML = sys ? `<i style="color:#a99cc0">${esc(msg)}</i>` : `<b>${esc(nick)}</b> ${esc(msg)}`;
    $('chatLog').appendChild(el); while ($('chatLog').children.length > 7) $('chatLog').firstChild.remove();
  }
  let bannerTimer = null;
  function banner(text, sub, ms = 2200) { $('bnText').textContent = text; $('bnSub').textContent = sub || ''; $('banner').classList.add('show'); clearTimeout(bannerTimer); bannerTimer = setTimeout(() => $('banner').classList.remove('show'), ms); }

  // ── 스킬바
  const SLOTS = ['A', 'Q', 'W', 'E', 'R']; let barBuilt = false;
  function buildBar(onSlot) {
    const sb = $('skillbar'); sb.innerHTML = '';
    SLOTS.forEach(k => { const b = document.createElement('button'); b.className = 'slot'; b.id = 'slot' + k; b.innerHTML = `<b>${k === 'A' ? '좌클릭' : k}</b><span></span><div class="cd"></div><p class="cdt"></p>`; if (k !== 'A') b.onclick = () => onSlot(k); sb.appendChild(b); });
    barBuilt = true;
  }
  function updateBar(me) {
    if (!barBuilt || !me) return;
    SLOTS.forEach(k => {
      const b = $('slot' + k); const span = b.querySelector('span'), cd = b.querySelector('.cd'), cdt = b.querySelector('.cdt');
      let name, total, left = me.cds[k] || 0, locked = false, evo = false, tip = '';
      if (k === 'A') { name = me.classId ? (D.CLASSES[me.classId].ranged ? '원거리 공격' : '기본 공격') : '원투'; total = me.classId ? D.CLASSES[me.classId].atkMs / 1000 : 0.9; tip = '적을 좌클릭'; }
      else {
        const sid = me.skills[k];
        if (!sid) { locked = true; name = k === 'R' ? '궁극기' : '잠김'; tip = me.classId ? '1-10 보스 증강으로 획득' : '직업 획득 후 사용'; }
        else { const s = D.SKILLS[sid]; evo = !!me.evolved[sid]; name = evo ? s.evo : s.name; total = s.cd; tip = `${name} · 재사용 ${s.cd}s${s.mp ? ' · MP ' + s.mp : ''}\n${s.desc}`; if (me.mp < s.mp) locked = locked; }
      }
      if (span.textContent !== name) span.textContent = name;
      b.title = tip; b.classList.toggle('locked', locked); b.classList.toggle('evo', evo); b.classList.toggle('ready', !locked && left <= 0 && k !== 'A');
      const r = total ? Math.min(1, left / total) : 0; cd.style.height = (locked ? 0 : r * 100) + '%'; span.style.opacity = !locked && left > 0.05 && k !== 'A' ? 0.25 : 1; cdt.textContent = !locked && left > 0.05 && k !== 'A' ? (left < 1 ? left.toFixed(1) : Math.ceil(left)) : '';
    });
  }

  // ── 파티 · 내 상태 · 스테이지
  let partyKey = '';
  function update(snap0, meId, hiding) {
    // 직업 각성 연출 중인 플레이어는 연출이 끝날 때까지 무직으로 표시
    const snap = hiding && Object.keys(hiding).length ? Object.assign({}, snap0, { players: snap0.players.map(p => (hiding[p.id] ? Object.assign({}, p, { classId: null, skills: { Q: null, W: null, E: null, R: null } }) : p)) }) : snap0;
    const me = snap.players.find(p => p.id === meId);
    // 파티
    const key = snap.players.map(p => [p.id, p.classId, p.level, p.dead].join()).join('|');
    if (key !== partyKey) {
      partyKey = key;
      $('party').innerHTML = snap.players.map(p => `<div class="pf ${p.id === meId ? 'me' : ''} ${p.dead ? 'dead' : ''}" id="pf${p.id}" style="border-left-color:${clsColor(p.classId)}"><div class="l1"><b>${esc(p.nick)}</b><small>Lv.${p.level} ${clsName(p.classId)}${p.id === snap.hostId ? ' 👑' : ''}</small></div><div class="hpb"><i></i></div><div class="mpb"><i></i></div></div>`).join('');
    }
    snap.players.forEach(p => { const el = $('pf' + p.id); if (!el) return; el.querySelector('.hpb i').style.width = (p.hp / p.maxHp * 100) + '%'; el.querySelector('.mpb i').style.width = (p.maxMp ? p.mp / p.maxMp * 100 : 0) + '%'; });
    if (me) {
      $('myName').textContent = `Lv.${me.level} ${me.nick}`; $('myClass').textContent = clsName(me.classId) + (me.weapon ? ' · ' + D.ITEM_BY_ID[me.weapon].name : ''); $('myClass').style.color = clsColor(me.classId);
      $('myHp').style.width = (me.hp / me.maxHp * 100) + '%'; $('myHpT').textContent = `${me.hp} / ${me.maxHp}`;
      $('myMp').style.width = (me.maxMp ? me.mp / me.maxMp * 100 : 0) + '%'; $('myMpT').textContent = me.maxMp ? `${me.mp} / ${me.maxMp}` : 'MP 없음 (무직)';
      updateBar(me);
    }
    // 스테이지 정보
    const st = D.STAGES[snap.stageNo - 1];
    $('stTitle').textContent = snap.mode === 'PRACTICE' ? '연습장' : `STAGE ${snap.tier || 1}-${snap.stageNo}`;
    const alive = snap.enemies.filter(e => !e.dead).length;
    let sub = '';
    if (snap.mode === 'PRACTICE') sub = alive ? `남은 적 ${alive}마리` : '다음 해골 무리 대기 중';
    else if (snap.status === 'COMBAT') sub = `${snap.enemies[0]?.name || D.MONSTERS[st.main].name} · 남은 적 ${alive}`;
    else if (snap.status === 'REWARD') sub = snap.portal ? '보상 완료 · 포탈로 이동하세요 (방장)' : st.reward === 'AUGMENT' ? '레벨업! 스킬 증강을 선택하세요' : '상자를 열어 보상을 받으세요';
    else if (snap.status === 'FAILED') sub = '전멸 · 재도전 대기';
    else if (snap.status === 'COMPLETED') sub = '1단계 정복 완료';
    $('stSub').textContent = sub;
    const boss = snap.enemies.find(e => e.boss && !e.dead);
    $('bossBar').hidden = !boss;
    if (boss) { $('bossName').textContent = '👑 ' + boss.name; $('bossFill').style.width = (boss.hp / boss.maxHp * 100) + '%'; $('bossHp').textContent = `${boss.hp} / ${boss.maxHp}`; }
    // 합동 게이지
    $('gaugeFill').style.width = snap.gauge + '%';
    const allCls = snap.players.every(p => p.classId);
    $('slotG').classList.toggle('full', snap.gauge >= 100 && allCls && !snap.combo);
    $('slotG').classList.toggle('locked', !allCls);
    $('slotG').title = allCls ? `합동 필살기 · 게이지 ${snap.gauge}%` : '4명 모두 직업을 얻으면 해금';
  }

  // ── 로비
  function lobby(state, meId, drawPortrait) {
    const seats = $('seats'); seats.innerHTML = '';
    for (let i = 0; i < 4; i++) {
      const p = state.players.find(q => q.seat === i);
      const d = document.createElement('div');
      if (!p) { d.className = 'seat empty'; d.innerHTML = '빈 자리<br><small>참가 대기</small>'; }
      else {
        d.className = 'seat' + (p.ready ? ' ready' : '');
        d.innerHTML = `<canvas width="96" height="88"></canvas><div class="nm">${esc(p.nick)}${p.id === state.hostId ? ' 👑' : ''}</div><div class="tag">${p.id === meId ? '나' : p.isBot ? 'AI 동료' : '플레이어'} · Lv.1 무직</div><div class="st">${p.ready ? '준비 완료' : '대기 중'}</div>`;
        drawPortrait(d.querySelector('canvas'), i);
      }
      seats.appendChild(d);
    }
    const me = state.players.find(p => p.id === meId);
    $('btnReady').textContent = me && me.ready ? '준비 해제' : '준비';
    const can = state.players.length === 4 && state.players.every(p => p.ready) && state.hostId === meId;
    $('btnStart').disabled = !can;
    $('btnBots').disabled = state.players.length >= 4;
    $('lobbyHint').textContent = state.players.length < 4 ? `${state.players.length}/4명 · 4명이 모여야 시작할 수 있어요 (3인 시작 불가)` : can ? '모두 준비 완료! 레이드를 시작하세요.' : '4명이 모두 준비해야 방장이 시작할 수 있어요.';
  }

  // ── 모달
  function show(id, on = true) { $(id).hidden = !on; }
  function augment(offer, onPick) {
    $('augCards').innerHTML = '';
    offer.options.forEach(o => {
      const s = D.SKILLS[o.skillId]; const c = document.createElement('button'); c.className = 'card';
      c.innerHTML = o.kind === 'NEW'
        ? `<div class="k new">NEW · ${o.slot} 슬롯${s.ult ? ' · 궁극기' : ''}</div><h4>${esc(s.name)}</h4><p>${esc(s.desc)}</p><div class="meta">재사용 ${s.cd}s${s.mp ? ' · MP ' + s.mp : ''}</div>`
        : `<div class="k evo">진화 · ${o.slot} 슬롯</div><h4>${esc(s.name)} → ${esc(s.evo)}</h4><p>위력 1.6배 + 강화 효과</p><div class="meta">기존 ${esc(s.name)} 강화</div>`;
      c.onclick = () => { show('augmentModal', false); onPick(o); };
      $('augCards').appendChild(c);
    });
    show('augmentModal');
  }
  function onlineAugment(cards, onPick) {
    const container = $('augCards');
    container.replaceChildren();
    cards.forEach((card, index) => {
      const panel = document.createElement('div');
      panel.className = 'card';
      const title = document.createElement('h4');
      title.textContent = card.name;
      panel.append(title);
      let select;
      if (card.kind === 'LEARN') {
        select = document.createElement('select');
        select.setAttribute('aria-label', card.name + ' 슬롯');
        for (const slot of card.slots) select.add(new Option(slot, slot));
        panel.append(select);
      }
      const button = document.createElement('button');
      button.className = 'btn';
      button.textContent = card.kind === 'LEARN' ? '배우기' : card.kind === 'EVOLVE' ? '진화' : 'Lv.' + card.skillLevel + ' 강화';
      button.onclick = async () => {
        const buttons = Array.from(container.querySelectorAll('button'));
        buttons.forEach(b => { b.disabled = true; });
        try { await onPick(index, select?.value); show('augmentModal', false); }
        catch (err) { toast(err.message, 'err'); }
        finally { buttons.forEach(b => { b.disabled = false; }); }
      };
      panel.append(button);
      container.append(panel);
    });
    show('augmentModal');
  }
  function itemHtml(inv, item, btn) {
    const R = D.RARITY[item.rarity]; const st = Object.entries(item.stats).map(([k, v]) => ({ atk: '공격력', hp: '체력', spd: '공속', crit: '치명', vamp: '흡혈', cdr: '쿨감' }[k] + ' +' + v + (k === 'atk' || k === 'hp' ? '' : '%'))).join(' · ');
    return `<div class="item" style="color:${R.color}"><div class="ic">${WEAPON_ICON[item.cls]}</div><div><div class="nm" style="color:${R.color}">${esc(item.name)} <small>[${R.name}]</small></div><div class="st">${D.CLASSES[item.cls].name} 전용 · ${st}</div></div><div class="eq">${btn || ''}</div></div>`;
  }
  function itemModal(item, cur, onEquip) {
    $('itemTitle').textContent = '무기 획득!';
    $('itemBody').innerHTML = itemHtml(null, item) + (cur ? `<p class="sub">현재 장착: ${esc(cur.name)} (공격력 +${cur.stats.atk})</p>` : '<p class="sub">현재 장착한 무기가 없어요.</p>');
    $('btnEquip').onclick = () => { show('itemModal', false); onEquip(); };
    $('btnKeep').onclick = () => show('itemModal', false);
    show('itemModal');
  }
  function inventory(me, onEquip) {
    const list = me && me.inventory || [];
    $('invList').innerHTML = list.length ? '' : '<p class="sub">아직 획득한 무기가 없어요. (1-5 ~ 1-9 보상 상자)</p>';
    list.forEach(inv => {
      const it = D.ITEM_BY_ID[inv.itemId]; const wrap = document.createElement('div');
      wrap.innerHTML = itemHtml(inv, it, inv.isEquipped ? '<b style="color:#7dff9a">장착 중</b>' : '<button class="btn">장착</button>');
      const b = wrap.querySelector('button'); if (b) b.onclick = () => onEquip(inv.inventoryId);
      $('invList').appendChild(wrap.firstChild);
    });
  }
  function onlineSlots(skills, canEdit, onSlot) {
    if (!skills.length) return;
    const heading = document.createElement('h4');
    heading.textContent = '보유 스킬';
    $('invList').append(heading);
    for (const skill of skills) {
      const spec = D.SKILLS[skill.skillId];
      if (!spec) continue;
      const row = document.createElement('label');
      row.textContent = spec.name + ' Lv.' + skill.skillLevel + ' ';
      const select = document.createElement('select');
      for (const slot of ['', ...(spec.ult ? ['R'] : ['Q', 'W', 'E'])]) select.add(new Option(slot || '해제', slot));
      select.value = skill.slot || '';
      select.disabled = !canEdit;
      select.onchange = async () => {
        select.disabled = true;
        try { await onSlot(skill.skillId, select.value || null); }
        catch (err) { select.value = skill.slot || ''; toast(err.message, 'err'); }
        finally { select.disabled = !canEdit; }
      };
      row.append(select);
      $('invList').append(row);
    }
  }
  function result(snap, meId) {
    const ms = snap.serverTime - snap.startedAt; const mm = Math.floor(ms / 60000), ss = Math.floor(ms / 1000) % 60;
    $('resSub').textContent = `클리어 시간 ${mm}분 ${String(ss).padStart(2, '0')}초 · 처치 ${snap.kills}`;
    $('resTable').innerHTML = `<table class="res"><tr><th>플레이어</th><th>직업</th><th>레벨</th><th>무기</th><th>피해량</th><th>처치</th><th>회복</th><th>쓰러짐</th></tr>${snap.players.map(p => `<tr style="${p.id === meId ? 'color:#ffe3a2' : ''}"><td>${esc(p.nick)}</td><td style="color:${clsColor(p.classId)}">${clsName(p.classId)}</td><td>Lv.${p.level}</td><td>${p.weapon ? esc(D.ITEM_BY_ID[p.weapon].name) : '-'}</td><td>${p.stats.dmg.toLocaleString()}</td><td>${p.stats.kills}</td><td>${p.stats.heal}</td><td>${p.stats.deaths}</td></tr>`).join('')}</table>`;
    show('resultOverlay');
  }

  TLR.hud = { toast, chat, banner, buildBar, update, lobby, show, augment, onlineAugment, itemModal, inventory, onlineSlots, result, esc };
})();
