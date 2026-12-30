mergeInto(LibraryManager.library, {
  // AI-438: canvas pixels per CSS px (Unity sizes the canvas by this), so the HUD can size its buttons in CSS px.
  AshAndIronPixelRatio: function () {
    return Module.devicePixelRatio || window.devicePixelRatio || 1;
  },

  AshAndIronHasEdgeMouse: function () {
    var mouse = Module.ashAndIronEdgeMouse;
    return (mouse && mouse.hasMouse) || window.matchMedia('(any-pointer: fine)').matches ? 1 : 0;
  },

  AshAndIronReadEdgeMouse: function (x, y) {
    var mouse = Module.ashAndIronEdgeMouse;
    if (!mouse || !mouse.inside || !document.hasFocus() || document.visibilityState !== 'visible') return 0;
    var rect = Module.canvas.getBoundingClientRect();
    if (mouse.x < rect.left || mouse.x >= rect.right || mouse.y < rect.top || mouse.y >= rect.bottom) return 0;
    if (document.elementFromPoint(mouse.x, mouse.y) !== Module.canvas) return 0;
    HEAPF32[x >> 2] = (mouse.x - rect.left) / rect.width;
    HEAPF32[y >> 2] = (mouse.y - rect.top) / rect.height;
    return mouse.generation;
  },

  AshAndIronBindCardTouch: function (callback) {
    var canvas = Module.canvas;
    var owned = null;
    var options = { capture: true, passive: false };

    function send(phase, touch) {
      var rect = canvas.getBoundingClientRect();
      var x = touch ? (touch.clientX - rect.left) / rect.width : 0;
      var y = touch ? (touch.clientY - rect.top) / rect.height : 0;
      return {{{ makeDynCall('iiff', 'callback') }}}(phase, x, y);
    }

    function receive(event) {
      if (owned === null) {
        if (event.type !== 'touchstart' || event.touches.length !== 1) return;
        var first = event.changedTouches[0];
        if (!send(0, first)) return;
        owned = first.identifier;
      } else if (owned >= 0) {
        if (event.type === 'touchstart' || event.type === 'touchcancel' || event.touches.length > 1) {
          send(3);
          owned = -1;
        } else {
          for (var i = 0; i < event.changedTouches.length; i++) {
            var touch = event.changedTouches[i];
            if (touch.identifier === owned) send(event.type === 'touchend' ? 2 : 1, touch);
          }
        }
      }

      // The command card owns this contact through release, so Unity cannot also synthesize a click.
      event.preventDefault();
      event.stopImmediatePropagation();
      if (event.touches.length === 0) owned = null;
    }

    var types = ['touchstart', 'touchmove', 'touchend', 'touchcancel'];
    types.forEach(function (type) { canvas.addEventListener(type, receive, options); });

    // Pointer events preserve the device type even when a touch also produces compatibility mouse events.
    var edgeMouse = Module.ashAndIronEdgeMouse = { inside: false, hasMouse: false, generation: 1, x: 0, y: 0 };
    function clearEdgeMouse() {
      edgeMouse.inside = false;
      edgeMouse.generation++;
    }
    function updateEdgeMouse(event) {
      if (event.pointerType !== 'mouse') {
        clearEdgeMouse();
        return;
      }
      edgeMouse.hasMouse = edgeMouse.inside = true;
      edgeMouse.x = event.clientX;
      edgeMouse.y = event.clientY;
    }
    var trackEdge = ['pointerenter', 'pointermove', 'pointerdown'];
    var clearEdge = ['pointerleave', 'pointercancel'];
    trackEdge.forEach(function (type) { canvas.addEventListener(type, updateEdgeMouse); });
    clearEdge.forEach(function (type) { canvas.addEventListener(type, clearEdgeMouse); });
    window.addEventListener('blur', clearEdgeMouse);
    document.addEventListener('visibilitychange', clearEdgeMouse);
    Module.ashAndIronUnbindCardTouch = function () {
      types.forEach(function (type) { canvas.removeEventListener(type, receive, options); });
      trackEdge.forEach(function (type) { canvas.removeEventListener(type, updateEdgeMouse); });
      clearEdge.forEach(function (type) { canvas.removeEventListener(type, clearEdgeMouse); });
      window.removeEventListener('blur', clearEdgeMouse);
      document.removeEventListener('visibilitychange', clearEdgeMouse);
      delete Module.ashAndIronEdgeMouse;
    };
  },

  AshAndIronUnbindCardTouch: function () {
    if (Module.ashAndIronUnbindCardTouch) Module.ashAndIronUnbindCardTouch();
    delete Module.ashAndIronUnbindCardTouch;
  }
});
