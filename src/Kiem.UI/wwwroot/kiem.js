// The few things Blazor can't do itself.
window.kiem = {
  // Blazor numbers its history entries; at the first one there is nothing of Kiem to go back to.
  back() { const more = (history.state?._index ?? 0) > 0; if (more) history.back(); return more; },
  dialog(box, open) { if (open && !box.open) box.showModal(); else if (!open && box.open) box.close(); },
  /** Saves a text through the browser's download. */
  download(name, text) {
    const a = document.createElement('a');
    a.href = URL.createObjectURL(new Blob([text], { type: 'application/json' }));
    a.download = name;
    a.click();
    setTimeout(() => URL.revokeObjectURL(a.href), 10000);
  },
  /** Calls back when the page may be out of date: shown again, or changed in another tab. */
  onWake(target) {
    const wake = () => { if (!document.hidden) target.invokeMethodAsync('Wake'); };
    document.addEventListener('visibilitychange', wake);
    addEventListener('storage', wake);
  },
  language(code) { document.documentElement.lang = code; },
};
