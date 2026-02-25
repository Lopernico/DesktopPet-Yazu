# 🚀 Desktop Companion - Complete Setup Guide

This guide will get you up and running with the Desktop Companion in minutes.

## Prerequisites Checklist

Before starting, ensure you have:

- [ ] Windows 10/11
- [ ] Visual Studio Code (https://code.visualstudio.com)
- [ ] .NET 6.0 LTS or later (https://dotnet.microsoft.com/download)

## Step 1: Verify .NET Installation

Open PowerShell and run:

```powershell
dotnet --version
```

You should see something like: `6.0.404` or `8.0.100`

**If .NET is not installed:**
1. Go to https://dotnet.microsoft.com/download
2. Download ".NET 6.0 LTS" (or 8.0 if you prefer newer)
3. Run the installer
4. Restart your computer

## Step 2: Open Project in VS Code

### Option A: Command Line (Recommended)

```powershell
cd "C:\Users\[YourUsername]\Downloads\dekstop companion"
code DesktopCompanion
```

### Option B: VS Code GUI

1. Open VS Code
2. Click **File → Open Folder**
3. Navigate to: `C:\Users\[YourUsername]\Downloads\dekstop companion\DesktopCompanion`
4. Click **Select Folder**

## Step 3: Install Extensions

VS Code should prompt you to install recommended extensions. If not:

1. Click Extensions icon (left sidebar, or Ctrl+Shift+X)
2. Search for: **C# Dev Kit**
3. Click **Install** (by Microsoft)
4. Wait for installation to complete (~30 seconds)

Recommended extension pack:
- **C# Dev Kit** - IntelliSense, debugging
- **NuGet Package Manager** - Managing dependencies
- **Makefile Tools** - Build tasks

## Step 4: Launch the Application

### Quick Start (One-Click)

**Windows (Batch):**
```powershell
# In PowerShell, inside the project folder:
.\run.bat
```

**PowerShell:**
```powershell
powershell -ExecutionPolicy Bypass -File run.ps1
```

### Manual Method

1. Open **Terminal** in VS Code (Ctrl + `)
2. Type:
   ```powershell
   dotnet run
   ```
3. Wait for compilation (~5-10 seconds on first run)

### What to Expect

- Application starts **minimized to system tray**
- Look for the icon in the **bottom-right corner** of your screen
- Click the icon to show the companion window

## Step 5: Test Audio Reactivity

1. **Click the system tray icon** to show the companion
2. **Play music** (YouTube, Spotify, media player, etc.)
3. **Watch the animation change** - the companion should switch from idle (green) to music (blue) frames

If animation doesn't change:
- Right-click companion → **Settings**
- Lower the **Audio Threshold** (try 0.02)
- Play music and try again

## Step 6: Customize Your Companion

### Change Sprite Animations

1. **Right-click the companion window**
2. Click **Settings**
3. Click **Browse** next to "Idle Animation Folder"
4. Navigate to your custom PNG folder
5. Click **Save**

### Adjust Animation Speed

In the Settings window:
- **Frame Rate**: Lower = faster animation
  - 100 ms = very fast
  - 120 ms = default
  - 200 ms = slower

### Adjust Audio Sensitivity

In the Settings window:
- **Audio Threshold**: How loud before animation changes
  - 0.01 = very sensitive (changes with whispers)
  - 0.05 = default (changes with music)
  - 0.20 = only loud sounds

## Step 7: Exit and Restart

### Graceful Exit

1. Right-click tray icon → **Exit**
2. All settings are automatically saved

### Restart

```powershell
dotnet run
```

## Project File Structure

```
DesktopCompanion/
├── MainWindow.xaml/.cs        ← Main window (drag-able, transparent)
├── SettingsWindow.xaml/.cs    ← Settings dialog
├── App.xaml/.cs               ← Application entry point
│
├── Audio/
│   └── AudioLevelMonitor.cs   ← Audio detection (safe)
│
├── Animation/
│   └── SpriteAnimator.cs      ← Animation system (frame-safe)
│
├── Config/
│   └── Settings.cs            ← Configuration persistence
│
├── Tray/
│   └── TrayIcon.cs            ← System tray logic
│
├── Assets/Sprites/
│   ├── idle/                  ← Idle animation PNGs
│   └── music/                 ← Music animation PNGs
│
├── run.bat                    ← Quick launcher (Windows)
├── run.ps1                    ← Quick launcher (PowerShell)
├── GenerateSprites.ps1        ← Test sprite generator
├── README.md                  ← Full documentation
└── SETUP_GUIDE.md             ← This file
```

## Common Issues & Fixes

### ❌ "The term 'dotnet' is not recognized"

**Solution:** .NET is not installed or not in PATH
1. Install .NET 6.0 LTS from https://dotnet.microsoft.com/download
2. Add to PATH:
   - Press Win+X → System
   - Click **Advanced system settings**
   - Click **Environment Variables**
   - Add: `C:\Program Files\dotnet`
3. Restart VS Code and PowerShell

### ❌ "Build failed" with extension errors

**Solution:** Restore dependencies
```powershell
dotnet clean
dotnet restore
dotnet build
```

### ❌ Companion window not appearing

**Solution:** Look in system tray
1. Right-click bottom-right corner taskbar
2. Look for "Desktop Companion" icon
3. Click icon to show window
4. If missing, restart: `dotnet run`

### ❌ Audio not being detected

**Solution:** Lower audio threshold
1. Right-click companion → Settings
2. Drag **Audio Threshold** slider to left (0.01-0.05)
3. Play loud music
4. Watch for animation change

### ❌ Custom sprites not loading

**Solution:** Check folder path and file format
1. Ensure PNG files are in selected folder
2. Files must be alphabetically sortable (e.g., `frame_01.png`, `frame_02.png`)
3. Check folder path in Settings is correct
4. Max 100 frames per animation

### ❌ Game crashes on startup

**Solution:** Reset to defaults
1. Delete settings file: `%APPDATA%\DesktopCompanion\settings.json`
2. Rebuild: `dotnet clean && dotnet build`
3. Run: `dotnet run`

## Development Tips

### Debugging in VS Code

1. Press **Ctrl + Shift + D** (Debug view)
2. Click **Run and Debug**
3. Select **.NET Desktop**
4. Breakpoints work like normal (click line number)

### Editing XAML

- MainWindow.xaml = Main window design
- SettingsWindow.xaml = Settings dialog design
- Use **IntelliSense** (Ctrl+Space) for element names

### Creating Custom Sprite Frames

Minimum workflow:
1. Create `Assets/Sprites/[animation_name]/` folder
2. Add PNG files (frame_01.png, frame_02.png, etc.)
3. Set path in Settings
4. Restart application (Ctrl+C, then dotnet run)

### Performance Optimization

- Sprite frames are cached (loaded once)
- Audio check runs every 100ms (~0.1% CPU)
- Animation updates only when needed
- No memory leaks (all objects properly disposed)

## Next Steps

1. **Replace test sprites** with your own custom character/design
2. **Fine-tune settings** for your preferred sensitivity
3. **Add more animation states** (e.g., sleep, excited, error)
4. **Share your creation!** 🎉

## Getting Help

### Check Logs

Run in terminal and watch for errors:
```powershell
dotnet run
```

### Verify Installation

```powershell
# Check .NET version
dotnet --version

# Check NAudio is installed
dotnet list package
```

### Settings File Location

```
%APPDATA%\DesktopCompanion\settings.json
```

Open to debug configuration issues.

## Resources

- **.NET Documentation:** https://docs.microsoft.com/en-us/dotnet/
- **WPF Tutorials:** https://wpf-tutorial.com
- **C# Guide:** https://docs.microsoft.com/en-us/dotnet/csharp/

## Success Indicators ✅

Once running, you should see:

1. **Tray icon appears** when app starts
2. **Gre circle animation** during idle (from test sprites)
3. **Blue animation** when playing music
4. **Window drags** when left-click + dragging
5. **Settings dialog** opens on right-click
6. **Settings persist** after restart

---

**Congratulations!** 🎉 Your Desktop Companion is ready to use!

For detailed customization, see [README.md](README.md).
