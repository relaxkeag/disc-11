# CMenu — Super Clean C# Console Menu

A joke/demo console menu built in C# with rich visual features.

## Features

- ASCII art logo with gradient coloring
- Keyboard-navigable nested menu system (arrow keys / WASD)
- **dB slider bars** for Master Volume, Bass Boost, Treble, Noise Gate
- **Discord integration** panel — set a webhook URL, fire a fake test hook, fake Nitro generator
- Visual Enhancements panel (ESP, crosshair, FOV)
- Aim Assist panel (aimbot, smoothing, triggerbot)
- Movement Hacks panel (speed, fly, bhop, noclip)
- Config save/load/reset (all pretend)
- Boot & exit animations
- Status bar with timed messages
- Fully self-contained — no external dependencies

## Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)

## Run

```bash
cd CMenu
dotnet run
```

## Controls

| Key | Action |
|-----|--------|
| `↑` / `W` | Navigate up |
| `↓` / `S` | Navigate down |
| `←` / `A` | Decrease slider |
| `→` / `D` | Increase slider |
| `Enter` | Select / toggle |
| `Esc` / `Backspace` | Go back |
| `Q` | Quit |

> **Disclaimer:** This is purely a joke/demo project. Nothing in here actually hooks into any game, sends real webhooks, or does anything malicious.
