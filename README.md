# Noctorium WinUI

A front-end of Noctorium: the whole player, every service and setting, in a WinUI 3 window. It is not installed on its own: Noctorium downloads it from **Settings › Front end**, for the same version as itself, and opens it from there.

## How it works

1. **Noctorium is the engine.** It plays the music and keeps the sign-ins, the library and the queue. When it opens this front-end it serves the player's page on this computer only, behind a key, and passes the address in `NOCTORIUM_ADDRESS`.
2. **This window shows that page.** Started any other way, it says to open it from Noctorium's Settings › Front end; an address that is not on this computer is refused.
3. **Noctorium waits in the tray** while this is open, and its window comes back when this closes.

## Around the window

- **The tray icon.** Click it to bring the window back. Its menu plays, pauses and skips, shows the song playing as
  its tooltip, and quits. **Keep playing when the window is closed** turns the tray off for closing, so closing
  quits.
- **Start with Windows**, from the tray's menu. It starts in the tray, without the window.
- **One at a time.** Opening Noctorium WinUI again brings back the window of the one running, rather than opening a
  second window.
- **Windows' media controls and the media keys.** The song, its artist and artwork show in Windows' media overlay and
  on the lock screen, and the keyboard's play, pause, next and previous keys work.

The settings are kept under `HKEY_CURRENT_USER\Software\Noctorium\WinUI`, and starting with Windows in the usual
`Run` key.

Sign-ins and settings are Noctorium's own.

## Running and building

You need the .NET 8 SDK.

```powershell
dotnet test tests/Noctorium.WinUI.Tests            # which addresses it takes
$env:NOCTORIUM_ADDRESS = 'http://127.0.0.1:7320/?key=…'   # a running Noctorium's page
dotnet run --project src/Noctorium.WinUI -r win-x64  # run it
dotnet publish src/Noctorium.WinUI -c Release -r win-x64 -o out   # the folder to ship
```

## License

GPL-3.0, as the rest of Noctorium.
