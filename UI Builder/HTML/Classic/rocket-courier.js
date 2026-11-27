/* Interactive review fixtures for the Rocket Courier. */
(() => {
 'use strict';
 const artwork = 'assets/rocket-courier/boy-and-rocket.png';
 const flightMs = 7600;
 const stillMs = 16000;
 const replayGapMs = 850;
 const trailMs = 680;
 const captureTime = 2050;
 const parcelSeconds = 600;
 const outcomes = {
  cancelled: 'Ad closed early. You can try again.',
  failed: 'The ad could not play. You can try again.',
  unavailable: 'Ad unavailable. Check again later.',
  'save-error': 'The parcel could not be saved. You can try again.'
 };

 window.createClassicRocketCourier = ({ state, query, open, close, refresh, renderSheet, notice, sales, money, patronVisiting }) => {
  const invitation = document.getElementById('rocket-courier-invitation');
  const sky = invitation.parentElement;
  const trail = document.getElementById('rocket-courier-trail');
  const paint = trail.getContext('2d');
  const outcome = document.getElementById('review-courier-result');
  const isOpen = () => state.stack.at(-1)?.name === 'RocketCourier';
  const available = () => !['loading', 'unavailable', 'save-error'].includes(state.condition);
  const onHome = () => state.tab === 'Home' && !state.stack.length;
  const quote = () => sales() * parcelSeconds;
  const hasSales = () => Number.isFinite(quote()) && quote() > 0;
  const eligible = () => !document.hidden && onHome() && available() && hasSales() && !patronVisiting();
  const reducedPreference = matchMedia('(prefers-reduced-motion: reduce)');
  const reduced = () => state.settings.motion || reducedPreference.matches;
  const now = () => performance.now();
  const delay = (min, max) => (min + Math.random() * (max - min)) * 60000;
  let wait, flightStarted, lastTick, inFlight, previewFlight, replayFlight, lastEligible, animation, watching, payout, message, request = 0;
  let previewPausedAt = null;

  function stopFlight() {
   inFlight = previewFlight = replayFlight = false;
   previewPausedAt = null;
   cancelAnimationFrame(animation);
   invitation.hidden = true;
   trail.hidden = true;
  }

  function dismiss(first = false) {
   stopFlight();
   request++;
   watching = false;
   payout = 0;
   message = '';
   wait = first ? delay(4, 6) : delay(8, 12);
   lastTick = now();
   lastEligible = false;
  }

  function flightPose(time, area) {
   const t = Math.min(1, Math.max(0, time / flightMs));
   // Traverse the edges quickly and slow over the shelves so Parcel stays easy to tap.
   const across = t + .64 * Math.sin(2 * Math.PI * t) / (2 * Math.PI);
   const diveEnd = .55;
   const descending = across < diveEnd;
   const phase = descending ? across / diveEnd : (across - diveEnd) / (1 - diveEnd);
   const ease = (1 - Math.cos(Math.PI * phase)) / 2;
   const start = Math.max(area.entranceFloor, area.ceiling + (area.floor - area.ceiling) * .31);
   const from = descending ? start : area.floor;
   const rise = (descending ? area.floor : area.ceiling) - from;
   const slope = rise * Math.PI * Math.sin(Math.PI * phase) /
    (2 * area.span * (descending ? diveEnd : 1 - diveEnd));
   const approach = Math.sin(Math.PI * across);
   return {
    x: across * area.span - area.inset,
    y: from + rise * ease + 3 * approach * Math.sin(10 * Math.PI * t),
    tilt: Math.max(-28, Math.min(26, Math.atan(slope) * 180 / Math.PI)),
    scale: .88 + .20 * approach
   };
  }

  function drawTrail(time, area) {
   if (!paint) return;
   const density = Math.min(2, window.devicePixelRatio || 1);
   const canvasWidth = Math.ceil(area.width * density), canvasHeight = Math.ceil(area.height * density);
   if (trail.width !== canvasWidth || trail.height !== canvasHeight) {
    trail.width = canvasWidth;
    trail.height = canvasHeight;
   }
   trail.hidden = false;
   paint.setTransform(density, 0, 0, density, 0, 0);
   paint.clearRect(0, 0, area.width, area.height);
   paint.lineCap = 'round';
   const sparkInterval = 42;
   const lastSpark = Math.min(Math.floor(time / sparkInterval), Math.floor(flightMs / sparkInterval));
   for (let spark = Math.max(0, Math.ceil((time - trailMs) / sparkInterval)); spark <= lastSpark; spark++) {
    const born = spark * sparkInterval;
    const age = (time - born) / trailMs;
    const pose = flightPose(born, area);
    const angle = pose.tilt * Math.PI / 180;
    const cos = Math.cos(angle), sin = Math.sin(angle);
    const exhaust = (area.halfWidth - 10) * pose.scale;
    const spread = 9 * pose.scale + Math.sin(spark * 2.4) * (2 + 10 * age);
    const stream = 3 + 31 * age;
    const x = pose.x - (exhaust + stream) * cos - spread * sin;
    const y = pose.y - (exhaust + stream) * sin + spread * cos + 9 * age * age;
    const length = (6 + spark % 3 * 2.5) * (1 - .72 * age);
    paint.globalAlpha = .94 * (1 - age) ** 1.35;
    paint.strokeStyle = spark % 3 === 0 ? '#fff2b9' : spark % 3 === 1 ? '#ffc456' : '#f48a42';
    paint.lineWidth = (1.6 + spark % 3 * .55) * (1 - .55 * age);
    paint.beginPath();
    paint.moveTo(x, y);
    paint.lineTo(x - length * cos, y - length * sin);
    paint.stroke();
   }
   paint.globalAlpha = 1;
  }

  function frame(timestamp) {
   const allowed = previewFlight ? onHome() : eligible();
   if (!inFlight || !allowed) { dismiss(); return; }
   if (previewFlight && document.hidden) {
    previewPausedAt ??= timestamp;
    return;
   }
   if (previewPausedAt !== null) {
    flightStarted += timestamp - previewPausedAt;
    previewPausedAt = null;
   }
   const stationary = reduced();
   const capture = query.has('capture') && previewFlight;
   const elapsed = timestamp - flightStarted;
   const looping = replayFlight && !stationary;
   if (!capture && !looping && elapsed >= (stationary ? stillMs : flightMs)) { dismiss(); return; }
   const time = capture ? captureTime : looping ? elapsed % (flightMs + replayGapMs) : elapsed;
   const width = sky.clientWidth, height = sky.clientHeight;
   const halfWidth = invitation.offsetWidth / 2, halfHeight = invitation.offsetHeight / 2;
   const inset = halfWidth + 75;
   const ceiling = 60 + halfHeight;
   const floor = Math.max(ceiling, height - 38 - halfHeight);
   const entranceFloor = Math.min(floor, 107 + halfHeight);
   const area = { width, height, halfWidth, inset, span: width + 2 * inset, ceiling, floor, entranceFloor };
   const pose = stationary
    ? { x: .65 * width, y: (ceiling + floor) / 2, tilt: 0, scale: 1 }
    : flightPose(time, area);
   invitation.style.translate = `${pose.x - halfWidth}px ${pose.y - halfHeight}px`;
   invitation.style.setProperty('--courier-tilt', pose.tilt + 'deg');
   invitation.style.setProperty('--courier-scale', pose.scale);
   if (stationary) trail.hidden = true;
   else drawTrail(time, area);
   animation = requestAnimationFrame(frame);
  }

  function launch(preview = false, replay = false) {
   stopFlight();
   inFlight = true;
   previewFlight = preview;
   replayFlight = replay;
   lastTick = now();
   flightStarted = lastTick - (preview ? 740 : 0);
   invitation.hidden = false;
   frame(lastTick);
  }

  function tick() {
   const time = now(), delta = time - lastTick;
   lastTick = time;
   if (inFlight) return;
   const allowed = eligible();
   if (allowed && lastEligible) wait -= delta;
   lastEligible = allowed;
   if (allowed && wait <= 0) launch();
  }

  function offer(from) {
   if (!onHome() || !hasSales() || (!previewFlight && (!inFlight || !eligible()))) return;
   payout = quote();
   stopFlight();
   message = '';
   open('RocketCourier', from);
  }

  function watch() {
   if (!isOpen() || watching || !available() || payout <= 0) return;
   const token = ++request, result = outcome.value;
   watching = true;
   message = '';
   renderSheet();
   setTimeout(() => {
    if (request !== token || !isOpen()) return;
    watching = false;
    if (!available() || result !== 'completed') {
     message = outcomes[state.condition] || outcomes[result] || outcomes.unavailable;
     renderSheet();
     return;
    }
    const delivered = payout;
    state.rocketCourierCash += delivered;
    close();
    refresh();
    notice('Preview cash delivered: ' + format(delivered));
   }, 1100);
  }

  function format(value) {
   return value < 1000000 ? '₹' + value.toLocaleString('en-IN', { maximumFractionDigits: 2 }) : money(value);
  }

  function sheet() {
   const adReady = available() && payout > 0;
   const status = watching ? 'Simulating rewarded ad…' : message || (!adReady ? outcomes.unavailable : '');
   return {
    title: 'Rocket Courier',
    body: `<div class="courier-hero"><img src="${artwork}" alt="" draggable="false"><div>
      <h3>A delivery for your stall</h3><p>Watch an ad to collect it.</p>
     </div></div><div class="courier-reward"><strong id="rocket-courier-amount" data-unity-binding="rocketCourierCash">${format(payout)}</strong>
      <p>10 min of normal sales</p></div>
     <p id="rocket-courier-status" data-unity-binding="rocketCourierStatus" class="courier-status" role="status" ${status ? '' : 'hidden'}>${status}</p>`,
    footer: `<button id="rocket-courier-dismiss" type="button" data-action="CourierDismiss">Not now</button>
     <button id="rocket-courier-watch" type="button" data-action="CourierWatch" ${watching || !adReady ? 'disabled' : ''}>
      <img src="assets/daily-login/rewarded-ad-video.png" alt="">${watching ? 'Watching…' : 'Watch ad'}</button>`
   };
  }

  function review(mode) {
   if (!onHome() || !hasSales()) return;
   launch(true, mode === 'loop');
   if (mode === 'offer') offer(invitation);
  }

  if ([...outcome.options].some(option => option.value === query.get('courierResult'))) outcome.value = query.get('courierResult');
  document.addEventListener('visibilitychange', () => {
   if (!previewFlight) return;
   cancelAnimationFrame(animation);
   frame(now());
  });
  dismiss(true);
  return { dismiss, isOpen, isVisiting: () => inFlight, offer, review, sheet, tick, watch };
 };
})();
