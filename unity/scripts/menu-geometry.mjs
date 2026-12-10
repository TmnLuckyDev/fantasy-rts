// AI-092: click targets of the setup menu, result screen and replace-save dialog, in CSS px. Mirrors FirstMatchSetupScreen.Compute,
// ComputeConfirm and FirstMatchResultScreen.Compute (no safe-area insets in a desktop or emulated browser). Keep in sync with those.
// Mirrors FirstMatchSetupScreen.Compute / ComputeConfirm / FirstMatchResultScreen.Compute (no safe-area insets in the browser).
export function geo(w, h) {
  const scale = Math.min(w / 420, h / 740), fu = scale >= 1 ? 14 : Math.ceil(14 / scale), ctl = Math.max(48, 48 / scale), W = w / scale, H = h / scale;
  const cw = Math.min(W - 40, 440), x = (W - cw) / 2, half = (cw - 8) / 2, labelH = fu * 1.6, cardH = 70 + 3.9 * fu;
  let y = 16 + fu * 2.7 + 6 + labelH + 2; const cardY = y; const diffY = cardY + cardH + 8 + labelH + 2 + ctl + 8 + labelH + 2; y = diffY + ctl + 10;
  const px = v => v * scale, c = (rx, ry, rw, rh) => [px(rx + rw / 2), px(ry + rh / 2)];
  const withSave = { resume: c(x, y, cw, ctl + 8), play: c(x, y + ctl + 8 + 2 + fu * 2.6 + 4, cw, ctl), settings: c(x, y + ctl + 8 + 2 + fu * 2.6 + 4 + ctl + 8, cw, ctl) };
  const noSave = { play: c(x, y, cw, ctl + 8), settings: c(x, y + ctl + 8 + 2 + fu * 2.6 + 4, cw, ctl) }; // AI-106: MATCH SETTINGS is the last row
  const orc = c(x + half + 8, cardY, half, cardH), human = c(x, cardY, half, cardH);
  // AI-093 step 4: the live difficulty row (EASY, NORMAL, HARD).
  const dw = (cw - 16) / 3, difficulty = { easy: c(x, diffY, dw, ctl), normal: c(x + dw + 8, diffY, dw, ctl), hard: c(x + 2 * (dw + 8), diffY, dw, ctl) };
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
