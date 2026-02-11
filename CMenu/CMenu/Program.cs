using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CMenu
{
    // ─────────────────────────────────────────────────────────────────
    //  CMenu  –  A super-clean C# console menu
    //  Features:
    //    • Arrow-key navigation with highlight bar
    //    • dB volume slider  (Left / Right arrows)
    //    • Discord webhook sender (joke feature)
    //    • Smooth colour theme
    // ─────────────────────────────────────────────────────────────────

    class Program
    {
        // ── state ──
        static int selectedIndex = 0;
        static int volumeDb = 50;                     // 0..100 mapped to dB display
        static string webhookUrl = "";
        static string webhookMessage = "";
        static bool running = true;

        static readonly string[] menuItems = new[]
        {
            "  Volume Slider (dB)  ",
            "  Discord Webhook     ",
            "  Settings            ",
            "  About               ",
            "  Exit                "
        };

        // ── colours ──
        static readonly ConsoleColor accentColor   = ConsoleColor.Cyan;
        static readonly ConsoleColor dimColor      = ConsoleColor.DarkGray;
        static readonly ConsoleColor highlightBg   = ConsoleColor.Cyan;
        static readonly ConsoleColor highlightFg   = ConsoleColor.Black;
        static readonly ConsoleColor borderColor   = ConsoleColor.DarkCyan;
        static readonly ConsoleColor headerColor   = ConsoleColor.Magenta;
        static readonly ConsoleColor sliderFill    = ConsoleColor.Green;
        static readonly ConsoleColor sliderEmpty   = ConsoleColor.DarkGray;

        // ── entry ──
        static void Main(string[] args)
        {
            Console.Title = "CMenu // v1.0";
            Console.CursorVisible = false;
            Console.OutputEncoding = Encoding.UTF8;

            try { Console.SetWindowSize(Math.Max(Console.WindowWidth, 70), Math.Max(Console.WindowHeight, 30)); } catch { }

            while (running)
            {
                DrawMenu();
                HandleInput();
            }

            Console.ResetColor();
            Console.Clear();
            Console.CursorVisible = true;
            WriteCenter("Thanks for using CMenu. Goodbye!", ConsoleColor.Cyan);
            Console.WriteLine();
        }

        // ═══════════════════════════════════════════════════════════════
        //  DRAWING
        // ═══════════════════════════════════════════════════════════════

        static void DrawMenu()
        {
            Console.Clear();
            int w = Math.Max(Console.WindowWidth, 70);

            // header art
            DrawHeader(w);

            // subtitle
            WriteCenter("[ Use  ↑ ↓  to navigate  |  ENTER to select  |  ESC to quit ]", dimColor);
            Console.WriteLine();

            // box
            DrawBoxTop(42, w);
            for (int i = 0; i < menuItems.Length; i++)
            {
                DrawMenuItem(i, 42, w);
            }
            DrawBoxBottom(42, w);

            Console.WriteLine();

            // volume bar always visible
            DrawVolumeBar(w);

            // footer
            Console.WriteLine();
            WriteCenter("CMenu v1.0  //  built with <3 in C#", dimColor);
        }

        static void DrawHeader(int width)
        {
            string[] art = new[]
            {
                @"   ██████╗███╗   ███╗███████╗███╗   ██╗██╗   ██╗",
                @"  ██╔════╝████╗ ████║██╔════╝████╗  ██║██║   ██║",
                @"  ██║     ██╔████╔██║█████╗  ██╔██╗ ██║██║   ██║",
                @"  ██║     ██║╚██╔╝██║██╔══╝  ██║╚██╗██║██║   ██║",
                @"  ╚██████╗██║ ╚═╝ ██║███████╗██║ ╚████║╚██████╔╝",
                @"   ╚═════╝╚═╝     ╚═╝╚══════╝╚═╝  ╚═══╝ ╚═════╝ ",
            };

            Console.WriteLine();
            foreach (var line in art)
            {
                WriteCenter(line, headerColor);
            }
            Console.WriteLine();
            WriteCenter("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━", borderColor);
            Console.WriteLine();
        }

        static void DrawBoxTop(int boxWidth, int totalWidth)
        {
            int pad = (totalWidth - boxWidth) / 2;
            if (pad < 0) pad = 0;
            Console.ForegroundColor = borderColor;
            Console.Write(new string(' ', pad));
            Console.Write("╔");
            Console.Write(new string('═', boxWidth));
            Console.WriteLine("╗");
            Console.ResetColor();
        }

        static void DrawBoxBottom(int boxWidth, int totalWidth)
        {
            int pad = (totalWidth - boxWidth) / 2;
            if (pad < 0) pad = 0;
            Console.ForegroundColor = borderColor;
            Console.Write(new string(' ', pad));
            Console.Write("╚");
            Console.Write(new string('═', boxWidth));
            Console.WriteLine("╝");
            Console.ResetColor();
        }

        static void DrawMenuItem(int index, int boxWidth, int totalWidth)
        {
            int pad = (totalWidth - boxWidth) / 2;
            if (pad < 0) pad = 0;

            string label = menuItems[index];
            // pad label to fill the box
            string padded = label.PadRight(boxWidth);

            Console.ForegroundColor = borderColor;
            Console.Write(new string(' ', pad));
            Console.Write("║");

            if (index == selectedIndex)
            {
                Console.BackgroundColor = highlightBg;
                Console.ForegroundColor = highlightFg;
                Console.Write($"  ▸ {padded.Substring(2)}");
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.White;
                Console.Write($"    {padded.Substring(2)}");
            }

            Console.ResetColor();
            Console.ForegroundColor = borderColor;
            Console.WriteLine("║");
            Console.ResetColor();
        }

        static void DrawVolumeBar(int totalWidth)
        {
            // Convert 0-100 to a dB-like display: -60 dB .. 0 dB
            double dbValue = -60.0 + (volumeDb / 100.0) * 60.0;
            string dbText = dbValue >= 0 ? $" {dbValue:F1} dB" : $"{dbValue:F1} dB";

            int barWidth = 30;
            int filled = (int)Math.Round(volumeDb / 100.0 * barWidth);

            string bar = "";
            for (int i = 0; i < barWidth; i++)
            {
                bar += i < filled ? "█" : "░";
            }

            string line = $"  VOL  [{bar}]  {dbText}  ({volumeDb}%)";

            int pad = (totalWidth - line.Length) / 2;
            if (pad < 0) pad = 0;

            Console.Write(new string(' ', pad));
            Console.ForegroundColor = dimColor;
            Console.Write("  VOL  [");

            for (int i = 0; i < barWidth; i++)
            {
                Console.ForegroundColor = i < filled ? sliderFill : sliderEmpty;
                Console.Write(i < filled ? "█" : "░");
            }

            Console.ForegroundColor = dimColor;
            Console.Write("]  ");

            // colour the dB value
            if (volumeDb > 80)
                Console.ForegroundColor = ConsoleColor.Red;
            else if (volumeDb > 50)
                Console.ForegroundColor = ConsoleColor.Yellow;
            else
                Console.ForegroundColor = ConsoleColor.Green;

            Console.Write(dbText);

            Console.ForegroundColor = dimColor;
            Console.WriteLine($"  ({volumeDb}%)");
            Console.ResetColor();

            WriteCenter("  ← / →  to adjust volume  ", dimColor);
        }

        // ═══════════════════════════════════════════════════════════════
        //  INPUT
        // ═══════════════════════════════════════════════════════════════

        static void HandleInput()
        {
            var key = Console.ReadKey(true);

            switch (key.Key)
            {
                case ConsoleKey.UpArrow:
                    selectedIndex = (selectedIndex - 1 + menuItems.Length) % menuItems.Length;
                    break;

                case ConsoleKey.DownArrow:
                    selectedIndex = (selectedIndex + 1) % menuItems.Length;
                    break;

                case ConsoleKey.LeftArrow:
                    volumeDb = Math.Max(0, volumeDb - 2);
                    break;

                case ConsoleKey.RightArrow:
                    volumeDb = Math.Min(100, volumeDb + 2);
                    break;

                case ConsoleKey.Enter:
                    ExecuteSelected();
                    break;

                case ConsoleKey.Escape:
                    running = false;
                    break;
            }
        }

        static void ExecuteSelected()
        {
            switch (selectedIndex)
            {
                case 0: ShowVolumeSliderPanel();   break;
                case 1: ShowDiscordWebhookPanel(); break;
                case 2: ShowSettingsPanel();        break;
                case 3: ShowAboutPanel();           break;
                case 4: running = false;            break;
            }
        }

        // ═══════════════════════════════════════════════════════════════
        //  PANELS
        // ═══════════════════════════════════════════════════════════════

        // ── Volume Slider ──
        static void ShowVolumeSliderPanel()
        {
            bool inSlider = true;
            while (inSlider)
            {
                Console.Clear();
                int w = Math.Max(Console.WindowWidth, 70);
                Console.WriteLine();
                WriteCenter("╔══════════════════════════════════════════╗", borderColor);
                WriteCenter("║         VOLUME  SLIDER  (dB)            ║", accentColor);
                WriteCenter("╚══════════════════════════════════════════╝", borderColor);
                Console.WriteLine();
                Console.WriteLine();

                DrawBigVolumeBar(w);

                Console.WriteLine();
                Console.WriteLine();
                WriteCenter("←  Decrease   |   →  Increase   |   ESC  Back", dimColor);
                Console.WriteLine();

                // mini VU meter animation
                DrawVuMeter(w);

                var key = Console.ReadKey(true);
                switch (key.Key)
                {
                    case ConsoleKey.LeftArrow:  volumeDb = Math.Max(0, volumeDb - 1); break;
                    case ConsoleKey.RightArrow: volumeDb = Math.Min(100, volumeDb + 1); break;
                    case ConsoleKey.Escape:     inSlider = false; break;
                }
            }
        }

        static void DrawBigVolumeBar(int totalWidth)
        {
            double dbValue = -60.0 + (volumeDb / 100.0) * 60.0;
            string dbText = dbValue >= 0 ? $" {dbValue:F1} dB" : $"{dbValue:F1} dB";

            int barWidth = 40;
            int filled = (int)Math.Round(volumeDb / 100.0 * barWidth);

            int pad = (totalWidth - barWidth - 20) / 2;
            if (pad < 0) pad = 0;

            // top label
            WriteCenter($"┌{'─'.Repeat(barWidth + 2)}┐", borderColor);

            Console.Write(new string(' ', pad));
            Console.ForegroundColor = borderColor;
            Console.Write("│ ");

            for (int i = 0; i < barWidth; i++)
            {
                double pct = (double)i / barWidth * 100;
                if (i < filled)
                {
                    if (pct > 80) Console.ForegroundColor = ConsoleColor.Red;
                    else if (pct > 60) Console.ForegroundColor = ConsoleColor.Yellow;
                    else Console.ForegroundColor = ConsoleColor.Green;
                    Console.Write("█");
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Console.Write("░");
                }
            }

            Console.ForegroundColor = borderColor;
            Console.WriteLine(" │");

            WriteCenter($"└{'─'.Repeat(barWidth + 2)}┘", borderColor);

            Console.WriteLine();

            // big dB display
            if (volumeDb > 80) Console.ForegroundColor = ConsoleColor.Red;
            else if (volumeDb > 50) Console.ForegroundColor = ConsoleColor.Yellow;
            else Console.ForegroundColor = ConsoleColor.Green;

            WriteCenter($"  ♪  {dbText}  ♪  ", Console.ForegroundColor);
            WriteCenter($"     {volumeDb}%     ", Console.ForegroundColor);

            Console.ResetColor();
        }

        static void DrawVuMeter(int totalWidth)
        {
            // Fake VU meter bars
            Console.WriteLine();
            WriteCenter("  ── VU Meter ──", dimColor);
            Console.WriteLine();

            Random rng = new Random();
            string[] chLabels = { " L ", " R " };

            foreach (var ch in chLabels)
            {
                int level = Math.Min(30, Math.Max(0, (int)(volumeDb * 0.3) + rng.Next(-3, 4)));
                int pad = (totalWidth - 40) / 2;
                if (pad < 0) pad = 0;

                Console.Write(new string(' ', pad));
                Console.ForegroundColor = accentColor;
                Console.Write(ch);
                Console.Write(" ");

                for (int i = 0; i < 30; i++)
                {
                    if (i < level)
                    {
                        double pct = (double)i / 30 * 100;
                        if (pct > 80) Console.ForegroundColor = ConsoleColor.Red;
                        else if (pct > 60) Console.ForegroundColor = ConsoleColor.Yellow;
                        else Console.ForegroundColor = ConsoleColor.Green;
                        Console.Write("▮");
                    }
                    else
                    {
                        Console.ForegroundColor = ConsoleColor.DarkGray;
                        Console.Write("▯");
                    }
                }
                Console.WriteLine();
            }
            Console.ResetColor();
        }

        // ── Discord Webhook ──
        static void ShowDiscordWebhookPanel()
        {
            Console.Clear();
            Console.CursorVisible = true;
            int w = Math.Max(Console.WindowWidth, 70);
            Console.WriteLine();
            WriteCenter("╔══════════════════════════════════════════╗", borderColor);
            WriteCenter("║      DISCORD  WEBHOOK  SENDER  (lol)    ║", ConsoleColor.Blue);
            WriteCenter("╚══════════════════════════════════════════╝", borderColor);
            Console.WriteLine();
            Console.WriteLine();

            string[] discordArt = new[]
            {
                @"        ██████╗ ██╗███████╗ ██████╗ ",
                @"        ██╔══██╗██║██╔════╝██╔════╝ ",
                @"        ██║  ██║██║███████╗██║      ",
                @"        ██║  ██║██║╚════██║██║      ",
                @"        ██████╔╝██║███████║╚██████╗ ",
                @"        ╚═════╝ ╚═╝╚══════╝ ╚═════╝ ",
            };

            foreach (var line in discordArt)
                WriteCenter(line, ConsoleColor.Blue);

            Console.WriteLine();
            Console.WriteLine();

            // webhook URL
            WriteCenter("  Enter Webhook URL (or leave blank to skip):", ConsoleColor.White);
            Console.WriteLine();
            Console.ForegroundColor = accentColor;
            Console.Write("    ▸ URL: ");
            Console.ForegroundColor = ConsoleColor.White;
            webhookUrl = Console.ReadLine()?.Trim() ?? "";

            if (string.IsNullOrEmpty(webhookUrl))
            {
                Console.WriteLine();
                WriteCenter("  No URL provided. Heading back...", ConsoleColor.Yellow);
                Thread.Sleep(1200);
                Console.CursorVisible = false;
                return;
            }

            Console.WriteLine();
            Console.ForegroundColor = accentColor;
            Console.Write("    ▸ Message: ");
            Console.ForegroundColor = ConsoleColor.White;
            webhookMessage = Console.ReadLine()?.Trim() ?? "Hello from CMenu!";

            if (string.IsNullOrEmpty(webhookMessage))
                webhookMessage = "Hello from CMenu!";

            Console.WriteLine();
            WriteCenter("  Sending...", ConsoleColor.Yellow);

            bool success = SendDiscordWebhookAsync(webhookUrl, webhookMessage).GetAwaiter().GetResult();

            Console.WriteLine();
            if (success)
            {
                WriteCenter("  ✓  Message sent successfully!", ConsoleColor.Green);
            }
            else
            {
                WriteCenter("  ✗  Failed to send (check your URL, nerd)", ConsoleColor.Red);
            }

            Console.WriteLine();
            WriteCenter("  Press any key to go back...", dimColor);
            Console.ReadKey(true);
            Console.CursorVisible = false;
        }

        static async Task<bool> SendDiscordWebhookAsync(string url, string message)
        {
            try
            {
                using var client = new HttpClient();
                client.Timeout = TimeSpan.FromSeconds(10);

                // Discord webhook JSON payload
                string json = $"{{\"content\":\"{EscapeJson(message)}\",\"username\":\"CMenu Bot\",\"avatar_url\":\"https://i.imgur.com/4M34hi2.png\"}}";

                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = await client.PostAsync(url, content);

                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        static string EscapeJson(string s)
        {
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r");
        }

        // ── Settings ──
        static void ShowSettingsPanel()
        {
            string[] themes = { "Cyan (Default)", "Red Hacker", "Green Matrix", "Purple Vibe" };
            int themeIdx = 0;

            bool inSettings = true;
            while (inSettings)
            {
                Console.Clear();
                int w = Math.Max(Console.WindowWidth, 70);
                Console.WriteLine();
                WriteCenter("╔══════════════════════════════════════════╗", borderColor);
                WriteCenter("║            S E T T I N G S              ║", accentColor);
                WriteCenter("╚══════════════════════════════════════════╝", borderColor);
                Console.WriteLine();
                Console.WriteLine();

                for (int i = 0; i < themes.Length; i++)
                {
                    if (i == themeIdx)
                    {
                        WriteCenter($"  ▸  {themes[i]}  ◂", ConsoleColor.White);
                    }
                    else
                    {
                        WriteCenter($"     {themes[i]}    ", dimColor);
                    }
                }

                Console.WriteLine();
                Console.WriteLine();
                WriteCenter("↑ / ↓  Select Theme   |   ENTER  Apply   |   ESC  Back", dimColor);

                var key = Console.ReadKey(true);
                switch (key.Key)
                {
                    case ConsoleKey.UpArrow:
                        themeIdx = (themeIdx - 1 + themes.Length) % themes.Length;
                        break;
                    case ConsoleKey.DownArrow:
                        themeIdx = (themeIdx + 1) % themes.Length;
                        break;
                    case ConsoleKey.Enter:
                        ApplyTheme(themeIdx);
                        WriteCenter("  Theme applied!", ConsoleColor.Green);
                        Thread.Sleep(800);
                        break;
                    case ConsoleKey.Escape:
                        inSettings = false;
                        break;
                }
            }
        }

        static void ApplyTheme(int idx)
        {
            // This is mostly cosmetic – we just log it
            // In a real app you'd swap the colour palette
            switch (idx)
            {
                case 0: Console.Title = "CMenu // Cyan";   break;
                case 1: Console.Title = "CMenu // Red";    break;
                case 2: Console.Title = "CMenu // Matrix"; break;
                case 3: Console.Title = "CMenu // Purple"; break;
            }
        }

        // ── About ──
        static void ShowAboutPanel()
        {
            Console.Clear();
            int w = Math.Max(Console.WindowWidth, 70);
            Console.WriteLine();
            WriteCenter("╔══════════════════════════════════════════╗", borderColor);
            WriteCenter("║              A B O U T                  ║", accentColor);
            WriteCenter("╚══════════════════════════════════════════╝", borderColor);
            Console.WriteLine();
            Console.WriteLine();
            WriteCenter("CMenu v1.0", ConsoleColor.White);
            WriteCenter("A super clean C# console menu", ConsoleColor.White);
            Console.WriteLine();
            WriteCenter("Features:", accentColor);
            WriteCenter("  • dB Volume Slider with VU meter", ConsoleColor.Gray);
            WriteCenter("  • Discord Webhook Sender (it's a joke lol)", ConsoleColor.Gray);
            WriteCenter("  • Theme Settings", ConsoleColor.Gray);
            WriteCenter("  • Arrow-key Navigation", ConsoleColor.Gray);
            Console.WriteLine();
            WriteCenter("Built with C# / .NET 8", ConsoleColor.DarkGray);
            WriteCenter("Made for fun – don't actually spam webhooks pls", ConsoleColor.DarkGray);
            Console.WriteLine();
            Console.WriteLine();
            WriteCenter("Press any key to go back...", dimColor);
            Console.ReadKey(true);
        }

        // ═══════════════════════════════════════════════════════════════
        //  HELPERS
        // ═══════════════════════════════════════════════════════════════

        static void WriteCenter(string text, ConsoleColor color)
        {
            int w = Math.Max(Console.WindowWidth, 70);
            int pad = (w - text.Length) / 2;
            if (pad < 0) pad = 0;
            Console.ForegroundColor = color;
            Console.Write(new string(' ', pad));
            Console.WriteLine(text);
            Console.ResetColor();
        }
    }

    // Extension helper
    static class CharExtensions
    {
        public static string Repeat(this char c, int count)
        {
            return new string(c, count);
        }
    }
}
