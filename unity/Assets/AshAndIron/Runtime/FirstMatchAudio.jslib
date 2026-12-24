// AI-054: browsers (iOS Safari above all) keep the audio context suspended until a user gesture. Resume it on every
// gesture while it is not running; this also covers a return from the background.
mergeInto(LibraryManager.library, {
  AshAndIronUnlockAudio__deps: ['$WEBAudio'],
  AshAndIronUnlockAudio: function () {
    var resume = function () {
      var context = typeof WEBAudio !== 'undefined' ? WEBAudio.audioContext : null;
      if (context && context.state !== 'running' && context.resume) context.resume();
    };
    ['pointerdown', 'pointerup', 'touchstart', 'touchend', 'keydown'].forEach(function (type) {
      window.addEventListener(type, resume, { capture: true, passive: true });
    });
  }
});
