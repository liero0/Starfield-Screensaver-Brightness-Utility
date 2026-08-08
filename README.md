# Starfield-Screensaver-Brightness-Utility
The nostalgic Windows screensaver style "flying through stars" animation. It starts in full screen and also dims the screen to minimum. Perfect for keeping the computer running, never to let it sleep, yet minimally distractive with the dim screen.

Arrow keys:
Left/right: decrease/increase the number of stars.
Up/down: increase/decrease the flying speed

Display Management: Uses standard Win32 kernel APIs (SetThreadExecutionState) to temporarily prevent the display from entering sleep mode while rendering.

WMI Hardware Interaction: Queries root\WMI (WmiMonitorBrightnessMethods) to record and temporarily adjust display brightness, restoring the original value upon exit.

Full-Screen Rendering: Uses borderless maximization (TopMost, hidden taskbar/cursor) purely to achieve a full-screen screensaver aesthetic.

compile:
C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /r:System.Management.dll /target:winexe /win32icon:"starfield sim.ico" /out:Starfield.exe Starfield.cs


<img width="555" height="312" alt="image" src="https://github.com/user-attachments/assets/6a76dfcc-2c0e-4eff-9c2e-29f651ee8aba" />
