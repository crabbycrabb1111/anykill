KILLANY - AnyDesk Kill Switch
=============================

What it does
------------
- Runs completely silently in the background; it has no taskbar or system tray
  icon and opens no window on startup.
- Ctrl+Alt+K starts the anykiller SFX and plays antiany.mp4 fullscreen.
- When the sound ends, the video stops, AnyDesk processes are killed and the
  AnyDesk service is stopped.
- The last video frame stays on screen for about 0.9 seconds, then the desktop
  returns.
- Runs elevated (UAC). It does not use a kernel driver; the highest practical
  user-mode privilege is used: administrator plus SeDebugPrivilege.

Quick start
-----------
1. Double-click KillAny.exe and choose "Yes" in the UAC prompt.
2. The program waits invisibly in the background.
3. Press Ctrl+Alt+K when you need it.
4. To exit completely, press Ctrl+Alt+Shift+Q.
   (If the hotkey does not work: Task Manager -> KillAny.exe -> End task.)
   IMPORTANT: Pressing Ctrl+Alt+Shift+Q while the video is playing cancels the
   presentation and closes the program; AnyDesk is left untouched in that case.
   On a normal finish, the video stops and AnyDesk is killed.

Default hotkeys
---------------
- Trigger: Ctrl+Alt+K
- Exit:    Ctrl+Alt+Shift+Q

You can change them in settings.json, for example:
  "Ctrl+Shift+K", "F9", "Alt+F8"

Files
-----
KillAny.exe
settings.json
README.txt
assets\anykillersfx.mp3
assets\antiany.mp4
source\

IMPORTANT: Do not move KillAny.exe on its own. settings.json and the assets
folder must stay in the same folder as the executable. Copy the whole folder.

settings.json options
---------------------
hotkey       : Trigger hotkey (default Ctrl+Alt+K)
exitHotkey   : Exit hotkey (default Ctrl+Alt+Shift+Q)
sound        : SFX file (default assets/anykillersfx.mp3)
video        : Video file (default assets/antiany.mp4)
volume       : Volume from 0 to 100
muteVideo    : true  -> the video's own audio is muted; only the MP3 is heard
               false -> video audio and MP3 play together
allMonitors  : true  -> cover every monitor
log          : true  -> write %LOCALAPPDATA%\KillAny\killany.log

Timing rule
-----------
- The sound duration is the master timer. The video plays until the sound ends.
- If the video is shorter than the sound, it loops; if it is longer, it is cut.
- Example: a 7.6-second MP3 with an 8.3-second MP4 stops the video near the end
  and AnyDesk is killed.
- The included SFX is about 7.6 seconds and the video is about 8.3 seconds, so
  the full sequence plays and the kill lands on the final card.
- To show a longer video, make the MP3 at least as long as the video.
- If the sound file is missing, the video plays for its own duration.
- If the video is missing, a black screen is shown and the MP3 plays.
- If both are missing, AnyDesk is killed immediately without waiting.

Default media (stock)
---------------------
- assets\antiany.mp4 and assets\anykillersfx.mp3 are original stock assets
  generated specifically for KillAny. They are not personal or third-party
  footage.
- The SFX is about 7.6 seconds and the video is about 8.3 seconds, so the
  complete sequence plays by default.
- Replace them with your own files, or point sound/video in settings.json at
  another location. The SFX duration becomes the new sequence length.

What it does not do
-------------------
- It does not run at kernel level; there is no driver and no rootkit.
- It is not made unkillable from Task Manager. This is a deliberate safety
  boundary; making it truly unstoppable would require operating-system-level
  tampering.
- It does not add autostart or persistence. Put a shortcut in the Startup
  folder yourself if you want it to launch at login.
- It does not kill remote-access tools other than AnyDesk.

First run
---------
- Test with a short MP3 and a low volume.
- The video takes over the desktop when it starts; do not panic. It closes when
  the sound ends. Press Ctrl+Alt+Shift+Q to cancel.
- UAC approval is required the first time.

Safety / notes
--------------
- Use this tool only on your own computer.
- The binaries are unsigned. The complete source is included so you can audit
  and rebuild them yourself.
- Log file: %LOCALAPPDATA%\KillAny\killany.log
  Set "log": false in settings.json to disable it.

Why antivirus may flag it
-------------------------
KillAny is unsigned, the portable build is a self-extracting .NET bundle, and
the program intentionally kills processes and stops services. That combination
can trigger heuristic detection. The full source is in the source\ folder of
this package; read it and rebuild the executable yourself instead of trusting
the binary.

Source code in the package
--------------------------
The source\ folder contains the complete C#/WPF source, project file, manifest,
default settings and media assets. It is identical to the code used to build
KillAny.exe. With the .NET 10 SDK installed:
  cd source
  dotnet build KillAny.csproj -c Release

Building from source
--------------------
dotnet build KillAny.csproj -c Release

Small (framework-dependent) single file:
dotnet publish KillAny.csproj -c Release -p:PublishSingleFile=true
  -p:SelfContained=false -o dist

Portable (self-contained) single file:
dotnet publish KillAny.csproj -c Release -r win-x64 --self-contained true
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
  -p:EnableCompressionInSingleFile=true -o dist-standalone

The framework-dependent build requires the .NET 10 Desktop Runtime.
The self-contained build also works on computers without .NET installed.

Project home
------------
https://github.com/crabbycrabb1111/anykill
