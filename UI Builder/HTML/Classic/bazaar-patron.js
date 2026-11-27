/* Review fixtures for the new rewarded placement. Outcome controls live outside the game. */
(() => {
 'use strict';
 const visitMs = 20_000, boostMs = 7_200_000;
 const results = ['completed', 'cancelled', 'failed', 'unavailable', 'save-error'];
 const messages = {
  cancelled: 'Ad closed early. You can try again.',
  failed: 'The ad could not play. You can try again.',
  unavailable: 'Ad unavailable. Try again when one is ready.',
  'save-error': 'The boost could not be saved. You can try again.'
 };

 window.createClassicBazaarPatron = ({ state, open, close, renderSheet, refreshIncome, visitBlocked = () => false }) => {
  const invitation = document.getElementById('bazaar-patron-invitation');
  const reviewResult = document.getElementById('review-patron-result');
  const artwork = 'assets/bazaar-patron/merchant.png';
  let visitWait, visitUntil, boostUntil, lastTick, eligibleLastTick, watching, result, attempt;
  const now = () => performance.now();
  const waiting = (min, max) => (min + Math.random() * (max - min)) * 60_000;
  const active = () => boostUntil > now();
  const isOpen = () => state.stack.at(-1)?.name === 'BazaarPatron';
  const adReady = () => !['loading', 'unavailable', 'save-error'].includes(state.condition);
  const eligible = () => !document.hidden && state.tab === 'Home' && !state.stack.length &&
   state.levels?.[0] > 0 && adReady() && !active() && !visitBlocked();

  function reset() {
   visitWait = waiting(2, 4);
   visitUntil = boostUntil = 0;
   lastTick = now();
   eligibleLastTick = false;
   watching = false;
   result = '';
   attempt = (attempt || 0) + 1;
   invitation.hidden = true;
  }

  function dismiss() {
   attempt++;
   watching = false;
   visitUntil = 0;
   visitWait = waiting(6, 10);
   eligibleLastTick = false;
   result = '';
   invitation.hidden = true;
  }

  function countdown() {
   const seconds = Math.max(0, Math.ceil((boostUntil - now()) / 1000));
   const minutes = Math.floor(seconds / 60);
   return minutes >= 60 ? Math.floor(minutes / 60) + 'h ' + (minutes % 60) + 'm' :
    minutes > 0 ? minutes + 'm ' + String(seconds % 60).padStart(2, '0') + 's' : seconds + 's';
  }

  const badge = () => '<span id="bazaar-patron-countdown" class="patron-countdown" data-unity-binding="patronCountdown" hidden></span>';

  function updateBadge() {
   const label = document.getElementById('bazaar-patron-countdown');
   if (!label) return;
   const enabled = active();
   label.hidden = !enabled;
   label.closest('.classic-income').classList.toggle('patron-boost-active', enabled);
   if (enabled) {
    const text = '2× rewards · ' + countdown();
    if (label.textContent !== text) label.textContent = text;
   }
  }

  function tick() {
   const time = now();
   const allowed = eligible();
   if (boostUntil && time >= boostUntil) {
    boostUntil = 0;
    visitWait = waiting(6, 10);
    refreshIncome();
   }
   if (visitUntil && time >= visitUntil && !isOpen()) dismiss();
   if (allowed && eligibleLastTick && !visitUntil) visitWait -= time - lastTick;
   if (allowed && !visitUntil && visitWait <= 0) visitUntil = time + visitMs;
   lastTick = time;
   eligibleLastTick = allowed;
   invitation.hidden = !allowed || time >= visitUntil;
   updateBadge();
  }

  function offer(from) {
   if (!eligible() || now() >= visitUntil) return;
   result = '';
   open('BazaarPatron', from);
   tick();
  }

  function watch() {
   if (!isOpen() || watching || active() || !adReady()) return;
   const token = ++attempt;
   const nextResult = reviewResult.value;
   watching = true;
   result = '';
   renderSheet();
   setTimeout(() => {
    if (token !== attempt || !watching || !isOpen()) return;
    watching = false;
    result = adReady() ? nextResult : state.condition === 'save-error' ? 'save-error' : 'unavailable';
    if (result === 'completed') {
     boostUntil = now() + boostMs;
     close();
     refreshIncome();
    } else renderSheet();
    updateBadge();
   }, 1050);
  }

  function sheet() {
   const unavailable = !adReady();
   const message = watching ? 'Simulating rewarded ad…' : unavailable ? messages.unavailable : messages[result];
   return {
    title: 'Bazaar Patron',
    body: `<div class="patron-hero"><div class="patron-rules"><strong>2× all rewards</strong><span>For 2 hours</span>
      <p>Complete one ad to start.</p></div><img src="${artwork}" alt="" draggable="false"></div>
     <dl class="patron-rewards"><div><dt>Cash earnings</dt><dd>Sales, taps, skill payouts and offline earnings</dd></div>
      <div><dt>Achievement rewards</dt><dd>Kaju Katli</dd></div>
      <div><dt>Prestige rewards</dt><dd>Fame, free Talent draws and Kaju Katli gifts</dd></div></dl>
     <p id="bazaar-patron-status" class="patron-status" data-unity-binding="patronAdStatus" role="status" ${message ? '' : 'hidden'}>${message || ''}</p>`,
    footer: `<button id="bazaar-patron-dismiss" type="button" class="patron-secondary" data-action="PatronDismiss">Not now</button>
     <button id="bazaar-patron-watch" type="button" class="patron-primary" data-action="PatronWatch" ${watching || unavailable ? 'disabled' : ''}>
      <span class="patron-play" aria-hidden="true"></span>${watching ? 'Watching…' : 'Watch ad'}</button>`
   };
  }

  function review(scenario, outcome) {
   if (results.includes(outcome)) reviewResult.value = outcome;
   if (isOpen()) close();
   if (scenario === 'expired') {
    boostUntil = 1;
   } else if (scenario === 'active') {
    dismiss();
    boostUntil = now() + boostMs;
    refreshIncome();
   } else if (eligible()) {
    visitUntil = now() + visitMs;
    if (scenario !== 'arrived') {
     offer(invitation);
     if (messages[scenario]) {
      result = scenario;
      renderSheet();
     } else if (scenario === 'watching') watch();
    }
   }
   tick();
  }

  reset();
  document.addEventListener('visibilitychange', () => { eligibleLastTick = false; tick(); });
  return { active, badge, dismiss, isVisiting: () => !invitation.hidden, offer, reset, review, sheet, tick, updateBadge, watch, isOpen };
 };
})();
