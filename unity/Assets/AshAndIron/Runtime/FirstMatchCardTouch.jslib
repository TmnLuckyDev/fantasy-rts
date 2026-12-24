mergeInto(LibraryManager.library, {
  // AI-438: canvas pixels per CSS px (Unity sizes the canvas by this), so the HUD can size its buttons in CSS px.
  AshAndIronPixelRatio: function () {
    return Module.devicePixelRatio || window.devicePixelRatio || 1;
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
    Module.ashAndIronUnbindCardTouch = function () {
      types.forEach(function (type) { canvas.removeEventListener(type, receive, options); });
    };
  },

  AshAndIronUnbindCardTouch: function () {
    if (Module.ashAndIronUnbindCardTouch) Module.ashAndIronUnbindCardTouch();
    delete Module.ashAndIronUnbindCardTouch;
  }
});
