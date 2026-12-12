// Original Unity landmark sprites, painted at 2x and exported at the existing sprite footprint.
import { randomAt } from '../../src/client/art.ts';

type Point = [number, number];
type Prop = 'forest' | 'rock' | 'mine' | 'quarry';

export function landmarkArt(kind: Prop, variant: number) {
  const surface = document.createElement('canvas');
  surface.width = 88;
  surface.height = 96;
  const ctx = surface.getContext('2d')!;
  ctx.scale(2, 2);
  const random = randomAt(1237 + variant * 211);
  const fill = (color: string | CanvasGradient) => { ctx.fillStyle = color; ctx.fill(); };
  const shape = (color: string | CanvasGradient, ...points: Point[]) => {
    ctx.beginPath();
    ctx.moveTo(...points[0]);
    for (const point of points.slice(1)) ctx.lineTo(...point);
    ctx.closePath();
    fill(color);
  };
  const stroke = (color: string, width: number, ...points: Point[]) => {
    ctx.beginPath();
    ctx.moveTo(...points[0]);
    for (const point of points.slice(1)) ctx.lineTo(...point);
    ctx.strokeStyle = color;
    ctx.lineWidth = width;
    ctx.lineJoin = 'round';
    ctx.lineCap = 'round';
    ctx.stroke();
  };
  const oval = (color: string | CanvasGradient, x: number, y: number, rx: number, ry: number, angle = 0) => {
    ctx.beginPath();
    ctx.ellipse(x, y, rx, ry, angle, 0, Math.PI * 2);
    fill(color);
  };
  const ramp = (x: number, y: number, endX: number, endY: number, colors: string[]) => {
    const grad = ctx.createLinearGradient(x, y, endX, endY);
    colors.forEach((color, i) => grad.addColorStop(i / (colors.length - 1), color));
    return grad;
  };
  const shadow = ctx.createRadialGradient(23, 40, 2, 23, 40, 18);
  shadow.addColorStop(0, '#172219b8');
  shadow.addColorStop(1, '#17221900');
  oval(shadow, 23, 40, 19, 5);
  oval('#29332475', 23, 40, 9, 2);

  if (kind === 'forest') {
    const lean = [0, -3, 2][variant];
    shape(ramp(18, 30, 25, 33, ['#ab8851', '#765438', '#392d25']),
      [15, 41], [19, 37], [20 + lean, 20], [24 + lean, 19], [24, 37], [28, 41], [23, 40], [20, 42], [19, 40]);
    stroke('#c09a5e', .7, [20, 39], [21, 33], [21 + lean, 25]);
    stroke('#634a31', 2, [22, 32], [15 + lean, 24], [13 + lean, 17]);
    stroke('#634a31', 1.8, [22, 33], [28 + lean, 25], [29 + lean, 19]);
    const pine = variant === 2;
    const clusters: [number, number, number, number][] = pine
      ? [[22, 26, 13, 7], [21, 20, 11, 6], [21, 15, 8, 6], [22, 10, 5, 6], [22, 6, 2.4, 3.8]]
      : [[29, 22, 11, 9], [14, 21, 10, 8], [19, 12, 12, 9], [26, 15, 10, 8], [11, 16, 6, 5], [22, 22, 10, 7]];
    const colors = variant === 1 ? ['#a6b563', '#668846', '#315739'] : ['#91ae68', '#537d48', '#274b36'];
    for (const [cx, cy, rx, ry] of clusters) {
      ctx.beginPath();
      const count = 20;
      const points: Point[] = [];
      for (let i = 0; i < count; i++) {
        const angle = i * Math.PI * 2 / count;
        const radius = .80 + random() * .23;
        points.push([cx + Math.cos(angle) * rx * radius, cy + Math.sin(angle) * ry * radius]);
      }
      const mid = (a: Point, b: Point): Point => [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2];
      ctx.moveTo(...mid(points[count - 1], points[0]));
      points.forEach(([x, y], i) => ctx.quadraticCurveTo(x, y, ...mid(points[i], points[(i + 1) % count])));
      ctx.closePath();
      fill(ramp(cx - rx * .6, cy - ry, cx + rx * .45, cy + ry, colors));
      ctx.save();
      ctx.clip();
      for (let i = 0; i < rx * 2; i++) {
        const x = cx + (random() * 2 - 1) * rx;
        const y = cy + (random() * 2 - 1) * ry;
        oval(y < cy ? '#c1ce8066' : '#1f4a3655', x, y, .5 + random() * 1.25, .35 + random() * .55, -.45);
      }
      ctx.restore();
    }
    return surface;
  }

  const boulder = (x: number, y: number, w: number, h: number, warm = false) => {
    shape(ramp(x, y, x + w * .8, y + h, warm ? ['#b2a488', '#7b7765', '#474c46'] : ['#bbc1aa', '#7b8b7e', '#414e4b']),
      [x, y + h * .72], [x + w * .12, y + h * .29], [x + w * .40, y], [x + w * .71, y + h * .12],
      [x + w * .96, y + h * .43], [x + w, y + h * .78], [x + w * .76, y + h], [x + w * .29, y + h * .97]);
    shape('#28383357', [x + w * .71, y + h * .12], [x + w * .64, y + h * .48],
      [x + w * .76, y + h], [x + w, y + h * .78], [x + w * .96, y + h * .43]);
    stroke('#ebedc85c', .55, [x + w * .13, y + h * .29], [x + w * .40, y + .4], [x + w * .66, y + h * .11]);
    stroke('#39483e65', .55, [x + w * .14, y + h * .55], [x + w * .35, y + h * .44], [x + w * .62, y + h * .50]);
  };
  if (kind === 'mine') {
    boulder(4, 21, 18, 18, true);
    boulder(9, 11, 25, 26, true);
    boulder(23, 20, 17, 18, true);
    shape('#212622', [11, 37], [13, 27], [20, 22], [28, 23], [32, 29], [32, 38], [21, 40]);
    shape(ramp(20, 27, 24, 39, ['#171c1b', '#4a3929']), [15, 38], [16, 27], [27, 26], [29, 36], [28, 39]);
    for (const [x, y] of [[9, 29], [16, 17], [30, 20], [35, 29]] as Point[]) {
      shape('#9b6b34', [x - 1, y + 3], [x, y], [x + 3, y - 2], [x + 4, y + 1], [x + 2, y + 3]);
      stroke('#e6c576', .85, [x, y + .5], [x + 2, y - 1], [x + 3.5, y]);
    }
    stroke('#382a21', 3.6, [12, 39], [14, 26], [29, 25], [32, 38]);
    stroke('#a27147', 2.3, [12, 39], [14, 26], [29, 25], [32, 38]);
    stroke('#d2a270', .7, [13, 36], [14.5, 25.5], [28.8, 24.7]);
    for (const y of [37, 39, 42]) stroke('#664c36', 1.15, [15, y], [29, y - 1]);
    stroke('#b39c78', .9, [19, 32], [17, 43]);
    stroke('#9d8b72', .9, [24, 32], [28, 43]);
    boulder(30, 36, 10, 5, true);
    return surface;
  }
  boulder(4, 26, 20, 13);
  boulder(11 + variant, 16 + variant * 2, 23 - variant, 19 - variant);
  boulder(23, 26, 16, 13);
  if (kind === 'quarry') {
    shape('#bbc2ab', [5, 31], [11, 24], [22, 24], [24, 31], [18, 37], [5, 35]);
    shape('#718071', [5, 35], [18, 37], [24, 31], [22, 37], [17, 40], [6, 38]);
    stroke('#45342b', 1.8, [8, 38], [8, 22]);
    stroke('#c7a773', 1.7, [7, 23], [12, 22], [15, 23]);
  }
  return surface;
}
