// AI-253a: COPY on the room screen. Called from the click that Unity forwards, so the browser still counts it as a user gesture.
mergeInto(LibraryManager.library, {
  AshClipboardWrite: function (ptr) {
    var text = UTF8ToString(ptr);
    try { window.__ashClipboard = text; } catch (e) {}
    try {
      if (navigator.clipboard && navigator.clipboard.writeText) { navigator.clipboard.writeText(text).catch(function () {}); return; }
    } catch (e) {}
    try {
      var t = document.createElement('textarea'); t.value = text; t.style.position = 'fixed'; t.style.opacity = '0'; document.body.appendChild(t); t.select(); document.execCommand('copy'); document.body.removeChild(t);
    } catch (e) {}
  }
});
