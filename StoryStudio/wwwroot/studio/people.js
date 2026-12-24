// Blocky toy people: our own design, built from rounded boxes with a painted, animated face.
import * as THREE from 'three';

export const COLORS = {
  red: '#e5484d', orange: '#f5803e', yellow: '#f7c948', green: '#3fae6b', teal: '#23a6a0', blue: '#3b7ddd',
  navy: '#2c3e70', purple: '#8a5cd6', pink: '#f28bb3', white: '#f6f3ec', gray: '#8d95a3', black: '#2a2a33', brown: '#6b4530',
  light: '#ffd9b8', tan: '#eab38a', olive: '#c98f62', deep: '#8a5a3c', dark: '#5e3b2a', blond: '#f2c661', ginger: '#d9692f', silver: '#cfd4dc',
};
const color = (name, fallback) => COLORS[name] ?? COLORS[fallback];

const materials = new Map();
export function mat(hex, extra = {}) {
  const key = hex + JSON.stringify(extra);
  if (!materials.has(key)) materials.set(key, new THREE.MeshLambertMaterial({ color: hex, ...extra }));
  return materials.get(key);
}

const geometries = new Map();
/** A box with rounded edges, cached by size. */
export function roundBox(w, h, d, r = 0.08) {
  const key = [w, h, d, r].join();
  if (geometries.has(key)) return geometries.get(key);
  r = Math.min(r, w / 2, h / 2, d / 2);
  const n = 7, g = new THREE.BoxGeometry(1, 1, 1, n, n, n), p = g.attributes.position, no = g.attributes.normal;
  const inner = new THREE.Vector3(w / 2 - r, h / 2 - r, d / 2 - r), v = new THREE.Vector3(), c = new THREE.Vector3();
  // Bunch the grid lines at the edges, so the few segments all go to the rounding.
  const spread = (x, half) => { const s = Math.sign(x), a = Math.abs(x) * 2; return a < 0.15 ? 0 : s * (half - r + r * Math.min(1, Math.tan(Math.max(0, (a - 0.42) / 0.58) * Math.PI / 4))); };
  for (let i = 0; i < p.count; i++) {
    v.set(spread(p.getX(i), w / 2), spread(p.getY(i), h / 2), spread(p.getZ(i), d / 2));
    c.set(THREE.MathUtils.clamp(v.x, -inner.x, inner.x), THREE.MathUtils.clamp(v.y, -inner.y, inner.y), THREE.MathUtils.clamp(v.z, -inner.z, inner.z));
    v.sub(c);
    if (v.lengthSq() < 1e-10) v.set(no.getX(i), no.getY(i), no.getZ(i));
    v.normalize(); no.setXYZ(i, v.x, v.y, v.z);
    c.addScaledVector(v, r); p.setXYZ(i, c.x, c.y, c.z);
  }
  geometries.set(key, g);
  return g;
}

export function box(w, h, d, hex, x = 0, y = 0, z = 0, r = 0.06) {
  const m = new THREE.Mesh(roundBox(w, h, d, r), mat(hex));
  m.position.set(x, y, z); m.castShadow = m.receiveShadow = true;
  return m;
}

// ---------------------------------------------------------------- face
const BROWS = { neutral: [0, 0], happy: [-6, 0], worried: [-4, 0.3], shocked: [-20, 0.05], sad: [0, 0.36], smug: [-2, -0.12], angry: [10, -0.4], grin: [-14, 0.1], void: [-6, 0.12], dizzy: [-10, 0.2] };

function drawFace(ctx, face, mouth, blink, gaze) {
  ctx.clearRect(0, 0, 256, 256);
  const [lift, tilt] = BROWS[face] ?? BROWS.neutral, big = { shocked: 1.22, grin: 1.12, void: 1.15, dizzy: 1.2 }[face] ?? 1;
  if (face === 'void') blink = false;
  for (const side of [-1, 1]) {
    const x = 128 + side * 48, y = 104;
    ctx.save(); ctx.translate(x, y);
    if (blink) {
      ctx.strokeStyle = '#2b1d1a'; ctx.lineWidth = 8; ctx.lineCap = 'round';
      ctx.beginPath(); ctx.arc(0, -6, 18, 0.25 * Math.PI, 0.75 * Math.PI); ctx.stroke();
    } else if (face === 'void') {
      ctx.fillStyle = '#0b0710'; ctx.beginPath(); ctx.ellipse(0, 0, 25, 33, 0, 0, 7); ctx.fill();
      ctx.fillStyle = '#ff3b3b'; ctx.beginPath(); ctx.arc(gaze[0] * 9, gaze[1] * 11, 4.5, 0, 7); ctx.fill();
    } else if (face === 'dizzy') {
      ctx.fillStyle = '#fff'; ctx.beginPath(); ctx.arc(0, 0, 30, 0, 7); ctx.fill(); ctx.strokeStyle = '#2b1d1a'; ctx.lineWidth = 5; ctx.beginPath();
      for (let a = 0; a < 15; a += 0.3) ctx.lineTo(Math.cos(a * side) * a * 1.7, Math.sin(a * side) * a * 1.7); ctx.stroke();
    } else {
      ctx.fillStyle = '#fff'; ctx.beginPath(); ctx.ellipse(0, 0, 23 * big, 29 * big, 0, 0, 7); ctx.fill();
      const s = { shocked: 0.72, grin: 0.45 }[face] ?? 1;
      ctx.fillStyle = '#2b1d1a'; ctx.beginPath(); ctx.ellipse(gaze[0] * 9 - side * 3, gaze[1] * 11 + 2, 14 * s, 18 * s, 0, 0, 7); ctx.fill();
      ctx.fillStyle = '#fff'; ctx.beginPath(); ctx.arc(gaze[0] * 9 - side * 3 + 5, gaze[1] * 11 - 6, 5, 0, 7); ctx.fill();
      if (face === 'smug') { ctx.globalCompositeOperation = 'destination-out'; ctx.fillRect(-30, -34, 60, 26); ctx.globalCompositeOperation = 'source-over'; }
    }
    ctx.restore();
    ctx.save(); ctx.translate(x, 60 + lift); ctx.rotate(side * tilt);
    ctx.fillStyle = '#3a2620'; ctx.beginPath(); ctx.roundRect(-24, -6, 48, 12, 6); ctx.fill(); ctx.restore();
  }
  if (face === 'happy' || face === 'smug') {
    ctx.fillStyle = 'rgba(240,90,90,.28)';
    for (const x of [44, 212]) { ctx.beginPath(); ctx.ellipse(x, 152, 20, 13, 0, 0, 7); ctx.fill(); }
  }
  ctx.save(); ctx.translate(128, 178);
  ctx.strokeStyle = '#4a1f1c'; ctx.lineWidth = 9; ctx.lineCap = 'round';
  if (face === 'shocked' && mouth < 0.1) mouth = 0.55;
  if (face === 'grin') { // far too many teeth
    const h = 17 + mouth * 22; ctx.fillStyle = '#5a1f22'; ctx.beginPath(); ctx.moveTo(-74, -30); ctx.quadraticCurveTo(0, 2, 74, -30); ctx.quadraticCurveTo(62, h + 18, 0, h + 20); ctx.quadraticCurveTo(-62, h + 18, -74, -30); ctx.fill();
    ctx.save(); ctx.clip(); ctx.fillStyle = '#fffbe8'; for (let i = -7; i < 7; i++) { ctx.beginPath(); ctx.roundRect(i * 11 + 1, -34 + (1 - Math.abs(i + 0.5) / 7) * 18, 9.5, 24, 3); ctx.roundRect(i * 11 + 1, h - 6 - Math.abs(i + 0.5) * 2.5, 9.5, 26, 3); ctx.fill(); } ctx.restore();
  } else if (face === 'void') { ctx.fillStyle = '#0b0710'; ctx.beginPath(); ctx.ellipse(0, 4, 17, 12 + mouth * 34, 0, 0, 7); ctx.fill(); }
  else if (mouth > 0.08) {
    const w = 25 + 9 * (face === 'happy' ? 1 : 0), h = 8 + mouth * 30;
    ctx.fillStyle = '#5a1f22'; ctx.beginPath(); ctx.ellipse(0, 0, w, h, 0, 0, 7); ctx.fill();
    ctx.save(); ctx.clip(); ctx.fillStyle = '#fff'; ctx.fillRect(-40, -h - 2, 80, 9); ctx.fillStyle = '#f0787c'; ctx.beginPath(); ctx.ellipse(0, h, w * 0.7, h * 0.6, 0, 0, 7); ctx.fill(); ctx.restore();
  } else {
    ctx.beginPath();
    if (face === 'happy') ctx.arc(0, -20, 32, 0.2 * Math.PI, 0.8 * Math.PI);
    else if (face === 'sad') ctx.arc(0, 26, 26, 1.25 * Math.PI, 1.75 * Math.PI);
    else if (face === 'angry') ctx.arc(0, 30, 32, 1.3 * Math.PI, 1.7 * Math.PI);
    else if (face === 'worried') { ctx.moveTo(-22, 4); ctx.quadraticCurveTo(-10, -9, 0, 2); ctx.quadraticCurveTo(10, 12, 22, 0); }
    else if (face === 'smug') { ctx.moveTo(-18, 2); ctx.quadraticCurveTo(10, 14, 28, -10); }
    else { ctx.moveTo(-18, 0); ctx.lineTo(18, 0); }
    ctx.stroke();
  }
  ctx.restore();
}

// ---------------------------------------------------------------- hair and accessories
function addHair(head, style, hex) {
  const add = (...a) => head.add(box(...a));
  if (style === 'bald') return;
  if (style !== 'cap') add(0.84, 0.2, 0.8, hex, 0, 0.36, -0.02, 0.1);
  if (style === 'short') { add(0.84, 0.42, 0.2, hex, 0, 0.18, -0.33, 0.09); add(0.5, 0.15, 0.14, hex, -0.12, 0.31, 0.36, 0.07); }
  if (style === 'curly') for (let i = 0; i < 11; i++) { const a = i * 2.4, r = 0.13 + 0.024 * i; add(0.3, 0.27, 0.3, hex, Math.cos(a) * r, 0.47 - i * 0.012, Math.sin(a) * r - 0.03, 0.13); }
  if (style === 'long') { add(0.88, 0.95, 0.22, hex, 0, -0.08, -0.34, 0.1); for (const s of [-1, 1]) add(0.13, 0.72, 0.34, hex, s * 0.41, 0, -0.12, 0.06); add(0.62, 0.15, 0.13, hex, 0.06, 0.31, 0.36, 0.06); }
  if (style === 'bun') { add(0.84, 0.42, 0.2, hex, 0, 0.18, -0.33, 0.09); add(0.34, 0.32, 0.34, hex, 0, 0.58, -0.1, 0.15); add(0.66, 0.12, 0.12, hex, 0, 0.32, 0.36, 0.05); }
  if (style === 'spiky') for (let i = 0; i < 7; i++) { const m = box(0.17, 0.32, 0.2, hex, -0.33 + i * 0.11, 0.5, (i % 2) * 0.24 - 0.12, 0.05); m.rotation.z = (3 - i) * 0.17; head.add(m); }
  if (style === 'cap') { add(0.86, 0.27, 0.84, hex, 0, 0.34, 0, 0.12); add(0.6, 0.07, 0.34, hex, 0, 0.26, 0.52, 0.03); }
}

function addAccessory(kind, head, torso) {
  if (kind === 'glasses') { for (const s of [-1, 1]) { const m = new THREE.Mesh(new THREE.TorusGeometry(0.115, 0.02, 8, 24), mat('#22222a')); m.position.set(s * 0.15, 0.07, 0.42); head.add(m); } head.add(box(0.08, 0.025, 0.02, '#22222a', 0, 0.07, 0.42, 0.01)); }
  if (kind === 'tophat') { head.add(box(0.98, 0.06, 0.98, '#24242c', 0, 0.42, 0, 0.03)); head.add(box(0.62, 0.5, 0.62, '#24242c', 0, 0.68, 0, 0.05)); head.add(box(0.64, 0.1, 0.64, '#e5484d', 0, 0.5, 0, 0.03)); }
  if (kind === 'crown') { for (let i = 0; i < 8; i++) { const a = i * Math.PI / 4; head.add(box(0.2, i % 2 ? 0.2 : 0.3, 0.06, '#f7c948', Math.sin(a) * 0.3, 0.52, Math.cos(a) * 0.3, 0.02)); } }
  if (kind === 'tie') { torso.add(box(0.1, 0.36, 0.03, '#e5484d', 0, 0.36, 0.225, 0.02)); }
  if (kind === 'backpack') { torso.add(box(0.46, 0.5, 0.24, '#f5803e', 0, 0.34, -0.32, 0.1)); }
  if (kind === 'scarf') { torso.add(box(0.6, 0.24, 0.56, '#e5484d', 0, 0.68, 0, 0.11), box(0.17, 0.5, 0.08, '#c93a40', 0.16, 0.42, 0.25, 0.03)); }
  if (kind === 'headband') head.add(box(0.83, 0.1, 0.79, '#e5484d', 0, 0.22, 0, 0.04));
}

// ---------------------------------------------------------------- the person
const LEG = 0.5, TORSO = 0.62, HEAD = 0.74;

export class Person {
  constructor(look, seed = 0) {
    this.seed = seed;
    this.base = look.age === 'kid' ? 0.76 : look.age === 'teen' ? 0.9 : 1.04;
    const skin = color(look.skin, 'tan'), shirt = color(look.shirt, 'red'), pants = color(look.pants, 'navy'), hair = color(look.hairColor, 'brown');
    this.root = new THREE.Group();
    this.body = new THREE.Group(); this.root.add(this.body);
    this.legs = [-1, 1].map(side => {
      const hip = new THREE.Group(); hip.position.x = side * 0.15;
      hip.leg = box(0.25, 1, 0.27, pants, 0, -0.5, 0, 0.05); hip.shoe = box(0.29, 0.15, 0.4, '#f6f3ec', 0, 0, 0.05, 0.06);
      hip.add(hip.leg, hip.shoe); this.body.add(hip); return hip;
    });
    this.torso = new THREE.Group(); this.body.add(this.torso);
    this.chest = box(0.62, 1, 0.42, shirt, 0, 0.5, 0, 0.1); this.front = new THREE.Group(); this.torso.add(this.chest, this.front);
    this.arms = [-1, 1].map(side => {
      const shoulder = new THREE.Group(); shoulder.position.x = side * 0.41;
      shoulder.arm = box(0.19, 1, 0.21, shirt, 0, -0.5, 0, 0.08); shoulder.hand = box(0.21, 0.2, 0.22, skin, 0, 0, 0, 0.09);
      shoulder.add(shoulder.arm, shoulder.hand); this.torso.add(shoulder); return shoulder;
    });
    this.head = new THREE.Group(); this.torso.add(this.head);
    const scale = look.age === 'kid' ? 1.12 : 1; this.head.scale.setScalar(scale); this.headSize = HEAD * scale;
    this.head.add(box(0.8, HEAD, 0.76, skin, 0, 0, 0, 0.2));
    for (const s of [-1, 1]) this.head.add(box(0.1, 0.18, 0.16, skin, s * 0.42, -0.02, 0, 0.05));
    addHair(this.head, look.hair, look.hair === 'cap' ? shirt : hair);
    addAccessory(look.accessory, this.head, this.front);
    this.canvas = document.createElement('canvas'); this.canvas.width = this.canvas.height = 256; this.ctx = this.canvas.getContext('2d');
    this.texture = new THREE.CanvasTexture(this.canvas); this.texture.colorSpace = THREE.SRGBColorSpace; this.texture.anisotropy = 4;
    const face = new THREE.Mesh(new THREE.PlaneGeometry(0.66, 0.66), new THREE.MeshBasicMaterial({ map: this.texture, transparent: true, polygonOffset: true, polygonOffsetFactor: -2 }));
    face.position.set(0, -0.02, 0.385); this.head.add(face); this.face = face;
    this.neck = new THREE.Mesh(new THREE.BufferGeometry(), mat(skin)); this.neck.castShadow = this.neck.receiveShadow = true; this.torso.add(this.neck);
    this.headBase = scale; this.stretch = this.neckLength = 0; this.scale = this.bigHead = 1; this.layout(0);
  }

  /** Apply the current stretch and neck (both in metres), head size and scale. t makes a long neck sway. */
  layout(t) {
    const s = this.stretch / this.base, leg = Math.max(0.2, LEG + s * 0.55), torso = Math.max(0.36, TORSO + s * 0.45), arm = Math.min(0.56 + s * 0.3, 2.2);
    for (const hip of this.legs) { hip.position.y = leg; hip.leg.scale.y = leg; hip.leg.position.y = -leg / 2; hip.shoe.position.y = -leg + 0.075; }
    this.torso.position.y = leg - 0.04; this.legLength = leg;
    this.chest.scale.y = torso; this.chest.position.y = torso / 2; this.front.position.y = torso - TORSO;
    for (const a of this.arms) { a.position.y = torso - 0.09; a.arm.scale.y = arm; a.arm.position.y = -arm / 2 + 0.06; a.hand.position.y = -arm + 0.03; }
    const neck = Math.max(-0.2, this.neckLength / this.base), size = this.headSize * this.bigHead, w = t + this.seed;
    this.head.scale.setScalar(this.headBase * this.bigHead);
    const swing = Math.min(1.1, Math.max(0, neck - 0.15) * 0.16), at = k => new THREE.Vector3(Math.sin(w * 1.5 + k * 4) * swing * k, torso + neck * k, Math.sin(w * 1.1 + k * 3) * swing * 0.5 * k * k);
    this.head.position.copy(at(1)); this.head.position.y += size / 2 - 0.02;
    this.neck.visible = neck > 0.03;
    if (this.neck.visible) { const points = Array.from({ length: 12 }, (_, i) => at(i / 11)); points[0].y -= 0.1; points.push(points.at(-1).clone().add(new THREE.Vector3(0, 0.12, 0))); this.neck.geometry.dispose(); this.neck.geometry = new THREE.TubeGeometry(new THREE.CatmullRomCurve3(points), Math.min(120, 24 + Math.round(neck * 8)), 0.155, 12); }
    this.root.scale.setScalar(this.base * this.scale);
    this.headY = (leg + torso + neck + size / 2 - 0.06) * this.base * this.scale;
    this.height = this.headY + size / 2 * this.base * this.scale;
  }

  /** t: seconds in the episode, k: 0..1 through the shot, mouth: 0..1 */
  animate(t, k, pose, face, mouth, look, inward = 1) {
    const w = t + this.seed * 1.7, [L, R] = this.arms, [l, r] = this.legs, sin = Math.sin;
    for (const g of [L, R, l, r, this.head, this.body, this.torso]) g.rotation.set(0, 0, 0);
    this.body.position.set(0, 0, 0);
    const breath = sin(w * 2.6) * 0.012; this.torso.scale.set(1 + breath, 1 - breath, 1);
    L.rotation.z = -0.13 - breath; R.rotation.z = 0.13 + breath;
    this.head.rotation.z = sin(w * 1.3) * 0.03;
    const talk = mouth * 0.09;
    if (pose === 'walk' || pose === 'run') {
      const f = pose === 'run' ? 13 : 8, a = pose === 'run' ? 0.95 : 0.6, s = sin(w * f);
      l.rotation.x = s * a; r.rotation.x = -s * a; L.rotation.x = -s * a; R.rotation.x = s * a;
      this.body.position.y = Math.abs(sin(w * f)) * 0.06; this.body.rotation.x = pose === 'run' ? 0.16 : 0.04;
    } else if (pose === 'talk') { R.rotation.x = -0.75 + sin(w * 6) * 0.25; R.rotation.z = 0.32; L.rotation.x = -0.25 + sin(w * 5) * 0.14; }
    else if (pose === 'point') { R.rotation.x = -1.5; R.rotation.z = 0.15 + sin(w * 9) * 0.03; }
    else if (pose === 'cheer') { L.rotation.z = -2.6 + sin(w * 11) * 0.2; R.rotation.z = 2.6 - sin(w * 11) * 0.2; this.body.position.y = Math.abs(sin(w * 7)) * 0.2; }
    else if (pose === 'shrug') { L.rotation.set(-0.7, 0, -0.75); R.rotation.set(-0.7, 0, 0.75); this.head.rotation.z = 0.15; }
    else if (pose === 'hug') { L.rotation.set(-1.35, 0, 0.35); R.rotation.set(-1.35, 0, -0.35); }
    else if (pose === 'reach') { R.rotation.x = -2.85 + sin(w * 8) * 0.1; this.head.rotation.x = -0.3; this.body.position.y = Math.max(0, sin(w * 8)) * 0.07; }
    else if (pose === 'cry') { L.rotation.set(-2.2, 0, 0.5); R.rotation.set(-2.2, 0, -0.5); this.head.rotation.x = 0.25; this.body.position.y = sin(w * 16) * 0.012; }
    else if (pose === 'jump') { this.body.position.y = Math.sin(Math.min(1, k * 1.3) * Math.PI) * 1.1; L.rotation.z = -2.4; R.rotation.z = 2.7; l.rotation.x = 0.5; r.rotation.x = -0.4; }
    else if (pose === 'scared') { L.rotation.set(-1.9, 0, 0.25); R.rotation.set(-1.9, 0, -0.25); this.body.position.x = sin(w * 45) * 0.012; this.body.rotation.x = -0.09; }
    else if (pose === 'lean') { this.body.rotation.z = -0.16 * inward; (inward > 0 ? R : L).rotation.z = 1.45 * inward; }
    else if (pose === 'float') { this.body.position.y = 0.5 + sin(w * 1.8) * 0.15; this.body.rotation.z = sin(w * 0.9) * 0.2; L.rotation.z = -1.1; R.rotation.z = 1.1; l.rotation.x = 0.3; r.rotation.x = -0.2; }
    else if (pose === 'glitch') { const j = Math.floor(w * 15); this.head.rotation.z = sin(j * 12.9) * 0.6; this.body.position.x = sin(j * 7.7) * 0.1; L.rotation.z = -1.5 + sin(j * 3.1) * 1.4; R.rotation.z = 1.5 + sin(j * 5.3) * 1.4; }
    this.head.rotation.x += { up: -0.42, down: 0.32 }[look] ?? 0;
    this.head.rotation.y += { left: -0.6, right: 0.6 }[look] ?? 0;
    this.head.rotation.x -= talk;
    const gaze = { left: [-1, 0], right: [1, 0], up: [0, -1], down: [0, 0.9] }[look] ?? [sin(w * 0.7) * 0.15, 0];
    const blink = (w * 0.37) % 1 > 0.965, key = [face, mouth.toFixed(1), blink, gaze.map(g => g.toFixed(1))].join();
    if (key !== this.faceKey) { this.faceKey = key; drawFace(this.ctx, face, mouth, blink, gaze); this.texture.needsUpdate = true; }
  }

  setOpacity(o) {
    if (o === this.opacity) return; this.opacity = o;
    this.root.traverse(m => { if (m.isMesh) { if (o < 1 && !m.ghost) { m.solid = m.material; m.ghost = m.material = m.material.clone(); } if (m.ghost) { m.material = o < 1 ? m.ghost : m.solid; m.ghost.transparent = true; m.ghost.opacity = o; } m.castShadow = o > 0.5 && m !== this.face; } });
  }
}
