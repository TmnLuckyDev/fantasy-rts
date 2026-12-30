// AI-092: click targets of the setup menu, result screen and replace-save dialog, in CSS px. Mirrors FirstMatchSetupScreen.Compute,
// ComputeConfirm and FirstMatchResultScreen.Compute (no safe-area insets in a desktop or emulated browser). Keep in sync with those.
// Mirrors FirstMatchSetupScreen.Compute / ComputeConfirm / FirstMatchResultScreen.Compute (no safe-area insets in the browser).
// AI-182a: lobby geometry mirrors FirstMatchSetupScreen.Compute (no Back button, no safe-area insets).
// AI-208: five race cards (3 rows), the OPPONENT row and the compact-card mode on short screens.
// AI-253a: `online` adds the PLAY ONLINE row (a build that has the quantum backend, which every Web build does).
function lobby(w, h, hasSave, cards = 5, online = true) {
  const scale = Math.min(w / 420, h / 740), fu = scale >= .98 ? 14 : Math.ceil(14 / scale), ctl = Math.max(48, 48 / scale), W = w / scale, H = h / scale;
  const g = 10, pw = Math.min(W - 32, 420), x = (W - pw) / 2, landscape = W > H, phone = w <= 360.5;
  let pad = 16, w0 = pw - 2 * pad, cw = (w0 - g) / 2; const narrow = cw < 180;
  const hdrH = ctl, prim = Math.max(56, ctl + 8), msgH = hasSave ? fu * 2.6 : fu * 1.4, lh = fu * 1.2;
  let cardFull = narrow ? 8 + 36 + 2 + 2 * (fu + 3) * 1.15 + 2 + (phone ? 1 : 2) * lh + 8 : 8 + Math.max(40, 2 * (fu + 3) * 1.15) + 4 + 2 * lh + 8; cardFull = Math.max(72, cardFull);
  const rows = Math.max(1, Math.floor((cards + 1) / 2)), footH = fu * 1.5;
  let avail = H - 8 - 8 - footH - 6; if (landscape) avail -= fu * 1.3 + 4 + 27 + 12 + 22 * 2.16;
  let split = false;
  const panelOf = (card, vgap, p) => p + hdrH + vgap + card + vgap + (rows - 1) * (card + vgap) + prim + vgap + ctl + vgap + ctl + vgap + ctl + (online && !split ? vgap + ctl : 0) + 5 + msgH + p;
  const compact = cards > 2 && panelOf(cardFull, g, pad) > avail;
  let vg = compact ? 6 : g; const cardH = compact ? 8 + Math.max(36, 2 * (fu + 3) * 1.15) + 8 : cardFull; if (compact) pad = 12;
  split = online && compact && panelOf(cardH, vg, pad) > avail;
  if (!landscape) { // AI-524: rows stand closer when the PRACTICE row would push the title off; the same without it, so PLAY never moves
    const offer = ctl + vg, title = 40; let card = cardH, small = compact;
    if (panelOf(card, vg, pad) + offer > avail) { small = true; card = (avail - panelOf(0, vg, pad) - offer) / rows; }
    if (!small && narrow && cards > 2) { const missing = title - (avail - panelOf(card, vg, pad) - offer - 4); if (missing > 0) card -= Math.min(Math.ceil(missing / rows), (fu + 3) * 1.15); }
    if (avail - panelOf(card, vg, pad) - offer - 4 < title) { vg = 4; split = online; }
  }
  w0 = pw - 2 * pad; cw = (w0 - g) / 2;
  const panelH = panelOf(cardH, vg, pad);
  const tagH = fu * 1.3, ornH = 27, top = 8, bottom = H - 8, desired = (landscape ? 72 : phone ? 40 : 56) / Math.min(1, scale);
  const fixedH = tagH + 4 + ornH + 12 + panelH + 6 + footH, tf = Math.min(Math.max(Math.min(desired, (bottom - top - fixedH) / 2.16), 22), desired), blockH = tagH + 4 + tf * 2.16 + ornH;
  const py = landscape ? Math.max(top, top + (bottom - top - (blockH + 12 + panelH + 6 + footH)) / 2) + blockH + 12 : bottom - footH - 6 - panelH;
  const x0 = x + pad; let y = py + pad + hdrH + vg; const cardY = y; y += cardH + vg + (rows - 1) * (cardH + vg); const primY = y; y += prim + vg; const diffY = y; y += ctl + vg;
  const px = v => v * scale, c = (rx, ry, rw, rh) => [px(rx + rw / 2), px(ry + rh / 2)];
  const dw = (w0 - 12) / 3, difficulty = { easy: c(x0, diffY, dw, ctl), normal: c(x0 + dw + 6, diffY, dw, ctl), hard: c(x0 + 2 * (dw + 6), diffY, dw, ctl) };
  const settings = c(x0 + cw + g, y, cw, ctl), map = c(x0, y, cw, ctl), ow = (w0 - g) * .58, opponent = split ? c(x0, y + ctl + vg, ow, ctl) : c(x0, y + ctl + vg, w0, ctl), onlineBtn = split ? c(x0 + ow + g, y + ctl + vg, w0 - ow - g, ctl) : c(x0, y + 2 * (ctl + vg), w0, ctl);
  return { W, H, scale, fu, ctl, resume: hasSave ? c(x0, primY, cw, prim) : null, play: hasSave ? c(x0 + cw + g, primY, cw, prim) : c(x0, primY, w0, prim), settings, map, opponent, online: onlineBtn, human: c(x0, cardY, cw, cardH), orc: c(x0 + cw + g, cardY, cw, cardH), difficulty };
}

export function geo(w, h) {
  const ns = lobby(w, h, false), ws = lobby(w, h, true), { scale, fu, ctl, W, H } = ns;
  const noSave = { play: ns.play, settings: ns.settings, online: ns.online }, withSave = { resume: ws.resume, play: ws.play, settings: ws.settings, online: ws.online }, orc = ns.orc, human = ns.human, difficulty = ns.difficulty;
  const c = (rx, ry, rw, rh) => [(rx + rw / 2) * scale, (ry + rh / 2) * scale];
  const cx = (W - Math.min(W - 32, 380)) / 2, cwid = Math.min(W - 32, 380), py = H * .3;
  const by = py + 12 + fu * 2.2 + 4 + fu * 3.2 + 10, bw = (cwid - 36) / 2;
  const confirm = { keep: c(cx + 14, by, bw, ctl), replace: c(cx + 14 + bw + 8, by, bw, ctl) };
  const rw = Math.min(W - 24, 460), rx = (W - rw) / 2, rowH = Math.max(28, fu * 1.9);
  const ry = 12 + fu * 2.6 + fu * 3.2 + fu * 1.6 + 8 + rowH * 9 + 4 + fu * 2.6 + 8, bw2 = (rw - 8) / 2; // AI-093 step 4: two-line detail; AI-457: time line
  const result = { again: c(rx, ry, bw2, ctl), menu: c(rx + bw2 + 8, ry, bw2, ctl) };
  return { withSave, noSave, orc, human, difficulty, confirm, result, settings: settingsGeo(w, h), online: onlineGeo(w, h) };
}

// AI-106: mirrors FirstMatchSettingsScreen.Compute. rows[i] = { minus, plus } for cap, gold, wood, stone; tiers = the HALL TIERS toggle.
export function settingsGeo(w, h) {
  const scale = Math.min(w / 420, h / 740), fu = scale >= .98 ? 14 : Math.ceil(14 / scale), c = Math.max(48, 48 / scale), W = w / scale;
  const sw = Math.min(W - 40, 440), x = (W - sw) / 2, px = v => v * scale, ctr = (rx, ry, rw, rh) => [px(rx + rw / 2), px(ry + rh / 2)];
  let y = 14 + fu * 2.2 + 4; const vw = Math.max(80, fu * 5.2), lw = sw - 2 * c - vw - 18, rows = [];
  for (let i = 0; i < 4; i++) { const mx = x + lw + 6; rows.push({ minus: ctr(mx, y, c, c), plus: ctr(mx + c + 6 + vw + 6, y, c, c) }); y += c + 4; }
  y += 2; const tiers = ctr(x, y, sw, c); // AI-457: the LATER boxes are gone
  y += c + 4 + fu * 2.4 + 4; const bw = (sw - 16) / 3;
  return { rows, tiers, reset: ctr(x, y, bw, c), save: ctr(x + bw + 8, y, bw, c), close: ctr(x + 2 * (bw + 8), y, bw, c) };
}

// AI-253a: mirrors FirstMatchOnlineScreen.Compute. menu { create, join, map, back }, join { keys: { A: [x, y], ... }, cancel, del, go }, room { copy, race, hero, ready, cancel }; centres in CSS px.
export const ROOM_ALPHABET = 'ABCDEFGHJKMNPQRSTUVWXYZ23456789';
export function onlineGeo(w, h) {
  const scale = Math.min(w / 420, h / 740), fu = scale >= .98 ? 14 : Math.ceil(14 / scale), ctl = Math.max(48, 48 / scale), W = w / scale, H = h / scale;
  const g = 10, pad = 16, prim = Math.max(56, ctl + 8), titleH = fu * 2.2, top = 8, bottom = H - 8;
  const px = (rx, ry, rw, rh) => [(rx + rw / 2) * scale, (ry + rh / 2) * scale];
  const frame = (step, build) => {
    const pw = Math.min(W - 32, step === 'join' ? 760 : 420), x = (W - pw) / 2, w0 = pw - 2 * pad, x0 = x + pad;
    const rects = {}; const y = build({ x0, w0, rects, at: () => pad + titleH + 6 });
    const py = Math.max(top, top + (bottom - top - (y + pad)) / 2); return { py, rects };
  };
  const out = {};
  { const f = frame('menu', c => { let y = c.at() + fu * 3.9 + g; c.rects.create = [c.x0, y, c.w0, prim]; y += prim + g; c.rects.join = [c.x0, y, c.w0, ctl]; y += ctl + g; const mapW = (c.w0 - g) * .66; c.rects.map = [c.x0, y, mapW, ctl]; c.rects.back = [c.x0 + mapW + g, y, c.w0 - mapW - g, ctl]; return y + ctl; });
    out.menu = Object.fromEntries(Object.entries(f.rects).map(([k, r]) => [k, px(r[0], r[1] + f.py, r[2], r[3])])); }
  { let keys = {}; const f = frame('join', c => {
      let y = c.at(); const codeH = Math.max(56, ctl); y += codeH + g;
      const cols = Math.max(4, Math.floor((c.w0 + 4) / (ctl + 4))), n = ROOM_ALPHABET.length, rows = Math.ceil(n / cols), kw = (c.w0 - (cols - 1) * 4) / cols;
      for (let i = 0; i < n; i++) keys[ROOM_ALPHABET[i]] = [c.x0 + (i % cols) * (kw + 4), y + Math.floor(i / cols) * (ctl + 4), kw, ctl];
      y += rows * (ctl + 4) - 4 + g; const bw = (c.w0 - 16) / 3;
      c.rects.cancel = [c.x0, y, bw, ctl]; c.rects.del = [c.x0 + bw + 8, y, bw, ctl]; c.rects.go = [c.x0 + 2 * (bw + 8), y, bw, ctl]; return y + ctl; });
    out.join = Object.fromEntries(Object.entries(f.rects).map(([k, r]) => [k, px(r[0], r[1] + f.py, r[2], r[3])]));
    out.join.keys = Object.fromEntries(Object.entries(keys).map(([k, r]) => [k, px(r[0], r[1] + f.py, r[2], r[3])])); }
  { const f = frame('room', c => {
      let y = c.at(); const codeH = Math.max(72, fu * 4.6), copyW = Math.max(96, ctl * 2); c.rects.copy = [c.x0 + c.w0 - copyW, y, copyW, codeH]; y += codeH + g;
      y += fu * 2.6 + 4; y += fu * 3.9 + g; const side = Math.max(ctl, fu * 2.9), half = (c.w0 - g) / 2; // AI-515; the two columns of a wide screen are not mirrored
      c.rects.race = [c.x0, y, half, side]; c.rects.hero = [c.x0 + half + g, y, c.w0 - half - g, side]; y += side + g; c.rects.ready = [c.x0, y, c.w0, prim]; y += prim + g; c.rects.cancel = [c.x0, y, c.w0, ctl]; return y + ctl; });
    out.room = Object.fromEntries(Object.entries(f.rects).map(([k, r]) => [k, px(r[0], r[1] + f.py, r[2], r[3])])); }
  return out;
}
