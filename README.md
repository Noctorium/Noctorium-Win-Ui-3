# Noctorium WinUI

The whole Noctorium player in a native WinUI 3 window for Windows, running on Noctorium's own Kotlin engine. Nothing is
cut down:

- every service: YouTube Music, SoundCloud, Bandcamp, Spotify, VK Music, Apple Music, Deezer and Tidal;
- your sign-ins, library, queue, autoplay and radio;
- lyrics, the equaliser and volume boost, downloads and Connect;
- your Noctorium account and Stats, every theme, and every setting.

It's the same engine as Noctorium on the desktop and the phone, and the same player as `noctorium web`, shown in
WebView2 inside a WinUI 3 window. .NET and the Windows App SDK come inside the folder, so there's nothing to install
first. WebView2 is already part of Windows 10 and 11.

## How it works

1. **The engine starts.** The window runs the Noctorium CLI's engine as `noctorium web --shell`: the Kotlin engine
   that plays, searches, signs in and keeps your library. It listens on this computer only, behind a key, and tells
   the window where it is.
2. **The window opens the player.** It shows a loading screen, then the full player the engine serves.
3. **Links open in your browser,** not in the window.
4. **Closing the window leaves Noctorium in the tray, still playing.** Quitting from the tray stops the engine.

## Around the window

- **The tray icon.** Click it to bring the window back. Its menu plays, pauses and skips, shows the song playing as
  its tooltip, and quits. **Keep playing when the window is closed** turns the tray off for closing, so closing
  quits.
- **Start with Windows**, from the tray's menu. It starts in the tray, without the window.
- **One at a time.** Opening Noctorium WinUI again brings back the window of the one running, rather than starting a
  second engine.
- **Windows' media controls and the media keys.** The song, its artist and artwork show in Windows' media overlay and
  on the lock screen, and the keyboard's play, pause, next and previous keys work, whether the engine plays the sound
  or the window does.

The settings are kept under `HKEY_CURRENT_USER\Software\Noctorium\WinUI`, and starting with Windows in the usual
`Run` key.

Sign-ins and settings are the Noctorium CLI's own.

## Where the engine comes from

The window looks for the engine in this order:

1. `NOCTORIUM_CLI`: a launcher named outright.
2. **The engine packaged with the app**: `engine\` beside `noctorium-winui.exe`.
3. **A Noctorium CLI installed on this computer**, as `noctorium.exe` on the PATH.

`node scripts/fetch-engine.js` fills `engine\`, which the build copies beside the program:

- with no option, from the latest release;
- with `--tag v0.44.2`, from that release;
- with `--from <folder>`, from a CLI built beside this one.

## Running and building

You need the .NET 8 SDK.

```powershell
dotnet test tests/Noctorium.WinUI.Tests            # the engine's start, stop and failure cases
node scripts/fetch-engine.js                         # once: the engine, into engine\
dotnet run --project src/Noctorium.WinUI -r win-x64  # run it
dotnet publish src/Noctorium.WinUI -c Release -r win-x64 -o out   # the folder to ship
```

## License

GPL-3.0, as the rest of Noctorium.
