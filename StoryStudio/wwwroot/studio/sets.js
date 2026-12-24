// The places a story can happen in. Every set stands around the origin; the actors stand near z = 0 and face +z.
import * as THREE from 'three';
import { box, mat } from './people.js';

const WALLS = ['#f08a6c', '#f4c55c', '#7cc0e0', '#a9d6a0', '#b9a2e0', '#f3a9bd', '#f2ead9'];
const ROOFS = ['#a8443c', '#3f5f8a', '#6b4a7c', '#3d7d6c', '#8a5638'];
const rnd = seed => () => (seed = (seed * 16807) % 2147483647) / 2147483647;

function plain(w, h, d, hex) { const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), mat(hex)); m.castShadow = m.receiveShadow = true; return m; }

function prism(w, h, d, hex) {
  const s = new THREE.Shape(); s.moveTo(-w / 2, 0); s.lineTo(w / 2, 0); s.lineTo(0, h); s.closePath();
  const g = new THREE.ExtrudeGeometry(s, { depth: d, bevelEnabled: false }); g.translate(0, 0, -d / 2);
  const m = new THREE.Mesh(g, mat(hex)); m.castShadow = m.receiveShadow = true; return m;
}

function ground(g, hex, size = 120) {
  const m = new THREE.Mesh(new THREE.PlaneGeometry(size, size), mat(hex)); m.rotation.x = -Math.PI / 2; m.receiveShadow = true; g.add(m); return m;
}

function windowPane(w, h, x, y, z, night) {
  const g = new THREE.Group(); g.position.set(x, y, z);
  g.add(box(w + 0.16, h + 0.16, 0.08, '#fbf7ee', 0, 0, 0, 0.03));
  const glass = new THREE.Mesh(new THREE.PlaneGeometry(w, h), night ? new THREE.MeshBasicMaterial({ color: '#ffd978' }) : mat('#8fd0ec')); glass.position.z = 0.05; g.add(glass);
  g.add(box(0.05, h, 0.03, '#fbf7ee', 0, 0, 0.06, 0.01), box(w, 0.05, 0.03, '#fbf7ee', 0, 0, 0.06, 0.01)); return g;
}

export function house(r, night, big = 1) {
  const g = new THREE.Group(), w = 3.1 * big, h = (2.5 + Math.floor(r() * 2) * 1.2) * big, d = 3, wall = WALLS[Math.floor(r() * WALLS.length)], roof = ROOFS[Math.floor(r() * ROOFS.length)];
  g.add(box(w, h, d, wall, 0, h / 2, 0, 0.05)); const top = prism(w + 0.5, 1.3 * big, d + 0.5, roof); top.position.y = h; g.add(top);
  g.add(box(0.4, 1.1, 0.4, '#b5654f', w * 0.28, h + 0.9 * big, -0.4, 0.03));
  g.add(box(0.86, 1.6, 0.12, '#fbf7ee', -w * 0.2, 0.8, d / 2, 0.03), box(0.7, 1.48, 0.14, roof, -w * 0.2, 0.74, d / 2 + 0.02, 0.03), box(0.08, 0.08, 0.1, '#f7c948', -w * 0.2 + 0.24, 0.75, d / 2 + 0.1, 0.04));
  g.add(windowPane(0.75, 0.75, w * 0.24, 1.15, d / 2 + 0.02, night && r() > 0.25));
  if (h > 3 * big) for (const x of [-0.24, 0.24]) g.add(windowPane(0.7, 0.7, w * x, h - 0.75, d / 2 + 0.02, night && r() > 0.4));
  return g;
}

function tree(r) {
  const g = new THREE.Group(), s = 0.8 + r() * 0.6, leaf = ['#4fae5c', '#66bd58', '#3b9a6a'][Math.floor(r() * 3)];
  g.add(box(0.26, 1.2, 0.26, '#8a5a3c', 0, 0.6, 0, 0.05), box(1.4, 1.1, 1.4, leaf, 0, 1.65, 0, 0.35), box(1, 0.8, 1, leaf, 0.1, 2.4, 0, 0.3));
  g.scale.setScalar(s); return g;
}

function cloud(r, hex = '#ffffff') {
  const g = new THREE.Group(), m = new THREE.MeshLambertMaterial({ color: hex, emissive: hex, emissiveIntensity: 0.25 });
  for (let i = 0; i < 4; i++) { const b = box(1.6 + r(), 0.8 + r() * 0.5, 1.1, hex, (i - 1.5) * 1.05, r() * 0.45, r() * 0.5, 0.36); b.material = m; b.castShadow = false; g.add(b); }
  return g;
}

function lamp(night) {
  const g = new THREE.Group(); g.add(box(0.1, 2.9, 0.1, '#3d4354', 0, 1.45, 0, 0.03), box(0.6, 0.1, 0.12, '#3d4354', 0.22, 2.9, 0, 0.03));
  const b = box(0.28, 0.14, 0.2, '#fff2c0', 0.42, 2.82, 0, 0.05); if (night) b.material = new THREE.MeshBasicMaterial({ color: '#ffe9a0' }); g.add(b); return g;
}

function streetScene(g, night, r, gap = false) {
  ground(g, night ? '#4c8a63' : '#86c96a');
  g.add(box(60, 0.06, 4.4, '#d9d2c5', 0, 0.0, 0.4, 0.02)); // pavement
  const road = box(60, 0.04, 7, '#565d6e', 0, 0.0, 6.1, 0.02); g.add(road);
  for (let i = -8; i < 9; i++) g.add(box(1.4, 0.05, 0.16, '#f3e6b8', i * 3.2, 0.01, 6.1, 0.01));
  for (let i = -5; i <= 5; i++) { if (gap && i === 0) continue; const h = house(r, night); h.position.set(i * 4.5, 0, -7 - r() * 0.7); h.blocks = true; g.add(h); }
  for (let i = -6; i <= 6; i++) { const t = tree(r); t.position.set(i * 4.5 + 2.25, 0, -4.9 - r()); t.blocks = true; g.add(t); if (i % 2) { const l = lamp(night); l.position.set(i * 4.5 + 1.2, 0, -3.9); g.add(l); } }
  g.add(box(60, 0.05, 2.4, '#d9d2c5', 0, 0, 10.8, 0.02));
  // The rest of the town: simple boxes, there for the flights over it.
  for (const z of [-15, -23, -31, 14, 22, 30]) for (let i = -8; i <= 8; i++) {
    const w = 3 + r(), h = 2.4 + r() * 2.6, x = i * 5.2 + r() * 1.4, n = new THREE.Group(), wall = plain(w, h, 3.4, WALLS[Math.floor(r() * 7)]), top = prism(w + 0.5, 1.2 + r() * 0.6, 3.9, ROOFS[Math.floor(r() * 5)]);
    wall.position.y = h / 2; top.position.y = h; n.add(wall, top); const s = z > 0 ? -1 : 1;
    for (const k of [-0.26, 0.26]) { const p = new THREE.Mesh(new THREE.PlaneGeometry(0.75, 0.75), night && r() > 0.35 ? new THREE.MeshBasicMaterial({ color: '#ffd978' }) : mat('#8fd0ec')); p.position.set(w * k, h - 0.9, s * 1.72); if (s < 0) p.rotation.y = Math.PI; n.add(p); }
    n.position.set(x, 0, z); n.blocks = true; g.add(n); if (r() > 0.5) { const t = tree(r); t.position.set(x + 2.6, 0, z + s * 2.6); t.blocks = true; g.add(t); }
  }
  hills(g, night);
}

function hills(g, night) {
  for (const [x, z, s, c] of [[-22, -46, 15, '#6fb56d'], [14, -52, 19, '#5fa877'], [38, -44, 13, '#7cc073'], [-46, -50, 17, '#5fa877']]) { const m = new THREE.Mesh(new THREE.SphereGeometry(s, 28, 16), mat(night ? '#2f5a5c' : c)); m.position.set(x, -s * 0.45, z); g.add(m); }
}

function skyThings(g, night, r, y = 11) {
  if (night) {
    const p = []; for (let i = 0; i < 500; i++) { const a = r() * Math.PI * 2, e = Math.acos(r() * 0.95); p.push(90 * Math.sin(e) * Math.cos(a), 90 * Math.cos(e), 90 * Math.sin(e) * Math.sin(a)); }
    const s = new THREE.BufferGeometry(); s.setAttribute('position', new THREE.Float32BufferAttribute(p, 3)); g.add(new THREE.Points(s, new THREE.PointsMaterial({ color: '#fff8e0', size: 3.2, sizeAttenuation: false, fog: false })));
    const moon = new THREE.Mesh(new THREE.SphereGeometry(4.2, 32, 24), new THREE.MeshBasicMaterial({ color: '#fff3cf', fog: false })); moon.position.set(11, y + 21, -60); g.add(moon);
  }
  g.clouds = []; for (let i = 0; i < 7; i++) { const c = cloud(r, night ? '#6c7ba8' : '#ffffff'); c.position.set((i - 3) * 8 + r() * 4, y + r() * 6, -22 - r() * 12); c.scale.setScalar(1 + r()); g.add(c); g.clouds.push(c); }
}

/** Seen from inside only, so the camera can circle through it. */
function wallPlane(w, x, z, turn, hex) { const m = new THREE.Mesh(new THREE.PlaneGeometry(w, 7), mat(hex)); m.position.set(x, 3.5, z); m.rotation.y = turn; m.receiveShadow = true; return m; }

function room(g, wall, floor, { ceiling = 0, width = 9, trim = '#fbf7ee' } = {}) {
  g.add(box(width * 3, 0.1, 30, floor, 0, -0.05, 11, 0.01), wallPlane(width, 0, -2.9, 0, wall), wallPlane(width, 0, 11, Math.PI, wall), box(width, 0.24, 0.08, trim, 0, 0.12, -2.87, 0.02));
  for (const s of [-1, 1]) g.add(wallPlane(14, s * width / 2, 4.1, -s * Math.PI / 2, wall));
  if (ceiling) { const c = box(width + 1, 0.16, 5.6, '#f6efe2', 0, ceiling + 0.08, -0.3, 0.01); g.add(c); g.ceiling = ceiling; }
}

function sign(text, w, h, bg, fg, font = 90) {
  const c = document.createElement('canvas'); c.width = 1024; c.height = Math.round(1024 * h / w); const x = c.getContext('2d');
  x.fillStyle = bg; x.fillRect(0, 0, c.width, c.height); x.fillStyle = fg; x.font = `800 ${font}px Story`; x.textAlign = 'center'; x.textBaseline = 'middle';
  text.split('\n').forEach((line, i, all) => x.fillText(line, 512, c.height / 2 + (i - (all.length - 1) / 2) * font * 1.25, 960));
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4;
  return new THREE.Mesh(new THREE.PlaneGeometry(w, h), new THREE.MeshLambertMaterial({ map: t }));
}

const BUILD = {
  town: (g, night, r) => streetScene(g, night, r),
  street: (g, night, r) => streetScene(g, night, r),
  house(g, night, r) { streetScene(g, night, r, true); const h = house(rnd(5), night, 1.12); h.position.set(0, 0, -1.6); g.add(h); const c = h.children[2].position; g.chimney = [c.x, c.z - 1.6]; },
  park(g, night, r) {
    ground(g, night ? '#4c8a63' : '#86c96a'); g.add(box(3, 0.04, 40, '#ead9b0', 0, 0, 4, 0.02)); hills(g, night);
    for (let i = 0; i < 26; i++) { const t = tree(r), a = r() * Math.PI, d = 5 + r() * 16; t.position.set(Math.cos(a) * d, 0, -Math.sin(a) * d - 1.5); g.add(t); }
    g.add(box(2, 0.12, 0.6, '#b9794a', -2.6, 0.5, -1.4), box(2, 0.6, 0.1, '#b9794a', -2.6, 0.95, -1.7)); for (const x of [-3.4, -1.8]) g.add(box(0.12, 0.5, 0.5, '#3d4354', x, 0.25, -1.4));
  },
  stage(g, night, r) {
    streetScene(g, night, r); g.add(box(6, 0.5, 3.4, '#b9794a', 0, 0.05, -0.6, 0.04)); g.floor = 0.3;
    for (const s of [-1, 1]) for (let i = 0; i < 6; i++) g.add(box(0.36, 0.5, 0.06, ['#e5484d', '#f6f3ec'][i % 2], s * (0.3 + i * 0.36), 0.05, 1.12, 0.01));
    for (const s of [-1, 1]) { g.add(box(0.1, 5, 0.1, '#e9e2d2', s * 2.8, 2.5, -1.9, 0.03)); for (let i = 0; i < 2; i++) g.add(box(0.8, 0.5, 0.04, '#3b7ddd', s * 2.35, 4.6 - i * 0.55, -1.9, 0.02)); }
    g.add(box(0.8, 0.95, 0.5, '#8a5638', 0, 0.75, 0.55, 0.05), box(0.95, 0.09, 0.62, '#6b4530', 0, 1.24, 0.55, 0.03));
  },
  hallway(g) {
    room(g, '#a8dcd1', '#e8dcc4', { width: 11 }); for (let i = -1; i < 12; i++) for (let j = 0; j < 9; j++) if ((i + j) % 2) g.add(box(1, 0.02, 1, '#d8c7a6', i - 5, 0.0, j - 3, 0.005));
    const c = ['#e5605f', '#f0a13c', '#3f86d6']; for (let i = 0; i < 11; i++) { if (i > 5 && i < 8) continue; const x = -4.7 + i * 0.86; g.add(box(0.8, 2.3, 0.4, c[i % 3], x, 1.15, -2.7, 0.04), box(0.05, 0.22, 0.06, '#f6f3ec', x + 0.26, 1.2, -2.47, 0.02)); for (let k = 0; k < 3; k++) g.add(box(0.42, 0.035, 0.03, '#2a2a33', x, 1.95 - k * 0.1, -2.49, 0.01)); }
    g.add(box(0.75, 0.3, 0.55, '#dfe6ec', 1.05, 1.24, -2.6, 0.08), box(0.62, 0.95, 0.35, '#aeb9c6', 1.05, 0.62, -2.7, 0.05), box(0.09, 0.15, 0.09, '#7f8a98', 1.2, 1.45, -2.6, 0.03));
    const s = sign('SCHOOL FAIR\nFRIDAY!', 1.5, 0.95, '#f7c948', '#2c3e70', 118); s.position.set(1.05, 2.5, -2.88); g.add(s);
  },
  classroom(g) {
    room(g, '#f6e3b4', '#c99767', { width: 9.5 }); g.add(box(4.6, 2.05, 0.12, '#a86f45', -0.2, 2.05, -2.85, 0.04)); const b = sign('MONDAY\nHomework is due!', 4.3, 1.75, '#2f6b52', '#eaf5ea', 110); b.position.set(-0.2, 2.05, -2.77); g.add(b);
    g.add(windowPane(1.1, 1.5, 3.4, 2.1, -2.87));
    for (const [x, z] of [[-2.6, 0.5], [2.6, 0.5], [-2.6, -1.4], [2.6, -1.4]]) { g.add(box(1.1, 0.08, 0.65, '#e9b872', x, 0.78, z, 0.03)); for (const s of [-1, 1]) g.add(box(0.07, 0.76, 0.5, '#6b7486', x + s * 0.45, 0.38, z, 0.02)); g.add(box(0.3, 0.05, 0.22, ['#e5605f', '#3f86d6'][(x > 0) ^ (z > 0) ? 1 : 0], x, 0.85, z, 0.01)); }
  },
  court(g, night, r) {
    ground(g, night ? '#4c8a63' : '#86c96a'); g.add(box(14, 0.05, 12, '#d9793f', 0, 0, 0, 0.01)); hills(g, night);
    const ring = new THREE.Mesh(new THREE.RingGeometry(1.7, 1.8, 48), mat('#fff6e6')); ring.rotation.x = -Math.PI / 2; ring.position.set(0, 0.04, 0.5); g.add(ring);
    g.add(box(0.2, 4, 0.2, '#3d4354', 0, 2, -3.4, 0.04), box(2.2, 1.4, 0.1, '#fbf7ee', 0, 4, -3, 0.03), box(0.85, 0.6, 0.02, '#e5484d', 0, 3.85, -2.94, 0.01), box(0.72, 0.48, 0.03, '#fbf7ee', 0, 3.85, -2.93, 0.01));
    const hoop = new THREE.Mesh(new THREE.TorusGeometry(0.42, 0.045, 10, 32), mat('#f0562f')); hoop.rotation.x = Math.PI / 2; hoop.position.set(0, 3.55, -2.45); g.add(hoop);
    for (let i = 0; i < 10; i++) { const a = i / 10 * Math.PI * 2, n = box(0.025, 0.6, 0.025, '#ffffff', Math.cos(a) * 0.34, 3.26, -2.45 + Math.sin(a) * 0.34, 0.01); g.add(n); }
    for (let k = 0; k < 3; k++) for (const s of [-1, 1]) g.add(box(3.6, 0.45, 0.8, ['#3f86d6', '#5a9be0', '#7db2ea'][k], s * 4.6, 0.25 + k * 0.45, -3.4 - k * 0.8, 0.03));
    for (let i = 0; i < 9; i++) { const t = tree(r); t.position.set((i - 4) * 3, 0, -8 - r() * 2); g.add(t); }
  },
  livingroom(g, night) {
    room(g, '#f3c0a4', '#c08a60', { ceiling: 2.75, width: 7 }); g.add(box(3.6, 0.03, 2.4, '#f3dfc0', 0, 0.01, 0.2, 0.01), box(3.1, 0.03, 1.9, '#d46a5a', 0, 0.02, 0.2, 0.01));
    g.add(box(2.5, 0.5, 0.95, '#3d8f8a', -0.2, 0.34, -2.1, 0.12), box(2.5, 0.7, 0.32, '#48a09a', -0.2, 0.85, -2.55, 0.13)); for (const s of [-1, 1]) g.add(box(0.32, 0.66, 0.95, '#48a09a', -0.2 + s * 1.35, 0.45, -2.1, 0.12)); g.add(box(0.5, 0.42, 0.16, '#f7c948', -0.9, 0.75, -2.2, 0.08));
    g.add(windowPane(1, 1.05, -2.35, 1.85, -2.87, false)); if (night) g.children.at(-1).children[1].material = mat('#2d3a6b');
    g.add(box(0.95, 0.75, 0.06, '#8a5638', 0.85, 1.95, -2.88, 0.02), box(0.8, 0.6, 0.04, '#bfe3ee', 0.85, 1.95, -2.85, 0.01), box(0.26, 0.24, 0.03, '#eab38a', 0.72, 1.97, -2.82, 0.05), box(0.22, 0.2, 0.03, '#ffd9b8', 1.02, 1.88, -2.82, 0.05));
    g.add(box(0.06, 1.35, 0.06, '#3d4354', 2.35, 0.7, -2.1, 0.02)); const s = box(0.55, 0.42, 0.55, '#ffe2a0', 2.35, 1.55, -2.1, 0.08); s.material = new THREE.MeshBasicMaterial({ color: '#ffe6ab' }); g.add(s);
    g.outside = true; hills(g, night);
  },
  clouds(g, night, r) {
    g.layer = []; for (let i = 0; i < 70; i++) { const c = cloud(r, night ? '#8593c4' : '#ffffff'), a = r() * Math.PI * 2, d = 1.7 + Math.sqrt(r()) * 20; c.position.set(Math.cos(a) * d, -0.75 - r() * 0.6, Math.sin(a) * d - 5); if (c.position.z > 2.2) c.position.y -= 0.8; c.rotation.y = r() * 3; c.scale.setScalar(0.8 + r() * 0.8); g.add(c); g.layer.push(c); }
    g.chestHigh = true;
  },
};
export const SETS = Object.keys(BUILD);

const LIGHT = {
  day: { sky: ['#58b7e8', '#cdeefa'], sun: ['#fff0d6', 2.5], fill: ['#e4f2ff', '#d9cdb0', 1.95], dir: [5, 9, 7] },
  sunset: { sky: ['#f0776a', '#ffd9a0'], sun: ['#ffb878', 2.6], fill: ['#ffcfc0', '#a07a8a', 1.5], dir: [-7, 5, 7] },
  night: { sky: ['#141b45', '#4a5596'], sun: ['#ffeede', 1.55], fill: ['#a9b2f0', '#6a6590', 1.75], dir: [5, 9, 6] },
};
const INDOOR = { hallway: 1, classroom: 1, livingroom: 1 };

export function buildSet(name, time) {
  const scene = new THREE.Scene(), night = time === 'night', L = LIGHT[time] ?? LIGHT.day, r = rnd(name.length * 7919 + 17);
  BUILD[name](scene, night, r); scene.setName = name;
  if (!INDOOR[name] || scene.outside) skyThings(scene, night, r, name === 'clouds' ? 6 : 11);
  const c = document.createElement('canvas'); c.width = 4; c.height = 512; const x = c.getContext('2d'), gr = x.createLinearGradient(0, 0, 0, 512); gr.addColorStop(0.1, L.sky[0]); gr.addColorStop(0.75, L.sky[1]); x.fillStyle = gr; x.fillRect(0, 0, 4, 512);
  scene.background = new THREE.CanvasTexture(c); scene.background.colorSpace = THREE.SRGBColorSpace;
  if (!INDOOR[name]) scene.fog = new THREE.Fog(L.sky[1], 38, 110);
  const warm = INDOOR[name] && night; // lamps are on indoors
  const sun = new THREE.DirectionalLight(warm ? '#ffe9cf' : L.sun[0], warm ? 2.2 : L.sun[1]); sun.position.set(...L.dir); sun.castShadow = true; sun.shadow.mapSize.set(2048, 2048); sun.shadow.bias = -0.0006; sun.shadow.normalBias = 0.03; sun.shadow.radius = 3;
  const hemi = new THREE.HemisphereLight(warm ? '#fff0e0' : L.fill[0], warm ? '#b08c7c' : L.fill[1], warm ? 1.9 : L.fill[2]);
  scene.add(sun, sun.target, hemi); scene.sun = sun; scene.sunDir = new THREE.Vector3(...L.dir);
  return scene;
}
