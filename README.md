# Macro Studio (Windows 10/11)

A native .NET 8 WinForms macro recorder/player with a separate KMDF/VHF driver starter.

## What works now
- Global mouse and keyboard recording (low-level Windows hooks)
- Playback through the documented Win32 `SendInput` API
- Mouse movement, buttons, wheel, key down/up and timing capture
- Save/load macros as JSON
- Stop playback immediately from the UI

## Build and run the desktop app
1. Install the .NET 8 SDK.
2. Open `MacroStudio.sln` in Visual Studio 2022, or run:
   ```powershell
   dotnet run --project .\MacroStudio.App\MacroStudio.App.csproj
   ```
3. Click **Record**, perform actions, then click **Stop**.
4. Click **Save** to save a `.json` macro. Use **Load** to reopen it.
5. Click **Play** to replay it. Playback is stopped by the Stop button.

The app records system-wide input while it is running. Do not record passwords or other sensitive input. Playback runs with the permissions of the app and cannot bypass Windows integrity/UIPI restrictions.

## Driver status: starter, not an installable driver
`Driver/VhfKmdfStarter` is the separate KMDF/VHF driver project shell and protocol design. It is intentionally not presented as a ready-to-install `.sys`: a complete virtual HID driver needs device descriptors, report queues, IOCTL validation, PnP/power handling, INF packaging, WDK builds and signing. Those pieces must be completed and tested on a disposable Windows test machine before installation.

The desktop app currently uses the documented `SendInput` backend so the project is usable immediately. The backend is isolated behind `IInputBackend`; a later step can add a VHF device backend and switch between them. The VHF driver should expose a narrowly scoped device interface and accept only validated mouse/keyboard HID reports from an authorized caller. It should not install keyboard/mouse class filters or patch kernel memory.

## Driver prerequisites for the next stage
- Visual Studio 2022 with **Desktop development with C++**
- Windows 10/11 SDK and matching Windows Driver Kit (WDK)
- A test VM or spare PC; do not experiment on your primary machine
- Test signing enabled only in that isolated test environment
- A signed INF/package for deployment

## Architecture
- `MacroStudio.App`: UI, JSON macro model, global hooks, playback engine
- `IInputBackend`: replaceable input transport
- `Driver/VhfKmdfStarter`: KMDF/VHF implementation starting point

## Safety
This is intended for user-authorized desktop automation. It has no stealth, persistence, credential capture, security bypass, or anti-cheat evasion features.
