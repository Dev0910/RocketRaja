/* Fixed browser review scenarios. Claims and clocks exist only in this page. */
(() => {
 'use strict';
 const days = [
  { id: 'mon', name: 'Monday', short: 'Mon', kind: 'kk', amount: 5 },
  { id: 'tue', name: 'Tuesday', short: 'Tue', kind: 'boost', amount: 1 },
  { id: 'wed', name: 'Wednesday', short: 'Wed', kind: 'kk', amount: 10 },
  { id: 'thu', name: 'Thursday', short: 'Thu', kind: 'boost', amount: 1 },
  { id: 'fri', name: 'Friday', short: 'Fri', kind: 'kk', amount: 15 },
  { id: 'sat', name: 'Saturday', short: 'Sat', kind: 'cash', amount: 4 },
  { id: 'sun', name: 'Sunday', short: 'Sunday', kind: 'pull', amount: 1 }
 ];
 const pictures = {
  kk: 'assets/currency/kaju-katli.png',
  pull: 'assets/cards/shared-card-back.png'
 };
 const video = '<img class="daily-login-video" src="assets/daily-login/rewarded-ad-video.png" alt="">';
 const outcomeText = {
  cancelled: 'Ad closed early. Try again or collect today’s reward for free.',
  failed: 'The ad could not play. Try again.',
  unavailable: 'Ad unavailable. Check again later.',
  'save-error': 'Could not save the reward. Try again when saving is available.'
 };
 const keyIndex = id => days.findIndex(day => day.id === id);
 const hourMs = 3_600_000;

 window.createClassicDailyLogin = ({ state, query, open, renderSheet, refresh, patronFactor, sales, money }) => {
  const picker = document.getElementById('review-login-day');
  const outcome = document.getElementById('review-login-result');
  const entry = document.getElementById('daily-login-open');
  const claims = new Map();
  let week = 0, today = 2, selected = 2, boostUntil = 0, request = 0, watching = false, status = '';
  const isOpen = () => state.stack.at(-1)?.name === 'DailyLogin';
  const boosted = () => boostUntil > performance.now();
  const label = (index) => claims.has(index) ? 'Collected' : index < today ? 'Missed' : index === today ? 'Today' : 'Upcoming';

  function applySelection() {
   if (isOpen()) renderSheet();
   entry.classList.toggle('daily-login-ready', !claims.has(today));
  }

  function interrupt() {
   request++;
   watching = false;
   status = '';
  }

  function reset() {
   interrupt();
   claims.clear();
   week = boostUntil = 0;
   today = keyIndex(query.get('loginDay'));
   if (today < 0) today = 2;
   const initialClaims = query.has('loginClaims') ? query.get('loginClaims').split(',') : ['mon'];
   for (const id of initialClaims) {
    const index = keyIndex(id);
    if (index >= 0 && index <= today) claims.set(index, reward(index, 'free'));
   }
   selected = today;
   picker.value = days[today].id;
   if ([...outcome.options].some(option => option.value === query.get('loginResult'))) outcome.value = query.get('loginResult');
   applySelection();
  }

  function changeDay(index) {
   if (!days[index]) return;
   interrupt();
   today = selected = index;
   picker.value = days[today].id;
   applySelection();
  }

  function nextDay() {
   if (today === 6) { week++; claims.clear(); }
   changeDay((today + 1) % 7);
  }

  function reward(index, mode) {
   const { kind, amount } = days[index];
   const patron = kind === 'kk' || kind === 'pull' ? patronFactor() : 1;
   const quantity = amount * patron * (mode === 'double' ? 2 : 1);
   return { kind, quantity, cash: kind === 'cash' ? sales() * quantity * 3600 : 0 };
  }

  function rewardText(item, brief = false) {
   const { kind, quantity, cash } = item;
   if (kind === 'kk') return quantity + (brief ? ' KK' : ' Kaju Katli');
   if (kind === 'boost') return brief ? '2× for ' + quantity + 'h' : '2× earnings for ' + quantity + (quantity === 1 ? ' hour' : ' hours');
   if (kind === 'cash') return brief ? quantity + 'h cash' : money(cash) + ' · ' + quantity + 'h sales';
   return quantity + ' free ' + (quantity === 1 ? 'pull' : 'pulls');
  }

  function rewardIcon(kind) {
   if (kind === 'boost') return '<svg class="daily-login-reward-icon" aria-hidden="true" viewBox="0 0 24 24"><circle cx="12" cy="12" r="9.6" fill="#f2ca75" stroke="#906126" stroke-width="1.5"/><path d="M12 6v6l4 3" fill="none" stroke="#5c4528" stroke-width="1.7" stroke-linecap="round"/></svg>';
   if (kind === 'cash') return '<svg class="daily-login-reward-icon" aria-hidden="true" viewBox="0 0 24 24"><rect x="2" y="5" width="20" height="14" rx="2" fill="#d7e4bc" stroke="#536e51" stroke-width="1.4"/><text x="12" y="16" font-family="sans-serif" font-size="11" font-weight="700" fill="#355744" text-anchor="middle">₹</text></svg>';
   return '<img class="daily-login-reward-icon" src="' + pictures[kind] + '" alt="">';
  }

  const actionAmount = item => rewardText(item, item.kind !== 'cash');

  function show(from, day = '') {
   if (state.tab !== 'Home' || state.stack.length) return;
   interrupt();
   const index = keyIndex(day);
   selected = index >= 0 ? index : today;
   open('DailyLogin', from);
  }

  function select(id) {
   const index = keyIndex(id);
   if (!isOpen() || watching || index < 0) return;
   selected = index;
   status = '';
   applySelection();
  }

  function grant(index, item) {
   claims.set(index, item);
   if (item.kind === 'kk') state.kk += item.quantity;
   if (item.kind === 'pull') state.credits += item.quantity;
   if (item.kind === 'cash') state.dailyLoginCash = (state.dailyLoginCash || 0) + item.cash;
   if (item.kind === 'boost') boostUntil = Math.max(boostUntil, performance.now()) + item.quantity * hourMs;
   status = 'Reward collected.';
   refresh();
  }

  function claim(mode) {
   if (!isOpen() || watching || claims.has(selected) || selected > today) return;
   if (!(selected === today ? ['free', 'double'].includes(mode) : mode === 'recover')) return;
   const item = reward(selected, mode);
   if (item.kind === 'cash' && item.cash <= 0) return;
   if (['loading', 'save-error'].includes(state.condition)) return;
   if (mode === 'free') { grant(selected, item); return; }
   if (state.condition === 'unavailable' || outcome.value === 'unavailable') {
    status = outcomeText.unavailable;
    applySelection();
    return;
   }
   const index = selected, startWeek = week, result = outcome.value, token = ++request;
   watching = true;
   status = 'Watching ad…';
   applySelection();
   setTimeout(() => {
    if (token !== request || !isOpen() || startWeek !== week) return;
    watching = false;
    const settlement = state.condition === 'save-error' ? 'save-error' : result;
    if (settlement === 'completed') grant(index, item);
    else {
     status = settlement === 'cancelled' && mode === 'recover' ? 'Ad closed early. You can try again.' : outcomeText[settlement];
     applySelection();
    }
   }, 650);
  }

  function tile(day, index) {
   const phase = label(index);
   const item = claims.get(index) || reward(index, 'free');
   const sunday = index === 6;
   return `<button type="button" id="daily-login-day-${day.id}" class="daily-login-tile${index === 6 ? ' sunday' : ''}" data-action="DailyLoginSelect" data-param="${day.id}" data-state="${phase.toLowerCase()}" data-unity-collection-id="dailyLoginWeek" data-unity-template-id="DailyLoginDay" data-unity-item-key="${day.id}" data-unity-binding="dailyLoginTile" aria-pressed="${selected === index}" ${watching ? 'disabled' : ''}>
     ${sunday ? rewardIcon(item.kind) : ''}<strong>${day.short}</strong><span class="daily-login-tile-reward">${sunday ? '' : rewardIcon(item.kind)}<span>${rewardText(item, true)}</span></span><span class="daily-login-phase">${phase}</span>
   </button>`;
  }

  function button(id, mode, title, amount, disabled) {
   return `<button type="button" id="daily-login-${id}" data-action="DailyLoginClaim" data-param="${mode}" class="daily-login-claim${mode === 'free' ? ' secondary' : ''}" ${disabled ? 'disabled' : ''}>
     <span>${mode === 'free' ? '' : video}${title}</span>${amount ? '<small>' + amount + '</small>' : ''}
   </button>`;
  }

  function sheet() {
   const day = days[selected], phase = label(selected), picked = claims.get(selected) || reward(selected, 'free');
   const cashBlocked = picked.kind === 'cash' && picked.cash <= 0;
   const blocked = watching || cashBlocked || ['loading', 'save-error'].includes(state.condition);
   const adBlocked = blocked || state.condition === 'unavailable' || outcome.value === 'unavailable';
   let actions = '';
   if (phase === 'Today') {
    actions = button('free', 'free', 'Collect free', actionAmount(picked), blocked) +
     button('double', 'double', 'Watch ad · 2×', actionAmount(reward(selected, 'double')), adBlocked);
   } else if (phase === 'Missed') actions = button('recover', 'recover', 'Watch ad', '', adBlocked);

   const message = status || (state.condition === 'save-error' ? outcomeText['save-error'] :
    cashBlocked ? 'Stock a product to claim a sales payout.' :
    state.condition === 'loading' ? 'Loading rewards…' :
    actions && adBlocked ? outcomeText.unavailable : '');
   const detail = phase === 'Today' ? '' : '<p>' + rewardText(picked) + '</p>';
   const title = phase === 'Missed' ? 'Recover ' + day.name : day.name + ' reward';
   const summary = phase === 'Collected' ? 'Collected' : phase === 'Upcoming' ? 'Available on ' + day.name : '';
   const footer = `<div id="daily-login-selection" class="daily-login-detail ${phase.toLowerCase()}" data-unity-binding="dailyLoginSelection">
      <div class="daily-login-detail-copy"><h3>${title}</h3>${detail}${summary ? '<p class="daily-login-summary">' + summary + '</p>' : ''}</div>
      ${actions ? '<div class="daily-login-actions">' + actions + '</div>' : ''}
      <p id="daily-login-status" class="daily-login-status" data-unity-binding="dailyLoginSelection" role="status" aria-live="polite" ${message ? '' : 'hidden'}>${message}</p>
    </div><p class="daily-login-reset" id="daily-login-reset" data-unity-binding="dailyLoginReset">Resets Monday at 00:00 UTC</p>`;
   const body = '<p class="daily-login-rules">Collect today for free.<br>Missed a day? Watch an ad to recover it.</p>' +
    '<div class="daily-login-week" aria-label="Monday to Sunday rewards">' + days.map(tile).join('') + '</div>';
   return { title: 'Daily Login', body, footer };
  }

  const badge = () => '<span class="daily-login-boost" id="daily-login-boost" data-unity-binding="dailyLoginBoost" hidden></span>';
  let wasBoosted = false;
  function tick() {
   const active = boosted();
   if (wasBoosted && !active) refresh();
   wasBoosted = active;
   const node = document.getElementById('daily-login-boost');
   if (!node) return;
   node.hidden = !active;
   if (active) {
    const minutes = Math.ceil((boostUntil - performance.now()) / 60000);
    const remaining = minutes >= 60 ? Math.floor(minutes / 60) + 'h ' + minutes % 60 + 'm' : minutes + 'm';
    const text = '2× cash · ' + remaining;
    if (node.textContent !== text) node.textContent = text;
   }
  }

  picker.addEventListener('change', () => changeDay(keyIndex(picker.value)));
  outcome.addEventListener('change', () => { if (!watching) { status = ''; applySelection(); } });
  document.getElementById('review-login-next').addEventListener('click', nextDay);
  return { reset, show, sheet, select, claim, interrupt, boosted, badge, tick, isOpen,
   snapshot: () => ({ today: days[today].id, week, claims: [...claims.keys()].map(index => days[index].id), boostUntil }) };
 };
})();
