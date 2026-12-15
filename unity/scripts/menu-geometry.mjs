// AI-092: click targets of the setup menu, result screen and replace-save dialog, in CSS px. Mirrors FirstMatchSetupScreen.Compute,
// ComputeConfirm and FirstMatchResultScreen.Compute (no safe-area insets in a desktop or emulated browser). Keep in sync with those.
// Mirrors FirstMatchSetupScreen.Compute / ComputeConfirm / FirstMatchResultScreen.Compute (no safe-area insets in the browser).
// AI-182a: lobby geometry mirrors FirstMatchSetupScreen.Compute (no Back button, no safe-area insets).
// AI-208: five race cards (3 rows), the OPPONENT row and the compact-card mode on short screens.
function lobby(w, h, hasSave, cards = 5) {
  const scale = Math.min(w / 420, h / 740), fu = scale >= 1 ? 14 : Math.ceil(14 / scale), ctl = Math.max(48, 48 / scale), W = w / scale, H = h / scale;
  const g = 10, pw = Math.min(W - 32, 420), x = (W - pw) / 2, landscape = W > H, phone = w <= 360.5;
  let pad = 16, w0 = pw - 2 * pad, cw = (w0 - g) / 2; const narrow = cw < 180;
  const hdrH = ctl, prim = Math.max(56, ctl + 8), msgH = hasSave ? fu * 2.6 : fu * 1.4, lh = fu * 1.2;
  let cardFull = narrow ? 8 + 36 + 2 + 2 * (fu + 3) * 1.15 + 2 + (phone ? 1 : 2) * lh + 8 : 8 + Math.max(40, 2 * (fu + 3) * 1.15) + 4 + 2 * lh + 8; cardFull = Math.max(72, cardFull);
  const rows = Math.max(1, Math.floor((cards + 1) / 2)), footH = fu * 1.5;
  let avail = H - 8 - 8 - footH - 6; if (landscape) avail -= fu * 1.3 + 4 + 27 + 12 + 22 * 2.16;
  const panelOf = (card, vgap, p) => p + hdrH + vgap + card + vgap + (rows - 1) * (card + vgap) + prim + vgap + ctl + vgap + ctl + vgap + ctl + 5 + msgH + p;
  const compact = cards > 2 && panelOf(cardFull, g, pad) > avail;
  const vg = compact ? 6 : g, cardH = compact ? 8 + Math.max(36, 2 * (fu + 3) * 1.15) + 8 : cardFull; if (compact) pad = 12;
  w0 = pw - 2 * pad; cw = (w0 - g) / 2;
  const panelH = panelOf(cardH, vg, pad);
  const tagH = fu * 1.3, ornH = 27, top = 8, bottom = H - 8, desired = (landscape ? 72 : phone ? 40 : 56) / Math.min(1, scale);
  const fixedH = tagH + 4 + ornH + 12 + panelH + 6 + footH, tf = Math.min(Math.max(Math.min(desired, (bottom - top - fixedH) / 2.16), 22), desired), blockH = tagH + 4 + tf * 2.16 + ornH;
  const py = landscape ? Math.max(top, top + (bottom - top - (blockH + 12 + panelH + 6 + footH)) / 2) + blockH + 12 : bottom - footH - 6 - panelH;
  const x0 = x + pad; let y = py + pad + hdrH + vg; const cardY = y; y += cardH + vg + (rows - 1) * (cardH + vg); const primY = y; y += prim + vg; const diffY = y; y += ctl + vg;
  const px = v => v * scale, c = (rx, ry, rw, rh) => [px(rx + rw / 2), px(ry + rh / 2)];
  const dw = (w0 - 12) / 3, difficulty = { easy: c(x0, diffY, dw, ctl), normal: c(x0 + dw + 6, diffY, dw, ctl), hard: c(x0 + 2 * (dw + 6), diffY, dw, ctl) };
  const settings = c(x0 + cw + g, y, cw, ctl), map = c(x0, y, cw, ctl), opponent = c(x0, y + ctl + vg, w0, ctl);
  return { W, H, scale, fu, ctl, resume: hasSave ? c(x0, primY, cw, prim) : null, play: hasSave ? c(x0 + cw + g, primY, cw, prim) : c(x0, primY, w0, prim), settings, map, opponent, human: c(x0, cardY, cw, cardH), orc: c(x0 + cw + g, cardY, cw, cardH), difficulty };
}

export function geo(w, h) {
  const ns = lobby(w, h, false), ws = lobby(w, h, true), { scale, fu, ctl, W, H } = ns;
  const noSave = { play: ns.play, settings: ns.settings }, withSave = { resume: ws.resume, play: ws.play, settings: ws.settings }, orc = ns.orc, human = ns.human, difficulty = ns.difficulty;
  const c = (rx, ry, rw, rh) => [(rx + rw / 2) * scale, (ry + rh / 2) * scale];
  const cx = (W - Math.min(W - 32, 380)) / 2, cwid = Math.min(W - 32, 380), py = H * .3;
  const by = py + 12 + fu * 2.2 + 4 + fu * 3.2 + 10, bw = (cwid - 36) / 2;
  const confirm = { keep: c(cx + 14, by, bw, ctl), replace: c(cx + 14 + bw + 8, by, bw, ctl) };
  const rw = Math.min(W - 24, 460), rx = (W - rw) / 2, rowH = Math.max(28, fu * 1.9);
  const ry = 12 + fu * 2.6 + fu * 3.2 + 8 + rowH * 9 + 4 + fu * 2.6 + 8, bw2 = (rw - 8) / 2; // AI-093 step 4: two-line detail
  const result = { again: c(rx, ry, bw2, ctl), menu: c(rx + bw2 + 8, ry, bw2, ctl) };
  return { withSave, noSave, orc, human, difficulty, confirm, result, settings: settingsGeo(w, h) };
}

// AI-106: mirrors FirstMatchSettingsScreen.Compute. rows[i] = { minus, plus } for cap, gold, wood, stone; later[i] the greyed rows.
export function settingsGeo(w, h) {
  const scale = Math.min(w / 420, h / 740), fu = scale >= 1 ? 14 : Math.ceil(14 / scale), c = Math.max(48, 48 / scale), W = w / scale;
  const sw = Math.min(W - 40, 440), x = (W - sw) / 2, px = v => v * scale, ctr = (rx, ry, rw, rh) => [px(rx + rw / 2), px(ry + rh / 2)];
  let y = 14 + fu * 2.2 + 4; const vw = Math.max(80, fu * 5.2), lw = sw - 2 * c - vw - 18, rows = [];
  for (let i = 0; i < 4; i++) { const mx = x + lw + 6; rows.push({ minus: ctr(mx, y, c, c), plus: ctr(mx + c + 6 + vw + 6, y, c, c) }); y += c + 4; }
  y += 2 + fu * 1.6 + 2; const cw = (sw - 8) / 2, later = [];
  for (let i = 0; i < 8; i++) later.push(ctr(x + (i % 2) * (cw + 8), y + Math.floor(i / 2) * (c + 4), cw, c));
  y += 4 * (c + 4) + fu * 2.4 + 4; const bw = (sw - 16) / 3;
  return { rows, later, reset: ctr(x, y, bw, c), save: ctr(x + bw + 8, y, bw, c), close: ctr(x + 2 * (bw + 8), y, bw, c) };
}
