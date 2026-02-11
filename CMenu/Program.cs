using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace CMenu
{
    // ──────────────────────────────────────────────────────────────
    //  SUPER CLEAN C# CONSOLE MENU  —  For Educational / Joke Use
    // ──────────────────────────────────────────────────────────────

    class Program
    {
        static void Main(string[] args)
        {
            Console.Title = "★ CMenu v4.2.0 — Premium Edition ★";
            Console.CursorVisible = false;

            try { Console.SetWindowSize(Math.Min(120, Console.LargestWindowWidth), Math.Min(40, Console.LargestWindowHeight)); }
            catch { /* non-critical */ }

            Menu menu = new Menu();
            menu.Run();
        }
    }

    // ──────────────────────── Render Helpers ────────────────────────

    static class Renderer
    {
        // Brand colours
        public static ConsoleColor Accent      = ConsoleColor.Cyan;
        public static ConsoleColor AccentAlt   = ConsoleColor.Magenta;
        public static ConsoleColor Dim         = ConsoleColor.DarkGray;
        public static ConsoleColor Highlight   = ConsoleColor.White;
        public static ConsoleColor Success     = ConsoleColor.Green;
        public static ConsoleColor Danger      = ConsoleColor.Red;
        public static ConsoleColor Warning     = ConsoleColor.Yellow;
        public static ConsoleColor SliderFill  = ConsoleColor.Cyan;
        public static ConsoleColor SliderEmpty = ConsoleColor.DarkGray;

        public static void WriteAt(int x, int y, string text, ConsoleColor fg = ConsoleColor.Gray, ConsoleColor bg = ConsoleColor.Black)
        {
            Console.SetCursorPosition(x, y);
            Console.ForegroundColor = fg;
            Console.BackgroundColor = bg;
            Console.Write(text);
            Console.ResetColor();
        }

        public static void WriteCenter(int y, string text, ConsoleColor fg = ConsoleColor.Gray)
        {
            int x = Math.Max(0, (Console.WindowWidth - text.Length) / 2);
            WriteAt(x, y, text, fg);
        }

        public static void ClearLine(int y)
        {
            Console.SetCursorPosition(0, y);
            Console.Write(new string(' ', Console.WindowWidth - 1));
        }

        public static void DrawBox(int x, int y, int w, int h, ConsoleColor borderColor)
        {
            string top    = "╔" + new string('═', w - 2) + "╗";
            string bottom = "╚" + new string('═', w - 2) + "╝";
            string side   = "║" + new string(' ', w - 2) + "║";

            WriteAt(x, y, top, borderColor);
            for (int i = 1; i < h - 1; i++)
                WriteAt(x, y + i, side, borderColor);
            WriteAt(x, y + h - 1, bottom, borderColor);
        }

        public static void DrawSlider(int x, int y, int width, double value, double min, double max, ConsoleColor fill, ConsoleColor empty, string label, string unit)
        {
            double ratio = Math.Clamp((value - min) / (max - min), 0, 1);
            int filled = (int)(ratio * width);
            int unfilled = width - filled;

            WriteAt(x, y, label + " ", Highlight);
            int barX = x + label.Length + 1;

            WriteAt(barX, y, "▐", Dim);
            WriteAt(barX + 1, y, new string('█', filled), fill);
            WriteAt(barX + 1 + filled, y, new string('░', unfilled), empty);
            WriteAt(barX + 1 + width, y, "▌", Dim);

            string valStr = $" {value:F1}{unit}";
            WriteAt(barX + 2 + width, y, valStr, Highlight);
        }

        public static string AsciiLogo => @"
   ██████╗███╗   ███╗███████╗███╗   ██╗██╗   ██╗
  ██╔════╝████╗ ████║██╔════╝████╗  ██║██║   ██║
  ██║     ██╔████╔██║█████╗  ██╔██╗ ██║██║   ██║
  ██║     ██║╚██╔╝██║██╔══╝  ██║╚██╗██║██║   ██║
  ╚██████╗██║ ╚═╝ ██║███████╗██║ ╚████║╚██████╔╝
   ╚═════╝╚═╝     ╚═╝╚══════╝╚═╝  ╚═══╝ ╚═════╝ ";

        public static void DrawLogo(int startY)
        {
            var lines = AsciiLogo.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            ConsoleColor[] gradient = { ConsoleColor.DarkCyan, ConsoleColor.Cyan, ConsoleColor.White, ConsoleColor.Cyan, ConsoleColor.DarkCyan, ConsoleColor.DarkBlue };
            for (int i = 0; i < lines.Length; i++)
            {
                var color = gradient[i % gradient.Length];
                WriteCenter(startY + i, lines[i], color);
            }
        }
    }

    // ──────────────────────── Menu Item Models ────────────────────────

    enum MenuItemType { Toggle, Slider, Action, SubMenu, Label }

    class MenuItem
    {
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public MenuItemType Type { get; set; }
        public bool Enabled { get; set; }

        // Slider fields
        public double SliderValue { get; set; }
        public double SliderMin { get; set; }
        public double SliderMax { get; set; }
        public double SliderStep { get; set; } = 1;
        public string SliderUnit { get; set; } = "";

        // Action / SubMenu
        public Action? OnActivate { get; set; }
        public List<MenuItem>? Children { get; set; }

        // Visual
        public string Icon { get; set; } = "●";
        public ConsoleColor Color { get; set; } = ConsoleColor.Cyan;
    }

    // ──────────────────────── Main Menu Engine ────────────────────────

    class Menu
    {
        private int _selected = 0;
        private bool _running = true;
        private List<MenuItem> _currentItems = null!;
        private Stack<(List<MenuItem> items, int sel, string title)> _navStack = new();
        private string _currentTitle = "MAIN MENU";
        private string _statusMessage = "";
        private ConsoleColor _statusColor = ConsoleColor.Gray;
        private DateTime _statusTime = DateTime.MinValue;
        private string _webhookUrl = "";

        // ─── Build the menu tree ───
        private List<MenuItem> BuildMenu()
        {
            return new List<MenuItem>
            {
                new MenuItem
                {
                    Name = "Audio Settings",
                    Icon = "🔊",
                    Type = MenuItemType.SubMenu,
                    Color = ConsoleColor.Cyan,
                    Description = "Master volume, bass boost & dB controls",
                    Children = new List<MenuItem>
                    {
                        new MenuItem
                        {
                            Name = "Master Volume",
                            Icon = "🔈",
                            Type = MenuItemType.Slider,
                            SliderValue = 75,
                            SliderMin = 0,
                            SliderMax = 100,
                            SliderStep = 5,
                            SliderUnit = " dB",
                            Color = ConsoleColor.Cyan,
                            Description = "Adjust main output level in dB"
                        },
                        new MenuItem
                        {
                            Name = "Bass Boost",
                            Icon = "🎵",
                            Type = MenuItemType.Slider,
                            SliderValue = 0,
                            SliderMin = -12,
                            SliderMax = 12,
                            SliderStep = 0.5,
                            SliderUnit = " dB",
                            Color = ConsoleColor.Magenta,
                            Description = "Low-frequency boost / cut"
                        },
                        new MenuItem
                        {
                            Name = "Treble",
                            Icon = "🎶",
                            Type = MenuItemType.Slider,
                            SliderValue = 0,
                            SliderMin = -12,
                            SliderMax = 12,
                            SliderStep = 0.5,
                            SliderUnit = " dB",
                            Color = ConsoleColor.Yellow,
                            Description = "High-frequency boost / cut"
                        },
                        new MenuItem
                        {
                            Name = "Noise Gate",
                            Icon = "🔇",
                            Type = MenuItemType.Slider,
                            SliderValue = -60,
                            SliderMin = -80,
                            SliderMax = 0,
                            SliderStep = 2,
                            SliderUnit = " dB",
                            Color = ConsoleColor.DarkCyan,
                            Description = "Threshold for noise suppression"
                        },
                        new MenuItem
                        {
                            Name = "Spatial Audio",
                            Icon = "🎧",
                            Type = MenuItemType.Toggle,
                            Enabled = false,
                            Color = ConsoleColor.Green,
                            Description = "Enable 3D spatial audio processing"
                        },
                    }
                },
                new MenuItem
                {
                    Name = "Discord Integration",
                    Icon = "💬",
                    Type = MenuItemType.SubMenu,
                    Color = ConsoleColor.Magenta,
                    Description = "Webhook, rich presence & notifications",
                    Children = new List<MenuItem>
                    {
                        new MenuItem
                        {
                            Name = "Set Webhook URL",
                            Icon = "🔗",
                            Type = MenuItemType.Action,
                            Color = ConsoleColor.Magenta,
                            Description = "Enter your Discord webhook URL",
                            OnActivate = null // set later
                        },
                        new MenuItem
                        {
                            Name = "Send Test Hook",
                            Icon = "🚀",
                            Type = MenuItemType.Action,
                            Color = ConsoleColor.Cyan,
                            Description = "Fire a test payload to your webhook",
                            OnActivate = null
                        },
                        new MenuItem
                        {
                            Name = "Auto-Notify on Toggle",
                            Icon = "🔔",
                            Type = MenuItemType.Toggle,
                            Enabled = false,
                            Color = ConsoleColor.Yellow,
                            Description = "Post to Discord when a feature toggles"
                        },
                        new MenuItem
                        {
                            Name = "Rich Presence Spoof",
                            Icon = "🎮",
                            Type = MenuItemType.Toggle,
                            Enabled = false,
                            Color = ConsoleColor.Green,
                            Description = "Fake your Discord game activity"
                        },
                        new MenuItem
                        {
                            Name = "Nitro Generator (jk)",
                            Icon = "✨",
                            Type = MenuItemType.Action,
                            Color = ConsoleColor.DarkMagenta,
                            Description = "Totally real Nitro codes (it's a joke)",
                            OnActivate = null
                        },
                    }
                },
                new MenuItem
                {
                    Name = "Visual Enhancements",
                    Icon = "👁",
                    Type = MenuItemType.SubMenu,
                    Color = ConsoleColor.Yellow,
                    Description = "ESP, crosshair & visual tweaks",
                    Children = new List<MenuItem>
                    {
                        new MenuItem { Name = "ESP Boxes",       Icon = "▣", Type = MenuItemType.Toggle, Enabled = false, Color = ConsoleColor.Red,    Description = "Draw bounding boxes around targets" },
                        new MenuItem { Name = "Skeleton ESP",    Icon = "☠", Type = MenuItemType.Toggle, Enabled = false, Color = ConsoleColor.Magenta, Description = "Render skeleton wireframes" },
                        new MenuItem { Name = "Health Bars",     Icon = "♥", Type = MenuItemType.Toggle, Enabled = false, Color = ConsoleColor.Green,   Description = "Show floating health bars" },
                        new MenuItem { Name = "Crosshair Color", Icon = "✛", Type = MenuItemType.Slider, SliderValue = 0, SliderMin = 0, SliderMax = 360, SliderStep = 10, SliderUnit = "°", Color = ConsoleColor.Cyan, Description = "Hue rotation for crosshair overlay" },
                        new MenuItem { Name = "FOV Circle",      Icon = "◎", Type = MenuItemType.Slider, SliderValue = 90, SliderMin = 60, SliderMax = 180, SliderStep = 5, SliderUnit = "°", Color = ConsoleColor.Yellow, Description = "Field-of-view circle radius" },
                    }
                },
                new MenuItem
                {
                    Name = "Aim Assist (lol)",
                    Icon = "🎯",
                    Type = MenuItemType.SubMenu,
                    Color = ConsoleColor.Red,
                    Description = "Totally fake aim settings",
                    Children = new List<MenuItem>
                    {
                        new MenuItem { Name = "Enable Aimbot",   Icon = "⊕", Type = MenuItemType.Toggle, Enabled = false, Color = ConsoleColor.Red,     Description = "Toggle the fake aimbot" },
                        new MenuItem { Name = "Smoothing",       Icon = "~", Type = MenuItemType.Slider,  SliderValue = 5, SliderMin = 1, SliderMax = 20, SliderStep = 1, SliderUnit = "x", Color = ConsoleColor.Cyan, Description = "Mouse smoothing factor" },
                        new MenuItem { Name = "FOV",             Icon = "◉", Type = MenuItemType.Slider,  SliderValue = 10, SliderMin = 1, SliderMax = 180, SliderStep = 5, SliderUnit = "°", Color = ConsoleColor.Yellow, Description = "Aim field of view cone" },
                        new MenuItem { Name = "Triggerbot",      Icon = "⚡", Type = MenuItemType.Toggle, Enabled = false, Color = ConsoleColor.Magenta, Description = "Auto-fire when on target" },
                        new MenuItem { Name = "Recoil Control",  Icon = "↕", Type = MenuItemType.Toggle, Enabled = false, Color = ConsoleColor.Green,   Description = "Compensate for weapon recoil" },
                    }
                },
                new MenuItem
                {
                    Name = "Movement Hacks",
                    Icon = "🏃",
                    Type = MenuItemType.SubMenu,
                    Color = ConsoleColor.Green,
                    Description = "Speed, fly, and bunny hop",
                    Children = new List<MenuItem>
                    {
                        new MenuItem { Name = "Speed Multiplier", Icon = "⚡", Type = MenuItemType.Slider, SliderValue = 1, SliderMin = 0.5, SliderMax = 10, SliderStep = 0.5, SliderUnit = "x", Color = ConsoleColor.Green, Description = "Player speed multiplier" },
                        new MenuItem { Name = "Fly Mode",         Icon = "✈", Type = MenuItemType.Toggle, Enabled = false, Color = ConsoleColor.Cyan, Description = "Gravity? Never heard of it" },
                        new MenuItem { Name = "Bunny Hop",        Icon = "🐇", Type = MenuItemType.Toggle, Enabled = false, Color = ConsoleColor.Yellow, Description = "Auto bunny hop on jump" },
                        new MenuItem { Name = "No-Clip",          Icon = "👻", Type = MenuItemType.Toggle, Enabled = false, Color = ConsoleColor.Magenta, Description = "Walk through walls" },
                    }
                },
                new MenuItem
                {
                    Name = "Config",
                    Icon = "⚙",
                    Type = MenuItemType.SubMenu,
                    Color = ConsoleColor.DarkCyan,
                    Description = "Save, load & reset settings",
                    Children = new List<MenuItem>
                    {
                        new MenuItem { Name = "Save Config",  Icon = "💾", Type = MenuItemType.Action, Color = ConsoleColor.Green,  Description = "Save current config to file", OnActivate = null },
                        new MenuItem { Name = "Load Config",  Icon = "📂", Type = MenuItemType.Action, Color = ConsoleColor.Cyan,   Description = "Load config from file", OnActivate = null },
                        new MenuItem { Name = "Reset All",    Icon = "🔄", Type = MenuItemType.Action, Color = ConsoleColor.Red,    Description = "Reset everything to defaults", OnActivate = null },
                        new MenuItem { Name = "Theme",        Icon = "🎨", Type = MenuItemType.Slider, SliderValue = 0, SliderMin = 0, SliderMax = 5, SliderStep = 1, SliderUnit = "", Color = ConsoleColor.Magenta, Description = "Switch colour theme (0-5)" },
                    }
                },
                new MenuItem
                {
                    Name = "Exit",
                    Icon = "✖",
                    Type = MenuItemType.Action,
                    Color = ConsoleColor.DarkGray,
                    Description = "Close this menu",
                    OnActivate = null
                }
            };
        }

        // ─── Wire up actions that need menu context ───
        private void WireActions(List<MenuItem> items)
        {
            foreach (var item in items)
            {
                // Discord section
                if (item.Name == "Set Webhook URL")
                    item.OnActivate = ActionSetWebhook;
                else if (item.Name == "Send Test Hook")
                    item.OnActivate = ActionSendTestHook;
                else if (item.Name == "Nitro Generator (jk)")
                    item.OnActivate = ActionNitroGen;

                // Config section
                else if (item.Name == "Save Config")
                    item.OnActivate = ActionSaveConfig;
                else if (item.Name == "Load Config")
                    item.OnActivate = ActionLoadConfig;
                else if (item.Name == "Reset All")
                    item.OnActivate = ActionResetAll;

                // Exit
                else if (item.Name == "Exit")
                    item.OnActivate = () => _running = false;

                if (item.Children != null)
                    WireActions(item.Children);
            }
        }

        // ─── Run loop ───
        public void Run()
        {
            var root = BuildMenu();
            WireActions(root);
            _currentItems = root;

            // Boot animation
            BootAnimation();

            while (_running)
            {
                DrawFrame();
                HandleInput();
            }

            // Exit animation
            ExitAnimation();
        }

        // ─── Draw full frame ───
        private void DrawFrame()
        {
            Console.Clear();
            int w = Console.WindowWidth;
            int h = Console.WindowHeight;

            // Logo
            Renderer.DrawLogo(1);

            // Subtitle
            Renderer.WriteCenter(8, "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━", Renderer.Dim);
            Renderer.WriteCenter(9, $"[ {_currentTitle} ]", Renderer.Accent);
            Renderer.WriteCenter(10, "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━", Renderer.Dim);

            // Navigation breadcrumb
            if (_navStack.Count > 0)
            {
                string crumb = "◄ BACK: [Backspace/Esc]";
                Renderer.WriteAt(4, 10, crumb, Renderer.Dim);
            }

            // Menu items
            int startY = 12;
            int boxX = 4;
            int boxW = Math.Min(70, w - 8);

            for (int i = 0; i < _currentItems.Count; i++)
            {
                var item = _currentItems[i];
                bool selected = (i == _selected);
                int y = startY + i * 2;

                if (y >= h - 5) break; // don't overflow

                // Selection indicator
                if (selected)
                {
                    Renderer.WriteAt(boxX, y, " ►", Renderer.Accent);
                    Renderer.WriteAt(boxX + 3, y, $" {item.Icon} ", item.Color);
                }
                else
                {
                    Renderer.WriteAt(boxX, y, "  ", Renderer.Dim);
                    Renderer.WriteAt(boxX + 3, y, $" {item.Icon} ", Renderer.Dim);
                }

                int labelX = boxX + 7;
                ConsoleColor nameFg = selected ? Renderer.Highlight : Renderer.Dim;

                switch (item.Type)
                {
                    case MenuItemType.Toggle:
                        string toggleState = item.Enabled ? " ON " : " OFF";
                        ConsoleColor toggleColor = item.Enabled ? Renderer.Success : Renderer.Danger;
                        string toggleBox = item.Enabled ? "[■]" : "[ ]";
                        Renderer.WriteAt(labelX, y, item.Name, nameFg);
                        Renderer.WriteAt(labelX + item.Name.Length + 1, y, toggleBox, toggleColor);
                        Renderer.WriteAt(labelX + item.Name.Length + 5, y, toggleState, toggleColor);
                        break;

                    case MenuItemType.Slider:
                        Renderer.WriteAt(labelX, y, item.Name, nameFg);
                        int sliderX = labelX;
                        int sliderW = Math.Min(25, boxW - 30);
                        Renderer.DrawSlider(sliderX, y + 1, sliderW, item.SliderValue, item.SliderMin, item.SliderMax,
                            selected ? item.Color : Renderer.SliderEmpty,
                            Renderer.SliderEmpty,
                            "   ",
                            item.SliderUnit);
                        break;

                    case MenuItemType.Action:
                        Renderer.WriteAt(labelX, y, item.Name, nameFg);
                        if (selected)
                            Renderer.WriteAt(labelX + item.Name.Length + 1, y, "[Enter]", Renderer.Dim);
                        break;

                    case MenuItemType.SubMenu:
                        Renderer.WriteAt(labelX, y, item.Name, nameFg);
                        Renderer.WriteAt(labelX + item.Name.Length + 1, y, "▸", selected ? Renderer.Accent : Renderer.Dim);
                        break;
                }
            }

            // Description bar
            int descY = h - 4;
            Renderer.WriteAt(0, descY, new string('─', w - 1), Renderer.Dim);
            if (_selected < _currentItems.Count)
            {
                var desc = _currentItems[_selected].Description;
                Renderer.WriteCenter(descY + 1, desc, Renderer.AccentAlt);
            }

            // Status message (timed)
            if ((DateTime.Now - _statusTime).TotalSeconds < 4 && !string.IsNullOrEmpty(_statusMessage))
            {
                Renderer.WriteCenter(descY + 2, _statusMessage, _statusColor);
            }

            // Footer
            Renderer.WriteAt(2, h - 1, " ↑↓ Navigate  │  ←→ Adjust  │  Enter Select  │  Esc Back  │  Q Quit ", Renderer.Dim);
        }

        // ─── Input handler ───
        private void HandleInput()
        {
            var key = Console.ReadKey(true);
            var item = _currentItems.ElementAtOrDefault(_selected);

            switch (key.Key)
            {
                case ConsoleKey.UpArrow:
                case ConsoleKey.W:
                    _selected = (_selected - 1 + _currentItems.Count) % _currentItems.Count;
                    break;

                case ConsoleKey.DownArrow:
                case ConsoleKey.S:
                    _selected = (_selected + 1) % _currentItems.Count;
                    break;

                case ConsoleKey.LeftArrow:
                case ConsoleKey.A:
                    if (item?.Type == MenuItemType.Slider)
                    {
                        item.SliderValue = Math.Max(item.SliderMin, item.SliderValue - item.SliderStep);
                        SetStatus($"{item.Name}: {item.SliderValue:F1}{item.SliderUnit}", Renderer.Accent);
                    }
                    break;

                case ConsoleKey.RightArrow:
                case ConsoleKey.D:
                    if (item?.Type == MenuItemType.Slider)
                    {
                        item.SliderValue = Math.Min(item.SliderMax, item.SliderValue + item.SliderStep);
                        SetStatus($"{item.Name}: {item.SliderValue:F1}{item.SliderUnit}", Renderer.Accent);
                    }
                    break;

                case ConsoleKey.Enter:
                    ActivateItem(item);
                    break;

                case ConsoleKey.Escape:
                case ConsoleKey.Backspace:
                    GoBack();
                    break;

                case ConsoleKey.Q:
                    _running = false;
                    break;
            }
        }

        private void ActivateItem(MenuItem? item)
        {
            if (item == null) return;

            switch (item.Type)
            {
                case MenuItemType.Toggle:
                    item.Enabled = !item.Enabled;
                    string state = item.Enabled ? "ENABLED" : "DISABLED";
                    var col = item.Enabled ? Renderer.Success : Renderer.Danger;
                    SetStatus($"{item.Name} → {state}", col);
                    break;

                case MenuItemType.SubMenu:
                    if (item.Children != null)
                    {
                        _navStack.Push((_currentItems, _selected, _currentTitle));
                        _currentItems = item.Children;
                        _currentTitle = item.Name.ToUpper();
                        _selected = 0;
                    }
                    break;

                case MenuItemType.Action:
                    item.OnActivate?.Invoke();
                    break;

                case MenuItemType.Slider:
                    // Enter on slider resets to midpoint
                    item.SliderValue = (item.SliderMin + item.SliderMax) / 2;
                    SetStatus($"{item.Name} reset to {item.SliderValue:F1}{item.SliderUnit}", Renderer.Warning);
                    break;
            }
        }

        private void GoBack()
        {
            if (_navStack.Count > 0)
            {
                var (items, sel, title) = _navStack.Pop();
                _currentItems = items;
                _selected = sel;
                _currentTitle = title;
            }
        }

        private void SetStatus(string msg, ConsoleColor color)
        {
            _statusMessage = msg;
            _statusColor = color;
            _statusTime = DateTime.Now;
        }

        // ──────────────── Discord Actions ────────────────

        private void ActionSetWebhook()
        {
            Console.Clear();
            Renderer.WriteCenter(5, "╔══════════════════════════════════════════════╗", Renderer.AccentAlt);
            Renderer.WriteCenter(6, "║       DISCORD WEBHOOK CONFIGURATION          ║", Renderer.AccentAlt);
            Renderer.WriteCenter(7, "╚══════════════════════════════════════════════╝", Renderer.AccentAlt);
            Renderer.WriteCenter(9, "Paste your webhook URL below (or type 'cancel'):", Renderer.Highlight);
            Renderer.WriteCenter(11, "▶ ", Renderer.Accent);

            Console.CursorVisible = true;
            Console.SetCursorPosition(10, 13);
            Console.ForegroundColor = ConsoleColor.White;
            string? input = Console.ReadLine();
            Console.CursorVisible = false;

            if (!string.IsNullOrWhiteSpace(input) && input.ToLower() != "cancel")
            {
                _webhookUrl = input.Trim();
                string masked = _webhookUrl.Length > 30
                    ? _webhookUrl[..20] + "..." + _webhookUrl[^8..]
                    : _webhookUrl;
                SetStatus($"Webhook set: {masked}", Renderer.Success);
            }
            else
            {
                SetStatus("Webhook setup cancelled", Renderer.Warning);
            }
        }

        private void ActionSendTestHook()
        {
            if (string.IsNullOrEmpty(_webhookUrl))
            {
                SetStatus("No webhook URL set! Configure it first.", Renderer.Danger);
                return;
            }

            Console.Clear();
            Renderer.WriteCenter(8, "╔══════════════════════════════════════╗", Renderer.Accent);
            Renderer.WriteCenter(9, "║     SENDING TEST WEBHOOK...          ║", Renderer.Accent);
            Renderer.WriteCenter(10, "╚══════════════════════════════════════╝", Renderer.Accent);

            // Fake loading animation
            string[] frames = { "⣾", "⣽", "⣻", "⢿", "⡿", "⣟", "⣯", "⣷" };
            for (int i = 0; i < 16; i++)
            {
                Renderer.WriteCenter(12, $"  {frames[i % frames.Length]}  Connecting...  ", Renderer.Accent);
                Thread.Sleep(120);
            }

            // We don't actually send anything — it's a joke menu!
            Renderer.WriteCenter(12, "  ✓  Webhook fired successfully!  ", Renderer.Success);
            Renderer.WriteCenter(14, "(Just kidding, nothing was actually sent 😄)", Renderer.Dim);
            Renderer.WriteCenter(16, "Press any key to continue...", Renderer.Dim);
            Console.ReadKey(true);
            SetStatus("Test hook \"sent\" successfully", Renderer.Success);
        }

        private void ActionNitroGen()
        {
            Console.Clear();
            Renderer.WriteCenter(5, "╔══════════════════════════════════════════════╗", Renderer.AccentAlt);
            Renderer.WriteCenter(6, "║       ✨ NITRO GENERATOR v69.420 ✨          ║", Renderer.AccentAlt);
            Renderer.WriteCenter(7, "╚══════════════════════════════════════════════╝", Renderer.AccentAlt);

            var rng = new Random();
            string[] chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789abcdefghijklmnopqrstuvwxyz".Select(c => c.ToString()).ToArray();

            for (int i = 0; i < 8; i++)
            {
                string code = "discord.gift/";
                for (int j = 0; j < 16; j++)
                    code += chars[rng.Next(chars.Length)];

                int y = 9 + i;
                Renderer.WriteCenter(y, $"  Checking: {code}", Renderer.Dim);
                Thread.Sleep(300);
                Renderer.WriteCenter(y, $"  {code}  ✗ Invalid", Renderer.Danger);
            }

            Renderer.WriteCenter(19, "╔══════════════════════════════════════════════╗", Renderer.Warning);
            Renderer.WriteCenter(20, "║  Surprise: none of them work. It's a joke!   ║", Renderer.Warning);
            Renderer.WriteCenter(21, "╚══════════════════════════════════════════════╝", Renderer.Warning);
            Renderer.WriteCenter(23, "Press any key to continue...", Renderer.Dim);
            Console.ReadKey(true);
            SetStatus("Nice try — no free Nitro today", Renderer.Warning);
        }

        // ──────────────── Config Actions ────────────────

        private void ActionSaveConfig()
        {
            Console.Clear();
            string[] frames = { "⣾", "⣽", "⣻", "⢿", "⡿", "⣟", "⣯", "⣷" };
            Renderer.WriteCenter(10, "Saving configuration...", Renderer.Accent);
            for (int i = 0; i < 12; i++)
            {
                Renderer.WriteCenter(12, $"  {frames[i % frames.Length]}  ", Renderer.Accent);
                Thread.Sleep(100);
            }
            Renderer.WriteCenter(12, "  ✓  Config saved to config.json  ", Renderer.Success);
            Renderer.WriteCenter(14, "(Not really, but imagine it did)", Renderer.Dim);
            Renderer.WriteCenter(16, "Press any key...", Renderer.Dim);
            Console.ReadKey(true);
            SetStatus("Config saved (fake)", Renderer.Success);
        }

        private void ActionLoadConfig()
        {
            SetStatus("Config loaded (it's all imaginary)", Renderer.Success);
        }

        private void ActionResetAll()
        {
            Console.Clear();
            Renderer.WriteCenter(10, "╔════════════════════════════════╗", Renderer.Danger);
            Renderer.WriteCenter(11, "║   RESET ALL SETTINGS?  [Y/N]  ║", Renderer.Danger);
            Renderer.WriteCenter(12, "╚════════════════════════════════╝", Renderer.Danger);

            var key = Console.ReadKey(true);
            if (key.Key == ConsoleKey.Y)
            {
                // Rebuild menu
                var root = BuildMenu();
                WireActions(root);
                _currentItems = root;
                _navStack.Clear();
                _currentTitle = "MAIN MENU";
                _selected = 0;
                _webhookUrl = "";
                SetStatus("All settings reset to defaults", Renderer.Warning);
            }
            else
            {
                SetStatus("Reset cancelled", Renderer.Dim);
            }
        }

        // ──────────────── Animations ────────────────

        private void BootAnimation()
        {
            Console.Clear();
            string[] lines =
            {
                "Initializing CMenu v4.2.0...",
                "Loading modules.............",
                "Hooking Discord API.........",
                "Calibrating dB meters.......",
                "Bypassing anti-cheat (lol)..",
                "Injecting visuals...........",
                "Ready."
            };

            for (int i = 0; i < lines.Length; i++)
            {
                Console.ForegroundColor = (i == lines.Length - 1) ? ConsoleColor.Green : ConsoleColor.DarkCyan;
                Console.SetCursorPosition(4, 4 + i);

                foreach (char c in lines[i])
                {
                    Console.Write(c);
                    Thread.Sleep(8);
                }
                Thread.Sleep(150);
            }

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.SetCursorPosition(4, 4 + lines.Length + 1);
            Console.Write("Press any key to enter the menu...");
            Console.ResetColor();
            Console.ReadKey(true);
        }

        private void ExitAnimation()
        {
            Console.Clear();
            string[] goodbye =
            {
                "Unhooking...",
                "Cleaning up...",
                "Goodbye! 👋"
            };

            for (int i = 0; i < goodbye.Length; i++)
            {
                Renderer.WriteCenter(10 + i * 2, goodbye[i], i == goodbye.Length - 1 ? ConsoleColor.Cyan : ConsoleColor.DarkGray);
                Thread.Sleep(400);
            }

            Thread.Sleep(800);
            Console.Clear();
            Console.ResetColor();
            Console.CursorVisible = true;
        }
    }
}
