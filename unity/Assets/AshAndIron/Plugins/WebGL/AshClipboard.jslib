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
  },

  // AI-509: the invite link. A phone gets its own share sheet; everywhere else (and when sharing fails) the link is copied.
  AshCanShare: function () {
    try { return navigator.share && window.matchMedia('(pointer: coarse)').matches ? 1 : 0; } catch (e) { return 0; }
  },
  AshShareLink__deps: ['AshCanShare'],
  AshShareLink: function (textPtr, urlPtr) {
    var text = UTF8ToString(textPtr), url = UTF8ToString(urlPtr);
    window.__ashShareState = 0;
    function old() {
      var ok = false;
      try {
        var t = document.createElement('textarea'); t.value = url; t.style.position = 'fixed'; t.style.opacity = '0'; document.body.appendChild(t); t.select(); ok = document.execCommand('copy'); document.body.removeChild(t);
      } catch (e) {}
      window.__ashShareState = ok ? 1 : 2;
    }
    function copy() {
      try {
        if (navigator.clipboard && navigator.clipboard.writeText) { navigator.clipboard.writeText(url).then(function () { window.__ashShareState = 1; }, old); return; }
      } catch (e) {}
      old();
    }
    if (_AshCanShare()) {
      try {
        // closing the sheet (AbortError) or a second tap while it is open (InvalidStateError) is not a failure
        navigator.share({ title: 'Ash & Iron', text: text, url: url }).catch(function (e) { if (!e || (e.name !== 'AbortError' && e.name !== 'InvalidStateError')) copy(); });
        return;
      } catch (e) {}
    }
    copy();
  },
  // 1 = the link was copied, 2 = it could not be, 0 = nothing new; read once
  AshShareState: function () { var s = window.__ashShareState || 0; window.__ashShareState = 0; return s; },

  // Return a changed invite fragment once. Keep unchanged frames allocation-free.
  AshReadInvite: function () {
    var hash = location.hash;
    if (hash === window.__ashInviteHash) return 0;
    if (hash.indexOf('#room=') !== 0) { window.__ashInviteHash = hash; return 0; }
    if (hash.length > 8192) hash = '#room='; // report a bad invite without copying a long fragment into Unity
    if (hash === window.__ashInviteHash) return 0;
    window.__ashInviteHash = hash;
    var n = lengthBytesUTF8(hash) + 1, ptr = _malloc(n);
    stringToUTF8(hash, ptr, n);
    return ptr;
  },

  // AI-509: takes the room code out of the address, so a reload does not join again
  AshClearInvite: function () {
    try {
      if (location.hash.indexOf('#room=') !== 0) return;
      history.replaceState(history.state, '', location.pathname + location.search);
      window.__ashInviteHash = location.hash;
    } catch (e) {}
  }
});
