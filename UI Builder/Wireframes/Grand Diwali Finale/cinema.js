(() => {
  'use strict';

  const shots = [
    { name: 'lane', start: 0, speaker: 'Shopkeeper', caption: '“I started with a single spark on this lane.”' },
    { name: 'keeper', start: 2.9, speaker: 'Shopkeeper', caption: '“Stock your first shelf. We’ll work our way through the bazaars, one market at a time.”' },
    { name: 'finale', start: 6.9, speaker: 'Your goal', caption: 'Grow your stall until you can light the city’s biggest Diwali show.' }
  ];
  const duration = 11.4;
  const palettes = ['#ffda8b', '#f3a550', '#f1c8bd'];
  const bursts = [
    { start: 7.18, x: .59, y: .18, spread: .135, color: 0 },
    { start: 7.58, x: .40, y: .23, spread: .110, color: 2 },
    { start: 8.11, x: .73, y: .20, spread: .096, color: 1 },
    { start: 8.63, x: .53, y: .30, spread: .140, color: 0 },
    { start: 9.35, x: .66, y: .15, spread: .100, color: 2 }
  ];

  window.createFinaleCinema = (intro) => {
    const canvas = intro.querySelector('#story-light');
    const paint = canvas.getContext('2d');
    const playback = intro.querySelector('#playback');
    const caption = intro.querySelector('#story-caption');
    const speaker = intro.querySelector('#speaker');
    const title = intro.querySelector('#intro-title');
    const actions = intro.querySelector('#film-actions');
    const motion = matchMedia('(prefers-reduced-motion: reduce)');
    let elapsed = 0;
    let previous = 0;
    let frameId = 0;
    let playing = false;
    let active = false;
    let visibleShot = '';

    function draw(time) {
      if (!paint || motion.matches) return;
      const width = intro.clientWidth, height = intro.clientHeight;
      if (!width || !height) return;
      const density = Math.min(devicePixelRatio || 1, 2);
      const w = Math.round(width * density), h = Math.round(height * density);
      if (canvas.width !== w || canvas.height !== h) {
        canvas.width = w;
        canvas.height = h;
      }
      paint.setTransform(density, 0, 0, density, 0, 0);
      paint.clearRect(0, 0, width, height);
      paint.lineCap = 'round';
      for (let i = 0; i < 26; i++) {
        const wave = (time * (.067 + (i % 5) * .009) + i * .093) % 1;
        const x = width * (((i * .317) % 1) + .023 * Math.sin(time + i));
        const y = height * (.92 - .75 * wave);
        paint.globalAlpha = .53 * Math.sin(Math.PI * wave);
        paint.fillStyle = i % 3 ? '#f6c879' : '#ffe7bb';
        paint.beginPath();
        paint.arc(x, y, 1 + (i % 4) * .35, 0, Math.PI * 2);
        paint.fill();
      }
      for (const burst of bursts) drawBurst(time - burst.start, burst, width, height);
      paint.globalAlpha = 1;
    }

    function drawBurst(age, burst, width, height) {
      if (age < -.44 || age > 1.48) return;
      const x0 = burst.x * width, y0 = burst.y * height;
      if (age < 0) {
        const tail = -age / .44;
        const x = x0 - tail * 17, y = y0 + tail * height * .38;
        paint.globalAlpha = .62 * (1 - .4 * tail);
        paint.strokeStyle = '#ffd08b';
        paint.lineWidth = 1.7;
        paint.beginPath();
        paint.moveTo(x - 2, y + 13);
        paint.lineTo(x, y);
        paint.stroke();
        return;
      }
      const progress = Math.min(1, age / 1.48);
      const reach = (1 - Math.exp(-age * 2.3)) * burst.spread * Math.min(width, height);
      for (let i = 0; i < 31; i++) {
        const angle = i / 31 * Math.PI * 2 + Math.sin(i * 2.4) * .09;
        const ray = reach * (.55 + (i % 9) * .068);
        const cos = Math.cos(angle), sin = Math.sin(angle);
        const y = y0 + height * .045 * age * age;
        const tip = 1 + Math.min(8,ray * .23);
        paint.strokeStyle = palettes[(burst.color + (i % 4 === 0 ? 1 : 0)) % palettes.length];
        paint.globalAlpha = .96 * (1 - progress) ** 1.22;
        paint.lineWidth = i % 5 ? 1.7 : 2.6;
        paint.beginPath();
        paint.moveTo(x0 + Math.max(0, ray - tip) * cos, y + Math.max(0, ray - tip) * sin);
        paint.lineTo(x0 + ray * cos, y + ray * sin);
        paint.stroke();
      }
    }

    function render() {
      const shot = shots.reduce((current, candidate) => candidate.start <= elapsed ? candidate : current, shots[0]);
      if (visibleShot !== shot.name) {
        visibleShot = shot.name;
        intro.dataset.shot = shot.name;
        speaker.textContent = shot.speaker;
        caption.textContent = shot.caption;
        title.hidden = actions.hidden = shot.name !== 'finale';
        caption.classList.remove('intro-title-in');
        void caption.offsetWidth;
        caption.classList.add('intro-title-in');
        title.classList.toggle('intro-title-in', shot.name === 'finale');
      }
      draw(elapsed);
    }

    function refreshPlayback() {
      const ended = elapsed >= duration;
      intro.dataset.paused = String(!playing && !ended);
      playback.textContent = ended ? 'Replay' : playing ? 'Pause' : 'Play';
    }

    function tick(now) {
      if (!active || !playing || document.hidden) return;
      if (previous) elapsed = Math.min(duration, elapsed + (now - previous) / 1000);
      previous = now;
      render();
      if (elapsed < duration) frameId = requestAnimationFrame(tick);
      else {
        playing = false;
        refreshPlayback();
      }
    }

    function sync() {
      cancelAnimationFrame(frameId);
      previous = 0;
      refreshPlayback();
      if (active && playing && !document.hidden) frameId = requestAnimationFrame(tick);
    }

    function start() {
      active = true;
      elapsed = 0;
      visibleShot = '';
      playing = true;
      if (intro.dataset.shot === 'lane') {
        delete intro.dataset.shot;
        void intro.offsetWidth;
      }
      render();
      sync();
    }

    function stop() {
      active = false;
      playing = false;
      sync();
    }

    playback.addEventListener('click', () => {
      if (elapsed >= duration) { start(); return; }
      playing = !playing;
      sync();
    });
    document.addEventListener('visibilitychange', sync);
    return {start, stop};
  };
})();
