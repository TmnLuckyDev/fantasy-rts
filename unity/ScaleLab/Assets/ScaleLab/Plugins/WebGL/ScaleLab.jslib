// AI-151 scale lab: export and browser facts. Status is polled from C# (ScaleLab_TakeStatus) so no SendMessage target is needed.
mergeInto(LibraryManager.library, {
  ScaleLab_Post: function (urlPtr, bodyPtr) {
    var url = UTF8ToString(urlPtr), body = UTF8ToString(bodyPtr);
    window.__scaleLabStatus = 'SEND ...';
    fetch(url, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: body, cache: 'no-store' })
      .then(function (r) { return r.text().then(function (t) { window.__scaleLabStatus = 'SEND ' + r.status + ' ' + t.slice(0, 140); }); })
      .catch(function (e) { window.__scaleLabStatus = 'SEND failed: ' + e + ' (try COPY or SAVE)'; });
  },
  ScaleLab_Copy: function (bodyPtr) {
    var s = UTF8ToString(bodyPtr);
    function fallback() {
      var ta = document.createElement('textarea');
      ta.value = s; ta.setAttribute('readonly', ''); ta.style.position = 'fixed'; ta.style.top = '0'; ta.style.left = '0'; ta.style.opacity = '0';
      document.body.appendChild(ta); ta.focus(); ta.select(); ta.setSelectionRange(0, s.length);
      var ok = false; try { ok = document.execCommand('copy'); } catch (e) { }
      document.body.removeChild(ta);
      window.__scaleLabStatus = ok ? 'COPY ok (execCommand)' : 'COPY failed: use SHOW and copy by hand';
    }
    if (window.isSecureContext && navigator.clipboard && navigator.clipboard.writeText)
      navigator.clipboard.writeText(s).then(function () { window.__scaleLabStatus = 'COPY ok'; }, fallback);
    else fallback();
  },
  ScaleLab_Show: function (bodyPtr) {
    var s = UTF8ToString(bodyPtr);
    var box = document.getElementById('scalelab-show');
    if (!box) {
      box = document.createElement('div'); box.id = 'scalelab-show';
      box.style.cssText = 'position:fixed;inset:0;z-index:10;background:rgba(10,16,18,.94);display:flex;flex-direction:column;padding:10px;box-sizing:border-box';
      var close = document.createElement('button'); close.textContent = 'Close'; close.style.cssText = 'font:700 18px sans-serif;padding:10px;margin-bottom:8px';
      close.onclick = function () { box.style.display = 'none'; };
      var ta = document.createElement('textarea'); ta.id = 'scalelab-show-text'; ta.readOnly = true;
      ta.style.cssText = 'flex:1;width:100%;font:11px monospace;color:#e8e2d0;background:#10191b;border:1px solid #a96e2e;user-select:text;-webkit-user-select:text';
      box.appendChild(close); box.appendChild(ta); document.body.appendChild(box);
    }
    box.style.display = 'flex';
    var t = document.getElementById('scalelab-show-text'); t.value = s; t.focus(); t.select();
    window.__scaleLabStatus = 'SHOW open (select all and copy)';
  },
  ScaleLab_Save: function (namePtr, bodyPtr) {
    var name = UTF8ToString(namePtr), s = UTF8ToString(bodyPtr);
    try {
      var url = URL.createObjectURL(new Blob([s], { type: 'application/json' }));
      var a = document.createElement('a'); a.href = url; a.download = name; document.body.appendChild(a); a.click();
      setTimeout(function () { URL.revokeObjectURL(url); document.body.removeChild(a); }, 2000);
      window.__scaleLabStatus = 'SAVE ' + name;
    } catch (e) { window.__scaleLabStatus = 'SAVE failed: ' + e; }
  },
  ScaleLab_TakeStatus: function () {
    var s = window.__scaleLabStatus;
    if (!s) return 0;
    window.__scaleLabStatus = '';
    var n = lengthBytesUTF8(s) + 1, p = _malloc(n); stringToUTF8(s, p, n); return p;
  },
  ScaleLab_Info: function () {
    var L = window.__scaleLab || {}, r = '', v = '', ver = '';
    try {
      var gl = (typeof GLctx !== 'undefined') ? GLctx : null;
      if (gl) {
        ver = gl.getParameter(gl.VERSION);
        var ext = gl.getExtension('WEBGL_debug_renderer_info');
        if (ext) { r = gl.getParameter(ext.UNMASKED_RENDERER_WEBGL); v = gl.getParameter(ext.UNMASKED_VENDOR_WEBGL); }
        else { r = gl.getParameter(gl.RENDERER); v = gl.getParameter(gl.VENDOR); }
      }
    } catch (e) { }
    var c = document.querySelector('#unity-canvas');
    var o = {
      ua: navigator.userAgent, platform: navigator.platform || '', dpr: window.devicePixelRatio, dprUsed: L.dprUsed || 0,
      screen: [screen.width, screen.height], inner: [window.innerWidth, window.innerHeight],
      canvasCss: c ? [c.clientWidth, c.clientHeight] : null, backbuffer: c ? [c.width, c.height] : null,
      gpu: r, gpuVendor: v, glVersion: ver, heapBytes: HEAPU8.length, cores: navigator.hardwareConcurrency || 0, deviceMemory: navigator.deviceMemory || 0,
      rafMedianMs: L.rafMedian ? L.rafMedian() : 0, rafCount: L.rafCount ? L.rafCount() : 0,
      visibility: L.vis || [], battery: L.battery || null, secure: !!window.isSecureContext, href: location.href,
      pageLoadToNowMs: performance.now()
    };
    var s = JSON.stringify(o), n = lengthBytesUTF8(s) + 1, p = _malloc(n); stringToUTF8(s, p, n); return p;
  },
  ScaleLab_Now: function () { return performance.now(); },
  ScaleLab_HeapBytes: function () { return HEAPU8.length | 0; },
  ScaleLab_HiddenEvents: function () { var L = window.__scaleLab || {}; return (L.hiddenCount || 0) | 0; }
});
