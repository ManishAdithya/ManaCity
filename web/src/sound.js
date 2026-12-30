// Sound is made here, there are no recordings: an engine, a horn, a shutter. Off until someone asks for it.
let ac, out, eng, on = false;
const make = () => {
  ac = new (window.AudioContext || window.webkitAudioContext)(); out = ac.createGain(); out.gain.value = 0; out.connect(ac.destination);
  const lp = ac.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = 320; lp.Q.value = 1.2; const g = ac.createGain(); g.gain.value = 0; const a = ac.createOscillator(), b = ac.createOscillator(), am = ac.createOscillator(), ag = ac.createGain(), mg = ac.createGain(); a.type = 'sawtooth'; b.type = 'square'; am.type = 'sine'; ag.gain.value = .45; mg.gain.value = .55; am.connect(ag); ag.connect(mg.gain); a.connect(mg); b.connect(mg); mg.connect(lp); lp.connect(g); g.connect(out); a.start(); b.start(); am.start(); eng = { a, b, am, lp, g };
};
export const sound = {
  get on() { return on; },
  set(v) { on = v; if (v && !ac) make(); if (ac) { ac.resume(); out.gain.setTargetAtTime(v ? .5 : 0, ac.currentTime, .15); } },
  engine(v) { if (!on || !eng) return; const t = ac.currentTime, r = v < 0 ? 0 : 1, f = 26 + Math.min(Math.max(v, 0), 34) * 2.6; eng.a.frequency.setTargetAtTime(f * 2, t, .08); eng.b.frequency.setTargetAtTime(f * 1.005, t, .08); eng.am.frequency.setTargetAtTime(f / 2, t, .08); eng.lp.frequency.setTargetAtTime(240 + Math.max(v, 0) * 34, t, .1); eng.g.gain.setTargetAtTime(r * (.10 + Math.min(Math.max(v, 0), 25) * .005), t, .12); },
  horn(auto) { if (!ac) make(); ac.resume(); if (!on) out.gain.setTargetAtTime(.5, ac.currentTime, .01); const t = ac.currentTime, g = ac.createGain(), bp = ac.createBiquadFilter(); bp.type = 'bandpass'; bp.frequency.value = auto ? 900 : 1500; bp.Q.value = .8; g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(.22, t + .015); g.gain.setValueAtTime(.22, t + (auto ? .42 : .24)); g.gain.linearRampToValueAtTime(0, t + (auto ? .5 : .3)); for (const f of auto ? [310, 392] : [415, 523]) { const o = ac.createOscillator(); o.type = auto ? 'sawtooth' : 'square'; o.frequency.value = f; o.connect(bp); o.start(t); o.stop(t + .55); } bp.connect(g); g.connect(out); if (!on) setTimeout(() => { if (!on) out.gain.setTargetAtTime(0, ac.currentTime, .05); }, 600); },
};
