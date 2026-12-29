// Half an Inch · original mechanical effects, no samples.
// Timing is in seconds at the listener. The game alone commits state changes.
(function (host) {
  'use strict';
  const RATE = 32000;
  const TAU = 2 * Math.PI;
  const EFFECT_TRIM = 2.24;
  const clamp = n => Math.max(0, Math.min(1, Number(n) || 0));
  const dbGain = slider => clamp(slider) ** 2;
  const frame = seconds => Math.round(seconds * RATE);
  const one = (duration, id, caption, haptic) => [duration, [0, id, caption, haptic]];
  const track = [
    [0, 'handle', 'A steel ball rolls along the rail.', [24]],
    [.46, 'click1', 'One lever clicks.', [37]],
    [.91, 'click2', 'A second click.', [37]],
  ];
  const near = ['near', 'The bell rings close at hand.', [140, 45, 54, 55, 27]];
  const far = ['far', 'A smaller bell answers through the wall.', [52, 50, 26]];
  // Same event table drives audio, captions and optional tactile output.
  const events = {
    enter: [1.02, [0, 'wood', 'The ball runs over wood.', [60]], [.37, 'brass', 'Then brass.', [22, 36, 22]]],
    leave: [1.02, [0, 'brass', 'The ball runs over brass.', [22, 36, 22]], [.37, 'wood', 'Then wood.', [60]]],
    tap: one(.51, 'tap', 'A cane tip taps the boards.', [25]),
    step: one(.62, 'step', 'A shoe scuffs the floor.', [42]),
    drawer: one(.84, 'drawer', 'The drawer bumps his knee.', [75, 65, 32]),
    page: one(.59, 'page', 'Paper lifts and settles.', [15]),
    release: one(.51, 'release', 'The cup springs free.', [22, 60, 48]),
    feel: one(.54, 'feel', 'Fingers trace the worn rail.', [20, 28, 20]),
    adjust: one(.51, 'adjust', 'The pivot slides one notch.', [36]),
    seat: one(.56, 'seat', 'The pivot catches against a stop.', [65, 35, 24]),
    fail: [2.5, ...track, [1.31, 'thump', '', []], [1.75, 'felt', 'The ball lands in felt. The rail rattles on.', [62]]],
    success: [9, ...track, [1.31, 'click3', 'A third click.', [37]], [1.49, 'weight', 'A weight slips.', [63]],
      [1.85, ...near], [5.60, ...far]],
    reply: [3.95, [0, 'graze', 'A knuckle brushes the lip.', [16]], [.22, ...near]],
    near: [3.70, [0, ...near]],
    far: [3.35, [0, ...far]],
    gate: one(1.94, 'gate', 'The gate takes its weight.', [50, 110, 85, 165, 110]),
    pencil: one(1.42, 'pencil', 'Scribbling. A pause. Another flurry.', [16, 60, 13]),
    wheel: one(1.77, 'wheel', 'One loose wheel turns.', [30, 135, 24]),
  };

  function score(action, side) {
    const [duration, ...rows] = events[action];
    const cues = rows.map(([at, id, caption, haptic]) => {
      if (id === 'thump') {
        caption = side < 0 ? 'Wood knocks on the left.' : 'Wood knocks on the right.';
        haptic = side < 0 ? [105, 42, 27] : [27, 42, 105];
      }
      return { action, id, at, side, caption, haptic: haptic.slice() };
    });
    return { duration, cues };
  }

  // A seeded source of small friction and impulse differences. Stable geometry
  // (including bell eigenfrequencies) stays put when the player tests it again.
  function noiseSource(seed) {
    return () => {
      seed = Math.imul(seed, 1664525) + 1013904223 | 0;
      return seed / 2147483648;
    };
  }

  // Approximate early reflections and diffuse decay, baked into each action.
  // Each side takes its own staggered path. Direct sound remains mono-safe.
  function room(y, rightChannel) {
    const dry = y.slice();
    const taps = rightChannel ? [293, 616, 903] : [219, 538, 1013];
    for (const [j, gain] of [.105, .086, .057].entries()) {
      for (let i = taps[j]; i < y.length; i++) y[i] += gain * dry[i - taps[j]];
    }
    for (const length of (rightChannel ? [1193, 1643, 1979] : [1327, 1567, 1877])) {
      const comb = new Float32Array(length);
      let low = 0;
      for (let i = 0, j = 0; i < dry.length; i++) {
        low += .62 * (comb[j] - low);
        comb[j] = dry[i] + .52 * low;
        y[i] += .069 * low;
        if (++j === length) j = 0;
      }
    }
    const fade = frame(.038);
    for (let i = 0; i < fade; i++) y[y.length - 1 - i] *= i / fade;
  }

  function makeEffect(context, scene, take) {
    const samples = frame(scene.duration);
    const out = context.createBuffer(2, samples, RATE);
    const left = out.getChannelData(0), right = out.getChannelData(1);
    const random = noiseSource(73701 + 997 * take);
    let L = 1, R = 1;
    const pan = p => { L = Math.sqrt(1 - p); R = Math.sqrt(1 + p); };

    // Recurrence avoids a trig call per sample. Each mode has its own decay
    // time constant. Dense bright modes die first on brass and steel.
    function mode(t, hz, amp, decay, attack = .00056, bend = 0) {
      const start = frame(t), end = Math.min(samples, start + frame(7 * decay));
      const m = Math.exp(-1 / (RATE * decay)), angle = TAU * hz / RATE;
      const edge = Math.max(1, frame(attack));
      let u = 0, v = amp;
      let sin = m * Math.sin(angle), cos = m * Math.cos(angle);
      for (let i = start; i < end; i++) {
        if (bend && !((i - start) % 32)) {
          const pitch = angle * (1 + bend * (1 - Math.exp((start - i) / (RATE * .016))));
          sin = m * Math.sin(pitch); cos = m * Math.cos(pitch);
        }
        const a = u * Math.min(1, (i - start) / edge);
        left[i] += L * a; right[i] += R * a;
        const next = u * cos + v * sin;
        v = v * cos - u * sin; u = next;
      }
    }

    // Band-limited strokes and travel noise. 'crest' positions the strongest
    // pressure within the stroke, from a hard contact to a slow scrape.
    function rub(t, duration, lowHz, highHz, amp, crest = .16) {
      const start = frame(t), count = frame(duration), end = Math.min(samples, start + count);
      const a = 1 - Math.exp(-TAU * lowHz / RATE), b = 1 - Math.exp(-TAU * highHz / RATE);
      let low = 0, high = 0;
      for (let i = start; i < end; i++) {
        high += b * (random() - high);
        low += a * (high - low);
        const x = (i - start) / count;
        const env = x < crest ? x / crest : (1 - x) / (1 - crest);
        const v = amp * env * (high - low);
        left[i] += L * v; right[i] += R * v;
      }
    }

    function wood(t, freq, amp) {
      const hz = freq * (1 + random() * .012);
      rub(t, .028, 340, 4200, amp * .76, .032);
      mode(t, hz, amp, .041);
      mode(t, hz * 2.71, amp * .63, .022);
      mode(t, hz * 5.81, amp * .28, .009);
      mode(t, 114, amp * .37, .063);
    }
    function metal(t, hz, amp, damping = 1) {
      rub(t, .018, 320, 7200, amp * .9, .046);
      mode(t, hz, amp, .052 * damping);
      mode(t, hz * 2.57, amp * .64, .036 * damping);
      mode(t, hz * 4.78, amp * .36, .021 * damping);
      mode(t, 289, amp * .37, .034);
    }
    function click(t, f, gain) {
      metal(t, f, gain, .48);
      wood(t + .008, 443, .58 * gain);
      metal(t + .024, 1550, .28 * gain, .21);
    }
    function roll(t, duration, brass, startPan, endPan, amp = 1) {
      pan((startPan + endPan) / 2);
      rub(t, duration, 130, brass ? 1660 : 841, .071 * amp, .64);
      for (let x = .03; x < duration; x += (.014 + random() * .005) / (.64 + x / duration)) {
        pan(startPan + (endPan - startPan) * x / duration);
        const scale = amp * (.68 + .3 * random()) * Math.sin(Math.PI * x / duration);
        mode(t + x, (brass ? 854 : 371) + 16 * random(), .014 * scale, .009);
        mode(t + x, 159, .011 * scale, .014);
        rub(t + x, .006, 620, brass ? 4790 : 2170, .026 * scale);
      }
    }

    function bell(t, distant, byHand) {
      // Detuned pairs give a soft beating edge. The return has a narrower
      // spectrum, softer attack and lighter shell, even on one speaker.
      pan(distant ? .19 : -.07);
      const modes = distant
        ? [[398,.032,.39],[812,.102,.50],[815.8,.039,.43],[1213,.033,.29],
           [1786,.017,.17],[2505,.006,.091]]
        : [[262,.060,.46],[535,.116,.59],[537.1,.052,.53],[694,.062,.38],
           [1057,.075,.33],[1062,.041,.31],[1468,.037,.21],[2100,.029,.145],
           [2859,.021,.091],[3918,.013,.067],[5197,.011,.024]];
      const force = (byHand ? .91 : 1) * (1 + random() * .022);
      rub(t, distant ? .072 : .029, 380, distant ? 1390 : 6900, distant ? .066 : .129, .09);
      for (const [f, a, d] of modes) mode(t, f, a * force, d, distant ? .007 : .0018);
      if (distant) {
        pan(-.14);
        mode(t + .034, 812, .017, .43, .025);
        mode(t + .047, 398, .016, .37, .028);
      } else wood(t + .003, 192, .064 * force);
    }

    for (const { id, at: t, side, action } of scene.cues) {
      const s = side;
      pan(.33 * s);
      switch (id) {
        case 'wood':
        case 'brass': {
          const direction = action === 'enter' ? 1 : -1;
          const p = t ? 0 : -.47 * direction;
          pan(p);
          if (id === 'wood') wood(t, 266, .115);
          else metal(t, 887, .082, 1.63);
          roll(t, .344, id === 'brass', p, p + .47 * direction);
          if (t) wood(t + .318, 179, .073);
          break;
        }
        case 'tap':
          wood(t, 316, .136); metal(t + .017, 1356, .024); break;
        case 'step':
          rub(t, .19, 97, 1270, .19, .37);
          wood(t + .024, 148, .086); rub(t + .12, .237, 560, 2490, .081); break;
        case 'drawer':
          rub(t, .374, 91, 1620, .172, .57); mode(t + .102, 473, .023, .072, .045, -.21);
          wood(t + .32, 154, .139); metal(t + .412, 779, .06); break;
        case 'page':
          rub(t, .293, 2110, 7710, .074, .68); rub(t + .154, .301, 540, 3350, .128, .17);
          rub(t + .359, .075, 730, 4610, .089); break;
        case 'release':
          metal(t, 1249, .079); mode(t, 569, .045, .041, .001, .42);
          wood(t + .101, 245, .12); break;
        case 'feel':
          rub(t, .39, 510, 3910, .08, .56); rub(t + .054, .215, 117, 880, .093);
          mode(t + .143, 884, .027, .061, .006); break;
        case 'adjust':
        case 'seat':
          rub(t, .177, 321, 3070, .132, .42);
          mode(t + .032, 1170, .019, .055, .024, .16 * (s || 1));
          if (id === 'seat') { wood(t + .14, 216, .116); metal(t + .208, 790, .078); }
          else click(t + .14, 1245, .084);
          break;
        case 'handle':
          pan(-.45); wood(t, 234, .138);
          metal(t + .092, 1228, .055); roll(t + .111, .333, true, -.43, -.25); break;
        case 'click1':
          pan(-.23); click(t, 1455, .147); roll(t + .022, .41, true, -.23, .12); break;
        case 'click2':
          pan(.12); click(t, 1363, .144); roll(t + .024, .36, true, .12, .29); break;
        case 'click3':
          pan(.31); click(t, 1518, .143); break;
        case 'thump':
          pan(.58 * s); wood(t, s < 0 ? 167 : 278, .195);
          wood(t + .052, s < 0 ? 176 : 292, .049);
          roll(t + .081, .34, false, .58 * s, -.08, .73); break;
        case 'felt':
          pan(-.08); rub(t, .084, 54, 1330, .185, .047); mode(t, 121, .095, .025);
          pan(.33);
          for (let i = 0; i < 6; i++) metal(t + .06 + .112 * i - .0064 * i * i, 750 + i * 52, .049 * .78 ** i, .47);
          break;
        case 'weight':
          pan(.08); rub(t, .32, 180, 1960, .174, .65); mode(t, 342, .046, .091, .051, -.25);
          wood(t + .261, 138, .121); break;
        case 'graze':
          pan(-.07); rub(t, .17, 477, 2920, .09, .6); mode(t + .035, 535, .023, .048, .011); break;
        case 'near':
        case 'far':
          bell(t, id === 'far', action === 'reply'); break;
        case 'gate':
          pan(.17); click(t, 877, .089); rub(t + .085, 1.22, 60, 811, .25, .38);
          for (let i = 0; i < 9; i++) {
            const at = t + .13 + .09 * i + .005 * i * i;
            wood(at, 192, .053 + random() * .009); metal(at + .024, 626, .032, .5);
          }
          wood(t + 1.29, 108, .179); metal(t + 1.35, 491, .058, 1.57); break;
        case 'pencil':
          for (const [start, count] of [[0, 6], [.82, 4]]) {
            for (let i = 0; i < count; i++) rub(t + start + i * .078, .055 + .014 * random(), 920, 5670, .099, .63);
          }
          break;
        case 'wheel':
          rub(t, 1.36, 115, 1540, .111, .38);
          for (let i = 0; i < 6; i++) {
            const at = t + .115 * i + i * i * .027;
            mode(at, 452, .041, .073, .014, -.17); wood(at, 189, .047);
          }
          break;
      }
    }
    room(left, false); room(right, true);
    return out;
  }

  // Air through a high window. The two noise bands move independently.
  // No regular ticks, musical pulse or hidden movement in this layer.
  function draft(context) {
    const n = frame(8), blend = frame(.43), out = context.createBuffer(2, n, RATE);
    const random = noiseSource(3259);
    for (let c = 0; c < 2; c++) {
      const y = out.getChannelData(c);
      let lo = 0, mid = 0, hi = 0;
      for (let i = 0; i < n + blend; i++) {
        hi += .29 * (random() - hi);
        mid += .052 * (hi - mid);
        lo += .012 * (mid - lo);
        const v = (.080 * (mid - lo) + .011 * (hi - mid)) * (.82 + .18 * Math.sin(TAU * (i / n + c * .1)));
        if (i < n) y[i] = v;
        else {
          const j = i - n;
          y[j] = y[j] * Math.sqrt(j / blend) + v * Math.sqrt(1 - j / blend);
        }
      }
    }
    return out;
  }

  function WorkshopAudio({ onCue, volume = .85, ambience = .92, context = null } = {}) {
    let ctx = context, master, effects, airBus, breeze, closed = false, paused = false;
    const cache = new Map(), takes = new Map(), pending = new Set(), voices = new Set();
    const system = host.AudioContext || host.webkitAudioContext;
    const offline = () => ctx && typeof ctx.startRendering === 'function';
    const timerClock = () => host.performance.now();
    function init() {
      if (closed || master || (!ctx && !system)) return;
      if (!ctx) {
        try { ctx = new system({ latencyHint: 'interactive' }); }
        catch { return; }  // Text and tactile feedback remain available.
      }
      master = ctx.createGain();
      master.gain.value = dbGain(volume);
      effects = ctx.createGain();
      effects.gain.value = EFFECT_TRIM;
      effects.connect(master);
      // Safety knee acts only on unusually dense, repeated manual actions.
      const safety = ctx.createWaveShaper(), curve = new Float32Array(2049);
      for (let i = 0; i < curve.length; i++) {
        const x = i / 1024 - 1;
        curve[i] = Math.abs(x) <= .52 ? x : Math.sign(x) * (.52 + .24 * Math.tanh((Math.abs(x) - .52) / .24));
      }
      safety.curve = curve;
      safety.connect(ctx.destination);
      master.connect(safety);
      if (ambience > 0) {
        airBus = ctx.createGain();
        airBus.gain.value = dbGain(ambience);
        airBus.connect(master);
        breeze = ctx.createBufferSource();
        breeze.buffer = draft(ctx); breeze.loop = true;
        breeze.connect(airBus); breeze.start();
      }
    }

    // Pausing freezes the audio sample and each remaining tactile/caption
    // deadline. Caption delivery also works when Web Audio is unavailable.
    function arm(job) {
      job.end = timerClock() + job.ms;
      job.timer = host.setTimeout(() => {
        if (pending.delete(job)) onCue(job.cue);
      }, job.ms);
    }
    function pause() {
      if (closed || paused) return;
      paused = true;
      const now = timerClock();
      for (const job of pending) {
        host.clearTimeout(job.timer);
        job.ms = Math.max(0, job.end - now);
      }
      if (ctx && !offline()) return ctx.suspend().catch(() => {});
    }
    function start() {
      if (closed) return;
      init();
      if (paused) {
        paused = false;
        for (const job of pending) arm(job);
      }
      if (ctx && !offline()) return ctx.resume().catch(() => {});
    }

    function stop(voice, fade = .012) {
      voices.delete(voice);
      const now = ctx.currentTime, { src, gain } = voice;
      if (fade) {
        gain.gain.setValueAtTime(1, now);
        gain.gain.linearRampToValueAtTime(0, now + fade);
      } else gain.disconnect();
      src.stop(now + fade);
    }
    function clear() {
      for (const job of pending) host.clearTimeout(job.timer);
      pending.clear();
      for (const voice of voices) stop(voice, 0);
    }
    function destroy() {
      if (closed) return;
      clear(); closed = true;
      if (breeze) { breeze.stop(); breeze.disconnect(); }
      if (master) master.disconnect();
      cache.clear();
      if (ctx && !context) return ctx.close().catch(() => {});
    }
    function setVolume(value) {
      volume = clamp(value);
      if (master) master.gain.setTargetAtTime(dbGain(volume), ctx.currentTime, .008);
    }

    function play(action, { side = 0, delay = 0 } = {}) {
      if (closed || paused || !Object.prototype.hasOwnProperty.call(events, action)) return 0;
      if (!master) start();
      side = Math.sign(Number(side) || (action === 'fail' ? -1 : 0));
      delay = Number.isFinite(delay) ? Math.max(0, delay) : 0;
      const scene = score(action, side);
      if (master && ctx.state !== 'closed') {
        const variation = takes.get(action) || 0;
        takes.set(action, (variation + 1) % (scene.duration > 2.5 ? 2 : 3));
        const key = action + '/' + side + '/' + variation;
        let clip = cache.get(key);
        if (!clip) {
          clip = makeEffect(ctx, scene, variation);
          // A small cache keeps a phone from retaining every possible take.
          while (cache.size >= 24) cache.delete(cache.keys().next().value);
          cache.set(key, clip);
        }
        if (!offline() && voices.size >= 5) stop(voices.values().next().value);
        const src = ctx.createBufferSource(), gain = ctx.createGain();
        src.buffer = clip; src.connect(gain); gain.connect(effects);
        const voice = { src, gain };
        voices.add(voice);
        src.onended = () => { voices.delete(voice); src.disconnect(); gain.disconnect(); };
        src.start(ctx.currentTime + delay);
      }
      if (typeof onCue === 'function') {
        for (const cue of scene.cues) {
          const job = { cue, ms: (delay + cue.at) * 1000 };
          pending.add(job); arm(job);
        }
      }
      return scene.duration;
    }

    return { start, play, setVolume, clear, pause, resume: start, destroy };
  }
  WorkshopAudio.score = (action, side = 0) => score(action, side || (action === 'fail' ? -1 : 0));
  WorkshopAudio.actions = Object.freeze(Object.keys(events));
  host.WorkshopAudio = WorkshopAudio;
})(window);
