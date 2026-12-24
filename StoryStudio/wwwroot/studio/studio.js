// Turns an episode (cast + shots) and its voice timeline into frames.
// window.studio.load(job) once, then window.studio.frame(n) for every n; any frame can be asked for in any order.
import * as THREE from 'three';
import { Person, box, mat } from './people.js';
import { buildSet, SETS } from './sets.js';

const W = 1080, H = 1920, FPS = 30, ASPECT = W / H, FOV = 44, STATE = { stretch: 0, neck: 0, head: 1, scale: 1, opacity: 1 };
const SPOTS = { left: [-0.72, 0], center: [0, 0], right: [0.72, 0], farleft: [-1.65, -0.5], farright: [1.65, -0.5], backleft: [-1.25, -1.5], back: [0, -1.6], backright: [1.25, -1.5] };
const clamp = THREE.MathUtils.clamp, lerp = THREE.MathUtils.lerp;
const ease = k => k < 0 ? 0 : k > 1 ? 1 : k * k * (3 - 2 * k);
const spring = k => k <= 0 ? 0 : k >= 1 ? 1 : 1 + Math.pow(2, -9 * k) * Math.sin((k * 9 - 0.75) * 2.1) * 1.0; // overshoots, then settles

let job, gl, camera, out, ctx, shots, cast, crowd, scenes = new Map(), last = null;

function load(data) {
  job = data; cast = {}; shots = [];
  out = document.createElement('canvas'); out.width = W; out.height = H; ctx = out.getContext('2d'); document.body.replaceChildren(out);
  gl = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true, powerPreference: 'high-performance' }); gl.setSize(W, H, false);
  gl.shadowMap.enabled = true; gl.shadowMap.type = THREE.PCFSoftShadowMap; gl.toneMapping = THREE.NoToneMapping;
  camera = new THREE.PerspectiveCamera(FOV, ASPECT, 0.1, 220);
  job.episode.cast.forEach((c, i) => cast[c.id] = { ...c, person: new Person(c.look, i), state: { ...STATE } });
  crowd = Array.from({ length: 14 }, (_, i) => new Person(stranger(i), i + 20));
  // Stretch, neck, head size, scale and fading carry over from shot to shot, so work out where each one starts and ends once.
  job.episode.shots.forEach((s, i) => {
    const actors = s.actors.filter(a => cast[a.id]).map(a => {
      const from = { ...cast[a.id].state }, to = Object.fromEntries(Object.keys(STATE).map(k => [k, a[k] ?? from[k]]));
      cast[a.id].state = to; return { ...a, from, to };
    });
    shots.push({ ...s, ...job.timeline.shots[i], actors, set: SETS.includes(s.set) ? s.set : 'street' });
  });
  return document.fonts.load('900 100px Story').then(() => ({ frames: Math.round(job.timeline.duration * FPS), fps: FPS }));
}

/** A townsperson for the crowd. */
function stranger(i) {
  const pick = (list, k) => list[(i * k + 1) % list.length];
  return { age: 'adult', skin: pick(['light', 'tan', 'olive', 'deep', 'dark'], 3), hair: pick(['short', 'bun', 'bald', 'long', 'curly', 'cap'], 5), hairColor: pick(['black', 'silver', 'brown', 'ginger', 'blond'], 2), shirt: pick(['gray', 'navy', 'purple', 'green', 'brown', 'teal'], 5), pants: pick(['black', 'navy', 'brown'], 2), accessory: pick(['none', 'glasses', 'tie', 'none', 'tophat'], 2) };
}

/** Townspeople who all stare at the one in the middle: a ring around a spinning camera, a pack behind otherwise. */
function placeCrowd(shot, scene, t) {
  const up = scene.chestHigh, ring = shot.move === 'spin' && scene.fog, tight = scene.fog ? 1 : 0.6;
  crowd.forEach((p, i) => {
    const a = i / crowd.length * Math.PI * 2, far = 5.6 + (i % 3) * 0.8, row = i % 3;
    const x = ring ? Math.sin(a) * far : ((i / 3 | 0) - 2 + row * 0.4) * (1.15 + row * 0.25) * (up ? 1.1 : 1), z = ring ? Math.cos(a) * far : (-1.9 - row * 1.1) * (up ? 1.7 : tight);
    p.neckLength = up ? 7 : 0; p.layout(t); p.animate(t, 0, 'stand', shot.crowd, 0, 'camera');
    p.root.position.set(x, up ? -p.headY + 0.55 + (i * 5 % 7) * 0.24 + row * 0.35 : scene.floor ?? 0, z);
    p.root.rotation.y = ring ? a + Math.PI : -x * 0.12; scene.add(p.root);
  });
}

function sceneFor(shot) {
  const key = shot.set + '/' + shot.time;
  if (!scenes.has(key)) scenes.set(key, buildSet(shot.set, shot.time));
  return scenes.get(key);
}

// ---------------------------------------------------------------- props and effects
const PROPS = {
  paper: () => { const g = new THREE.Group(); g.add(box(0.34, 0.44, 0.02, '#ffffff', 0, 0, 0, 0.01)); for (let i = 0; i < 4; i++) g.add(box(0.24, 0.02, 0.005, '#8d95a3', 0, 0.13 - i * 0.08, 0.014, 0.002)); return g; },
  phone: () => { const g = new THREE.Group(); g.add(box(0.2, 0.38, 0.04, '#22222a', 0, 0, 0, 0.03), box(0.17, 0.31, 0.01, '#7fd6ff', 0, 0, 0.022, 0.01)); return g; },
  ball: () => { const g = new THREE.Group(); g.add(new THREE.Mesh(new THREE.SphereGeometry(0.2, 24, 18), mat('#ec7f32'))); for (const a of [0, Math.PI / 2]) { const l = new THREE.Mesh(new THREE.TorusGeometry(0.201, 0.008, 6, 32), mat('#3a2620')); l.rotation.y = a; g.add(l); } g.children[0].castShadow = true; return g; },
  trophy: () => { const g = new THREE.Group(); g.add(box(0.26, 0.28, 0.26, '#f7c948', 0, 0.1, 0, 0.1), box(0.07, 0.16, 0.07, '#f7c948', 0, -0.1, 0, 0.02), box(0.24, 0.09, 0.24, '#6b4530', 0, -0.2, 0, 0.02)); return g; },
  gift: () => { const g = new THREE.Group(); g.add(box(0.5, 0.42, 0.5, '#e5484d', 0, 0, 0, 0.04), box(0.52, 0.44, 0.1, '#f7c948', 0, 0, 0, 0.02), box(0.1, 0.44, 0.52, '#f7c948', 0, 0, 0, 0.02)); return g; },
  suitcase: () => { const g = new THREE.Group(); g.add(box(0.6, 0.45, 0.2, '#8a5638', 0, 0, 0, 0.05), box(0.2, 0.06, 0.06, '#4a2f20', 0, 0.26, 0, 0.02)); return g; },
};
const propGroup = new THREE.Group(), debris = new THREE.Group();
const chunks = Array.from({ length: 26 }, (_, i) => { const s = 0.09 + (i * 37 % 10) * 0.02, m = box(s * 1.5, s, s, i % 3 ? '#f6efe2' : '#d8cbb4', 0, 0, 0, 0.02); debris.add(m); return m; });

function placeEffects(shot, scene, t, k, focus) {
  propGroup.clear(); debris.visible = false; scene.add(propGroup, debris);
  if (shot.prop && PROPS[shot.prop] && focus) {
    const p = focus.person, m = shot.propMesh ??= PROPS[shot.prop](); propGroup.add(m); p.root.updateWorldMatrix(true, true);
    const hand = p.arms[1].hand.getWorldPosition(new THREE.Vector3()); m.position.copy(hand).add(new THREE.Vector3(0, 0.12, 0.14)); m.rotation.set(0, shot.prop === 'ball' ? t * 5 : 0, 0);
  }
  if (shot.fx === 'crash' && focus) {
    const since = t - shot.start - shot.hit; debris.visible = since > 0;
    const y = scene.ceiling ?? focus.person.headY, x0 = focus.person.root.position.x;
    chunks.forEach((c, i) => { const a = i * 2.399, v = 1 + (i * 7 % 5) * 0.4; c.position.set(x0 + Math.cos(a) * v * since * 1.3, Math.max(0.05, y + 0.2 + (2.6 + i % 4 * 0.7) * since - 4.9 * since * since), Math.sin(a) * v * since * 0.9 + 0.3); c.rotation.set(since * 6 + i, since * 4, i); });
  }
}

// ---------------------------------------------------------------- one frame
function frame(n) {
  const t = n / FPS; let shot = shots.find(s => t < s.end) ?? shots.at(-1);
  const len = shot.end - shot.start, local = t - shot.start, k = clamp(local / len, 0, 1), scene = sceneFor(shot);
  if (last && last !== scene) last.remove(propGroup, debris); last = scene;
  for (const p of [...Object.values(cast).map(c => c.person), ...crowd]) p.root.removeFromParent();
  if (shot.crowd && shot.crowd !== 'none') placeCrowd(shot, scene, t);
  for (const o of scene.children) if (o.blocks) o.visible = true;
  shot.hit = shot.hitAt ?? Math.min(0.12, len * 0.2);
  const change = shot.slow ? ease(local / (len * 0.85)) : spring((local - shot.hit) / 0.75);
  const placed = shot.actors.map(a => {
    const c = cast[a.id], p = c.person, spot = SPOTS[a.at] ?? SPOTS.center, solo = shot.actors.length === 1;
    p.stretch = Math.max(-0.7, lerp(a.from.stretch, a.to.stretch, change)); p.scale = Math.max(0.05, lerp(a.from.scale, a.to.scale, change));
    p.neckLength = lerp(a.from.neck, a.to.neck, change); p.bigHead = Math.max(0.1, lerp(a.from.head, a.to.head, change)); p.layout(t);
    const speaking = shot.speaker === a.id, m = Math.floor((local - (shot.voiceStart - shot.start)) * FPS);
    p.animate(t, k, a.pose, a.face, speaking ? shot.mouth[m] ?? 0 : 0, a.look, spot[0] <= 0 ? 1 : -1);
    p.setOpacity(clamp(lerp(a.from.opacity, a.to.opacity, ease(k * 1.4)), 0, 1));
    const walk = a.pose === 'walk' || a.pose === 'run' ? (k - 0.5) * (a.pose === 'run' ? 1.7 : 0.8) * len * 0.5 : 0;
    p.root.position.set(spot[0] * (solo && a.at !== 'back' ? 0.4 : a.pose === 'lean' ? 0.75 : 1), scene.floor ?? 0, spot[1]);
    const facing = { left: -0.7, right: 0.7, away: Math.PI }[a.turn] ?? (shot.actors.length > 1 && Math.abs(spot[0]) < 1 ? -Math.sign(spot[0]) * 0.42 : 0);
    p.root.rotation.y = facing; p.root.position.x += Math.sin(facing) * walk; p.root.position.z += Math.cos(facing) * walk;
    if (scene.chimney && a.at === 'back') { p.root.position.x = scene.chimney[0]; p.root.position.z = scene.chimney[1]; }
    if (scene.chestHigh) p.root.position.y = -p.headY + 0.75 + Math.sin(t * 1.4) * 0.05;
    scene.add(p.root); return { ...a, person: p };
  });
  const focus = placed.find(a => a.id === shot.focus) ?? placed.find(a => a.id === shot.speaker) ?? placed[0];
  aim(shot, placed, focus, scene, t, k, local);
  placeEffects(shot, scene, t, k, focus);
  scene.clouds?.forEach((c, i) => c.position.x += Math.sin(t * 0.05 + i) * 0.002);
  gl.render(scene, camera); ctx.drawImage(gl.domElement, 0, 0);
  if (shot.time === 'night') vignette();
  if (shot.popText) popText(shot, focus, local);
  captions(shot, t);
  const flash = shot.fx === 'crash' ? 1 - (local - shot.hit) / 0.12 : 0; if (flash > 0 && flash <= 1) { ctx.fillStyle = `rgba(255,255,255,${flash * 0.6})`; ctx.fillRect(0, 0, W, H); }
  return n;
}

/** What the shot is about: its middle and how many metres fit in the height of the picture. */
function frameUp(shot, placed, focus, scene) {
  if (!placed.length) return { x: 0, y: 1.6, z: 0, view: 5 };
  const p = focus.person, head = p.head.getWorldPosition(new THREE.Vector3()), size = p.base * p.scale, z = p.root.position.z;
  if (shot.camera === 'close') { const view = 2.35 * size * Math.max(0.8, p.bigHead); return { x: head.x, y: head.y - view * 0.13, z: head.z, view }; }
  if (scene.chestHigh) return { x: head.x, y: head.y - 0.4, z, view: 3.8 };
  const all = placed.filter(a => a === focus || shot.camera === 'wide' || !a.at.startsWith('back')), xs = all.map(a => a.person.root.position.x);
  const foot = Math.min(...all.map(a => a.person.root.position.y)), top = Math.max(...all.map(a => a.person.root.position.y + a.person.height + a.person.body.position.y));
  const x = (Math.min(...xs) + Math.max(...xs)) / 2, wide = (Math.max(...xs) - Math.min(...xs) + 1.25) / ASPECT;
  if (shot.camera === 'medium') {
    const chest = Math.max(0.95 * size, top - 1.55 * size), base = foot + chest * 0.55, view = Math.max((top - base) / 0.58, wide) * (shot.popText ? 1.12 : 1);
    return { x, y: top + view * 0.2 - view / 2, z, view };
  }
  const view = Math.max((top - foot) / 0.6, wide, scene.setName === 'house' ? 7.5 : 0) * (shot.camera === 'wide' ? 1.25 : 1);
  return { x, y: foot + view * 0.26, z, view };
}

/** The camera never rests: every move travels through the whole shot. Returns angles, distance factor and lens. */
const MOVES = {
  push: k => ({ yaw: lerp(0.28, -0.1, k), zoom: lerp(1.3, 0.84, ease(k)) }),
  pull: k => ({ yaw: lerp(-0.15, 0.3, k), zoom: lerp(0.72, 1.35, ease(k)) }),
  arcleft: k => ({ yaw: lerp(1, -0.95, k), zoom: 1.05 - Math.sin(k * Math.PI) * 0.14 }),
  arcright: k => ({ yaw: lerp(-1, 0.95, k), zoom: 1.05 - Math.sin(k * Math.PI) * 0.14 }),
  spin: (k, inside) => { const far = inside ? 1.3 : 1.9; return { yaw: lerp(-far, far, k), zoom: 1.04 }; }, // wide, but never behind the head
  roll: k => ({ yaw: lerp(-0.4, 0.35, k), zoom: lerp(1.2, 0.86, k), roll: lerp(-0.3, 0.26, ease(k)) }),
  vertigo: k => ({ yaw: Math.sin(k * 3) * 0.08, zoom: 1, fov: lerp(24, 88, ease(k)) }),
  whip: (k, _, s) => ({ yaw: 1.9 * Math.exp(-s * 9) - 0.16 * k, zoom: lerp(1.18, 0.88, k), roll: 0.25 * Math.exp(-s * 8) }),
  dive: (k, inside, s, len) => { const f = 1 - ease(s / Math.min(len * 0.72, 1.5)); return { yaw: 1.5 * f + lerp(0.12, -0.12, k), zoom: lerp(1.05, 0.86, k), away: f * (inside ? 0.45 : 1), roll: 0.2 * Math.sin(f * 3) }; },
  rise: (k, inside, s, len) => { const f = ease((s - len * 0.2) / (len * 0.8)); return { yaw: -1.3 * f, zoom: lerp(0.8, 1, k), away: f * (inside ? 0.45 : 1) }; },
};

/** Whether something stands on the line from the camera to the subject. */
function between(o, from, x, z) {
  const dx = x - from.x, dz = z - from.z, len = Math.hypot(dx, dz) || 1, along = ((o.x - from.x) * dx + (o.z - from.z) * dz) / len;
  return along > -2.5 && along < len - 1.2 && from.y < 9 && Math.abs((o.x - from.x) * dz - (o.z - from.z) * dx) / len < 2.4;
}

/** How far a head turns to look at the camera. Past the shoulder it swings back to the front, so it never has to jump sides. */
function headTurn(angle) {
  const side = Math.atan2(Math.sin(angle), Math.cos(angle)), far = Math.abs(side), limit = 2;
  return 0.85 * Math.sign(side) * (far < limit ? far : limit * (Math.PI - far) / (Math.PI - limit));
}

function aim(shot, placed, focus, scene, t, k, local) {
  const { x, y, z, view } = frameUp(shot, placed, focus, scene), inside = !scene.fog;
  const m = { roll: 0, away: 0, fov: FOV, ...(MOVES[shot.move] ?? MOVES.push)(k, inside, local, shot.end - shot.start) };
  let pitch = { low: -0.24, high: 0.55, wide: 0.13 }[shot.camera] ?? 0.06; pitch += Math.sin(t * 0.9) * 0.02;
  const near = view / 2 / Math.tan(m.fov * Math.PI / 360) * m.zoom * (m.away ? 1 : 1 + 0.22 * Math.exp(-local * 11)); // each cut lands with a small punch
  const d = near * Math.pow(Math.max(1, 46 / near), m.away), yaw = m.yaw + Math.sin(t * 1.1) * 0.03; pitch = lerp(pitch, 0.72, m.away);
  camera.fov = m.fov; camera.updateProjectionMatrix(); camera.up.set(Math.sin(m.roll + Math.sin(t * 0.8) * 0.02), Math.cos(m.roll), 0);
  camera.position.set(x + Math.sin(yaw) * d * Math.cos(pitch), Math.max(scene.chestHigh ? 0.35 : 0.22, y + Math.sin(pitch) * d), z + Math.cos(yaw) * d * Math.cos(pitch)); camera.lookAt(x, y, z);
  for (const o of scene.children) if (o.blocks) o.visible = !between(o.position, camera.position, x, z);
  // Heads follow the camera a little further than a neck should allow.
  for (const a of placed) if (a.look === 'camera' && a.turn !== 'away' && (shot.move === 'spin' || a === focus)) { const p = a.person, want = Math.atan2(camera.position.x - p.root.position.x, camera.position.z - p.root.position.z) - p.root.rotation.y; p.head.rotation.y = headTurn(want); }
  const sun = scene.sun;
  const shake = (shot.fx === 'crash' || shot.fx === 'shake') ? Math.exp(-Math.max(0, local - shot.hit) * 5) * (local > shot.hit) * 0.03 * d * 0.3 : 0;
  camera.position.x += Math.sin(t * 95) * shake; camera.position.y += Math.cos(t * 81) * shake;
  const r = clamp(Math.max(view * 0.8, m.away * 40), 6, 40), s = sun.shadow.camera; s.left = s.bottom = -r; s.right = s.top = r; s.near = 1; s.far = 140; s.updateProjectionMatrix();
  sun.target.position.set(x, Math.max(1, y), 0); sun.position.copy(sun.target.position).addScaledVector(scene.sunDir, 5);
}

// ---------------------------------------------------------------- 2D layer
function vignette() { const g = ctx.createRadialGradient(W / 2, H * 0.45, H * 0.3, W / 2, H * 0.45, H * 0.75); g.addColorStop(0, 'rgba(8,8,35,0)'); g.addColorStop(1, 'rgba(8,8,35,.38)'); ctx.fillStyle = g; ctx.fillRect(0, 0, W, H); }

function outlined(text, x, y, size, fill) {
  ctx.font = `900 ${size}px Story`; ctx.lineJoin = 'round'; ctx.strokeStyle = '#14121c'; ctx.lineWidth = size * 0.24; ctx.strokeText(text, x, y + size * 0.05); ctx.strokeText(text, x, y); ctx.fillStyle = fill; ctx.fillText(text, x, y);
}

function popText(shot, focus, local) {
  const k = (local - shot.hit) / 0.35; if (k <= 0 || !focus) return;
  const v = focus.person.head.getWorldPosition(new THREE.Vector3()).add(new THREE.Vector3(0, focus.person.height - focus.person.headY, 0)).project(camera), s = spring(k);
  ctx.save(); ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.font = '900 118px Story'; const half = ctx.measureText(shot.popText).width / 2 + 30;
  ctx.translate(clamp((v.x + 1) / 2 * W, half, W - half), clamp((1 - v.y) / 2 * H - 110, 200, 1000)); ctx.rotate(-0.06); ctx.scale(s, s); outlined(shot.popText, 0, 0, 118, '#6df08b'); ctx.restore();
}

/** One word at a time, in the middle, so the eyes never leave the picture. */
function captions(shot, t) {
  const word = shot.words?.findLast(w => t >= w[1] - 0.02); if (!word || t > shot.voiceEnd + 0.2) return;
  const text = word[0].replace(/^["'(]+|[.,"')]+$/g, ''), loud = /!$/.test(word[0]), size = Math.min(loud ? 128 : 104, 104 * 16 / Math.max(10, text.length));
  ctx.save(); ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.translate(W / 2, 1150); const s = 0.8 + 0.2 * spring((t - word[1]) / 0.2); ctx.scale(s, s);
  outlined(loud ? text.toUpperCase() : text, 0, 0, size, loud ? '#ffd93d' : '#ffffff'); ctx.restore();
}

const jpeg = (n, quality = 0.93) => { frame(n); return out.toDataURL('image/jpeg', quality).slice(23); };
window.studio = { load, frame, jpeg };
