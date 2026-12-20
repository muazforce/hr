type InkShape = {
  harmonics: number[][]
  tendrils: number[][]
  dip: number
}

const TAU = Math.PI * 2
const FREQS = [3, 5, 8, 13, 21, 34, 55, 89, 144, 233]
const ROUGH = 0.22
const RIM_STEPS = 160
const KEYFRAMES = 36

function mulberry32(seed: number) {
  let a = seed >>> 0
  return function () {
    a = (a + 0x6d2b79f5) >>> 0
    let t = a
    t = Math.imul(t ^ (t >>> 15), t | 1)
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61)
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296
  }
}

function makeInk(seed: number): InkShape {
  const r = mulberry32(seed)
  const harmonics = FREQS.map((k) => [k, (0.6 + r() * 0.8) / Math.pow(k, 0.55), r() * TAU, (r() - 0.5) * 9])
  let sum = 0
  for (const h of harmonics) sum += h[1]
  for (const h of harmonics) h[1] *= ROUGH / sum
  const tendrils: number[][] = []
  for (let i = 0; i < 70; i++) tendrils.push([r() * TAU, 0.005 + r() * 0.018, 0.015 + Math.pow(r(), 1.6) * 0.14, r() * 0.7])
  for (let i = 0; i < 9; i++) tendrils.push([r() * TAU, 0.014 + r() * 0.03, 0.12 + r() * 0.22, r() * 0.45])
  return { harmonics, tendrils, dip: ROUGH }
}

function wrap(a: number) {
  a = a % TAU
  return a > Math.PI ? a - TAU : a < -Math.PI ? a + TAU : a
}

function rimAt(ink: InkShape, a: number, R: number, p: number) {
  let n = 0
  for (const h of ink.harmonics) n += h[1] * Math.sin(h[0] * a + h[2] + h[3] * p)
  let spike = 0
  for (const t of ink.tendrils) {
    const grow = Math.min(1, Math.max(0, (p - t[3]) / 0.3))
    if (grow <= 0) continue
    const d = wrap(a - t[0]) / t[1]
    if (d > 3 || d < -3) continue
    spike += t[2] * grow * Math.exp(-d * d)
  }
  return R * (1 + n + spike)
}

function coverRadius(ink: InkShape, ox: number, oy: number, w: number, h: number) {
  const far = Math.max(Math.hypot(ox, oy), Math.hypot(w - ox, oy), Math.hypot(ox, h - oy), Math.hypot(w - ox, h - oy))
  return (far / (1 - ink.dip)) * 1.02
}

function easeSpill(p: number) {
  const out = 1 - Math.pow(1 - p, 3)
  const smooth = p * p * (3 - 2 * p)
  return out * 0.55 + smooth * 0.45
}

function rimPath(ink: InkShape, ox: number, oy: number, Rend: number, p: number) {
  const R = Math.max(0.01, Rend * easeSpill(p))
  const parts: string[] = []
  for (let i = 0; i < RIM_STEPS; i++) {
    const a = (i / RIM_STEPS) * TAU
    const r = rimAt(ink, a, R, p)
    parts.push((i ? "L" : "M") + (ox + r * Math.cos(a)).toFixed(1) + " " + (oy + r * Math.sin(a)).toFixed(1))
  }
  parts.push("Z")
  return parts.join("")
}

export function spillKeyframes(x: number, y: number, w: number, h: number): Keyframe[] {
  const ink = makeInk((Math.random() * 2 ** 31) | 0)
  const Rend = coverRadius(ink, x, y, w, h)
  const frames: Keyframe[] = []
  for (let i = 0; i <= KEYFRAMES; i++) {
    const p = i / KEYFRAMES
    frames.push({ offset: p, clipPath: 'path("' + rimPath(ink, x, y, Rend, p) + '")' })
  }
  return frames
}
