mergeInto(LibraryManager.library, {
  // AI-406: the page reads this right after the SendMessage that asked for it.
  AshAndIronRecoveryState: function (kind) {
    window.ashRecoveryKind = kind;
  }
});
