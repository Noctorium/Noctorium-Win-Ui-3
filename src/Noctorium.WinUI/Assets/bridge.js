// Put into every page the window shows, before the page's own scripts. The player keeps one connection to the engine;
// this watches it for what is playing, for Windows' media controls and the tray, and sends the window's commands down
// it -- the page's own connection, so a page playing the sound itself keeps it.
(() => {
  // The page offers the mini player only in an app's window, which can make itself small for it.
  window.__noctoriumShell = true;
  const Native = window.WebSocket;
  const host = window.chrome && window.chrome.webview;
  if (!Native || !host) return;
  // The App icon setting: the window and the tray take the picture it names.
  window.noctoriumShell = { setIcon: (style) => host.postMessage('icon:' + style) };
  let live;
  class Watched extends Native {
    constructor(url, protocols) {
      super(url, protocols);
      // The player's own connection: the first, or the one it opens again after losing it.
      if (!String(url).endsWith('/api/live') || (live && live.readyState <= Native.OPEN)) return;
      live = this;
      this.addEventListener('message', (event) => {
        let message;
        try { message = JSON.parse(event.data); } catch { return; }
        if (message.kind !== 'part' || message.name !== 'playback') return;
        const playback = message.data || {};
        const track = playback.track;
        host.postMessage(JSON.stringify({
          playback: {
            status: playback.status,
            title: track ? track.title : null,
            artist: track ? track.artistLine : null,
            album: track && track.album ? track.album.title : null,
            artwork: track ? track.artworkUrl : null,
          },
        }));
      });
    }
  }
  window.WebSocket = Watched;
  window.__noctoriumCommand = (type, fields) => {
    if (live && live.readyState === Native.OPEN) live.send(JSON.stringify({ kind: 'command', id: 0, command: { ...fields, type } }));
  };
})();
