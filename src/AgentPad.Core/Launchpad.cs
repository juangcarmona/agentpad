namespace AgentPad.Core
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;

    public enum LauncherKind
    {
        TerminalCli,
        TerminalShell,
        MacApp,
    }

    /// <summary>One tile on the idle-state Launchpad (and in the "Agent launchers" action group).</summary>
    public sealed record LauncherSpec(
        String Id,
        String Title,
        String Subtitle,
        String Icon,
        Rgba Accent,
        LauncherKind Kind,
        String Target,
        Boolean PassCwd = false);

    /// <summary>
    /// Built-in launcher catalog, custom vector icons, and safe macOS process/terminal launching.
    /// Shown across the 9 keys whenever no agents are active on the pad.
    /// </summary>
    public static class Launchpad
    {
        public static readonly String[] DefaultIds =
        {
            "claude", "agy", "codex",
            "copilot", "gemini", "cursor",
            "vscode", "iterm", "terminal",
        };

        private static readonly Dictionary<String, LauncherSpec> BuiltIns = new(StringComparer.OrdinalIgnoreCase)
        {
            ["claude"] = new("claude", "Claude", "agent", "claude", Rgba.Hex("#D97757"), LauncherKind.TerminalCli,
                "if command -v claude >/dev/null 2>&1; then claude; else echo 'Claude Code not found in PATH'; fi"),

            ["agy"] = new("agy", "Antigravity", "agent", "agy", Rgba.Hex("#A57CF0"), LauncherKind.TerminalCli,
                "if command -v agy >/dev/null 2>&1; then agy; else echo 'Antigravity CLI (agy) not found in PATH'; fi"),

            ["antigravity"] = new("agy", "Antigravity", "agent", "agy", Rgba.Hex("#A57CF0"), LauncherKind.TerminalCli,
                "if command -v agy >/dev/null 2>&1; then agy; else echo 'Antigravity CLI (agy) not found in PATH'; fi"),

            ["codex"] = new("codex", "Codex", "agent", "codex", Rgba.Hex("#10A37F"), LauncherKind.TerminalCli,
                "if command -v codex >/dev/null 2>&1; then codex; else echo 'Codex CLI not found in PATH'; fi"),

            ["copilot"] = new("copilot", "Copilot", "agent", "copilot", Rgba.Hex("#58A6FF"), LauncherKind.TerminalCli,
                "if command -v copilot >/dev/null 2>&1; then copilot; elif command -v gh >/dev/null 2>&1; then gh copilot; else echo 'Install GitHub Copilot CLI: brew install copilot'; fi"),

            ["gemini"] = new("gemini", "Gemini", "agent", "gemini", Rgba.Hex("#4C8DF6"), LauncherKind.TerminalCli,
                "if command -v gemini >/dev/null 2>&1; then gemini; else echo 'Gemini CLI not found in PATH'; fi"),

            ["aider"] = new("aider", "Aider", "agent", "aider", Rgba.Hex("#14B8A6"), LauncherKind.TerminalCli,
                "if command -v aider >/dev/null 2>&1; then aider; else echo 'Aider not found in PATH'; fi"),

            ["cursor"] = new("cursor", "Cursor", "editor", "cursor", Rgba.Hex("#38BDF8"), LauncherKind.MacApp, "Cursor", PassCwd: true),
            ["vscode"] = new("vscode", "VS Code", "editor", "vscode", Rgba.Hex("#2496ED"), LauncherKind.MacApp, "Visual Studio Code", PassCwd: true),
            ["zed"] = new("zed", "Zed", "editor", "zed", Rgba.Hex("#F59E0B"), LauncherKind.MacApp, "Zed", PassCwd: true),
            ["windsurf"] = new("windsurf", "Windsurf", "editor", "windsurf", Rgba.Hex("#06B6D4"), LauncherKind.MacApp, "Windsurf", PassCwd: true),

            ["iterm"] = new("iterm", "iTerm2", "terminal", "iterm", Rgba.Hex("#2DD4BF"), LauncherKind.TerminalShell, "iTerm2"),
            ["wt"] = new("wt", "Win Term", "terminal", "iterm", Rgba.Hex("#2DD4BF"), LauncherKind.TerminalShell, "WindowsTerminal"),
            ["ghostty"] = new("ghostty", "Ghostty", "terminal", "ghostty", Rgba.Hex("#818CF8"), LauncherKind.MacApp, "Ghostty"),
            ["warp"] = new("warp", "Warp", "terminal", "warp", Rgba.Hex("#EC4899"), LauncherKind.MacApp, "Warp"),
            ["terminal"] = new("terminal", "Terminal", "shell", "terminal", Rgba.Hex("#34D399"), LauncherKind.TerminalShell, "Terminal"),
            ["pwsh"] = new("pwsh", "PowerShell", "shell", "terminal", Rgba.Hex("#34D399"), LauncherKind.TerminalShell, "PowerShell"),
        };

        public static IReadOnlyList<LauncherSpec> Resolve(IReadOnlyList<String> configuredIds = null, Func<String, Boolean> appExists = null, Boolean? isWindows = null)
        {
            var win = isWindows ?? OperatingSystem.IsWindows();
            appExists ??= DefaultAppExists;
            var ids = configuredIds != null && configuredIds.Count > 0 ? configuredIds : DefaultIds;
            var result = new List<LauncherSpec>(Board.Keys);

            foreach (var raw in ids.Take(Board.Keys))
            {
                var id = (raw ?? "").Trim();
                if (String.IsNullOrEmpty(id))
                {
                    continue;
                }

                if (configuredIds == null)
                {
                    if (win)
                    {
                        if (id.Equals("iterm", StringComparison.OrdinalIgnoreCase))
                        {
                            id = "wt";
                        }
                        else if (id.Equals("terminal", StringComparison.OrdinalIgnoreCase))
                        {
                            id = "pwsh";
                        }
                    }
                    else if (id.Equals("iterm", StringComparison.OrdinalIgnoreCase) && !appExists("iTerm"))
                    {
                        if (appExists("Ghostty"))
                        {
                            id = "ghostty";
                        }
                        else if (appExists("Warp"))
                        {
                            id = "warp";
                        }
                    }
                }

                if (BuiltIns.TryGetValue(id, out var spec))
                {
                    result.Add(spec);
                }
                else
                {
                    // Treat an unknown string as a custom CLI tool name in PATH.
                    var title = Char.ToUpperInvariant(id[0]) + (id.Length > 1 ? id.Substring(1) : "");
                    result.Add(new LauncherSpec(id, title, "launch", id, Rgba.Hex("#888780"),
                        LauncherKind.TerminalCli, ShellQuote(id)));
                }
            }

            return result;
        }

        public static LauncherSpec GetById(String id) =>
            !String.IsNullOrEmpty(id) && BuiltIns.TryGetValue(id, out var spec) ? spec : BuiltIns["claude"];

        public static IReadOnlyList<LauncherSpec> AllBuiltIns => new[]
        {
            BuiltIns["claude"], BuiltIns["agy"], BuiltIns["codex"],
            BuiltIns["copilot"], BuiltIns["gemini"], BuiltIns["aider"],
            BuiltIns["cursor"], BuiltIns["vscode"], BuiltIns["zed"],
            BuiltIns["iterm"], BuiltIns["wt"], BuiltIns["ghostty"], BuiltIns["warp"], BuiltIns["terminal"], BuiltIns["pwsh"],
        };

        private static Boolean DefaultAppExists(String appBaseName)
        {
            if (!OperatingSystem.IsMacOS())
            {
                return false;
            }

            var bundle = appBaseName.EndsWith(".app", StringComparison.OrdinalIgnoreCase) ? appBaseName : appBaseName + ".app";
            var homeApps = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Applications", bundle);
            return Directory.Exists(Path.Combine("/Applications", bundle)) || Directory.Exists(homeApps);
        }

        // ── Launching ───────────────────────────────────────────────────────────

        internal const String TerminalLaunchScript = @"
on run argv
  set shellCmd to item 1 of argv
  set preferredTerm to item 2 of argv
  if preferredTerm is ""iTerm2"" or (preferredTerm is ""auto"" and application ""iTerm2"" is running) then
    try
      tell application ""iTerm2""
        activate
        if (count of windows) = 0 then
          create window with default profile
          if shellCmd is not """" then
            tell current session of current window to write text shellCmd
          end if
        else
          tell current window
            create tab with default profile
            if shellCmd is not """" then
              tell current session to write text shellCmd
            end if
          end tell
        end if
        return ""iTerm2""
      end tell
    end try
  end if
  tell application ""Terminal""
    activate
    do script shellCmd
    return ""Terminal""
  end tell
end run";

        /// <summary>Builds the safe POSIX shell command run inside a new terminal tab.</summary>
        public static String BuildShellCommand(LauncherSpec spec, String cwd)
        {
            var resolvedCwd = ExpandHome(cwd);
            var cdPrefix = !String.IsNullOrWhiteSpace(resolvedCwd) ? "cd " + ShellQuote(resolvedCwd) : "";

            if (spec.Kind == LauncherKind.TerminalShell)
            {
                return cdPrefix;
            }

            return String.IsNullOrEmpty(cdPrefix) ? spec.Target : cdPrefix + " && " + spec.Target;
        }

        public static String ShellQuote(String s) => "'" + (s ?? "").Replace("'", "'\\''") + "'";

        private static String ExpandHome(String path)
        {
            if (String.IsNullOrWhiteSpace(path))
            {
                return "";
            }

            path = path.Trim();
            if (path == "~")
            {
                return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            }

            if (path.StartsWith("~/", StringComparison.Ordinal))
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), path.Substring(2));
            }

            return path;
        }

        public static Boolean Launch(LauncherSpec spec, String cwd = null)
        {
            if (spec == null)
            {
                return false;
            }

            if (OperatingSystem.IsMacOS())
            {
                return LaunchMac(spec, cwd);
            }

            if (OperatingSystem.IsWindows())
            {
                return LaunchWindows(spec, cwd);
            }

            return false;
        }

        private static Boolean LaunchMac(LauncherSpec spec, String cwd)
        {
            try
            {
                if (spec.Kind == LauncherKind.MacApp)
                {
                    var psi = new ProcessStartInfo("/usr/bin/open")
                    {
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                    };
                    psi.ArgumentList.Add("-a");
                    psi.ArgumentList.Add(spec.Target);
                    var dir = ExpandHome(cwd);
                    if (spec.PassCwd && !String.IsNullOrWhiteSpace(dir) && Directory.Exists(dir))
                    {
                        psi.ArgumentList.Add(dir);
                    }

                    using var p = Process.Start(psi);
                    p?.WaitForExit(3000);
                    return p != null && p.ExitCode == 0;
                }
                else
                {
                    var cmd = BuildShellCommand(spec, cwd);
                    var preferred = spec.Kind == LauncherKind.TerminalShell ? spec.Target : "auto";
                    if (preferred == "iTerm2" && !DefaultAppExists("iTerm"))
                    {
                        preferred = "Terminal";
                    }

                    var psi = new ProcessStartInfo("/usr/bin/osascript")
                    {
                        RedirectStandardInput = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                    };
                    psi.ArgumentList.Add("-");
                    psi.ArgumentList.Add(cmd);
                    psi.ArgumentList.Add(preferred);
                    using var p = Process.Start(psi);
                    p.StandardInput.Write(TerminalLaunchScript);
                    p.StandardInput.Close();
                    if (!p.WaitForExit(4000))
                    {
                        p.Kill();
                        return false;
                    }

                    return p.ExitCode == 0;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static String BuildPowerShellCommand(LauncherSpec spec, String cwd)
        {
            var dir = ExpandHome(cwd);
            var cdPart = !String.IsNullOrWhiteSpace(dir) ? $"Set-Location -LiteralPath '{dir.Replace("'", "''")}'; " : "";
            if (spec.Kind == LauncherKind.TerminalShell)
            {
                return cdPart;
            }

            var tool = spec.Id.ToLowerInvariant();
            if (tool == "copilot")
            {
                return cdPart + "if (Get-Command copilot -ErrorAction SilentlyContinue) { copilot } elseif (Get-Command gh -ErrorAction SilentlyContinue) { gh copilot } else { Write-Host 'Install GitHub Copilot CLI: winget install GitHub.Copilot' }";
            }

            if (BuiltIns.ContainsKey(tool))
            {
                return cdPart + $"if (Get-Command '{tool}' -ErrorAction SilentlyContinue) {{ & '{tool}' }} else {{ Write-Host '{tool} not found in PATH' }}";
            }

            return cdPart + $"& '{spec.Id.Replace("'", "''")}'";
        }

        private static Boolean LaunchWindows(LauncherSpec spec, String cwd)
        {
            try
            {
                var dir = ExpandHome(cwd);
                if (spec.Kind == LauncherKind.MacApp)
                {
                    var exe = FindWindowsApp(spec.Id);
                    if (String.IsNullOrEmpty(exe))
                    {
                        return false;
                    }

                    var psi = new ProcessStartInfo(exe) { UseShellExecute = true };
                    if (spec.PassCwd && !String.IsNullOrWhiteSpace(dir) && Directory.Exists(dir))
                    {
                        psi.ArgumentList.Add(dir);
                    }

                    Process.Start(psi);
                    return true;
                }

                var psExe = FindOnPathWindows("pwsh.exe") ?? "powershell.exe";
                var wtExe = FindOnPathWindows("wt.exe");
                var psCmd = BuildPowerShellCommand(spec, cwd);

                if (wtExe != null && spec.Target != "PowerShell")
                {
                    var psi = new ProcessStartInfo(wtExe) { UseShellExecute = false };
                    psi.ArgumentList.Add("-w");
                    psi.ArgumentList.Add("0");
                    psi.ArgumentList.Add("nt");
                    if (!String.IsNullOrWhiteSpace(dir) && Directory.Exists(dir))
                    {
                        psi.ArgumentList.Add("-d");
                        psi.ArgumentList.Add(dir);
                    }

                    if (spec.Kind != LauncherKind.TerminalShell)
                    {
                        psi.ArgumentList.Add(psExe);
                        psi.ArgumentList.Add("-NoLogo");
                        psi.ArgumentList.Add("-NoExit");
                        psi.ArgumentList.Add("-Command");
                        psi.ArgumentList.Add(psCmd);
                    }

                    Process.Start(psi);
                    return true;
                }
                else
                {
                    var psi = new ProcessStartInfo(psExe) { UseShellExecute = true };
                    psi.ArgumentList.Add("-NoLogo");
                    psi.ArgumentList.Add("-NoExit");
                    if (!String.IsNullOrWhiteSpace(psCmd))
                    {
                        psi.ArgumentList.Add("-Command");
                        psi.ArgumentList.Add(psCmd);
                    }

                    Process.Start(psi);
                    return true;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static String FindOnPathWindows(String exeName)
        {
            var localApps = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WindowsApps", exeName);
            if (File.Exists(localApps))
            {
                return localApps;
            }

            var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (var part in pathEnv.Split(Path.PathSeparator))
            {
                if (!String.IsNullOrWhiteSpace(part))
                {
                    var full = Path.Combine(part.Trim(), exeName);
                    if (File.Exists(full))
                    {
                        return full;
                    }
                }
            }

            return null;
        }

        private static String FindWindowsApp(String id)
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var prog = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            var candidates = id.ToLowerInvariant() switch
            {
                "cursor" => new[] { FindOnPathWindows("cursor.cmd"), Path.Combine(local, "Programs", "cursor", "Cursor.exe") },
                "vscode" => new[] { FindOnPathWindows("code.cmd"), Path.Combine(local, "Programs", "Microsoft VS Code", "Code.exe"), Path.Combine(prog, "Microsoft VS Code", "Code.exe") },
                "windsurf" => new[] { FindOnPathWindows("windsurf.cmd"), Path.Combine(local, "Programs", "Windsurf", "Windsurf.exe") },
                "zed" => new[] { FindOnPathWindows("zed.exe"), Path.Combine(local, "Programs", "Zed", "Zed.exe") },
                "warp" => new[] { FindOnPathWindows("warp.exe"), Path.Combine(local, "Programs", "Warp", "warp.exe") },
                _ => new[] { FindOnPathWindows(id + ".exe"), FindOnPathWindows(id + ".cmd") },
            };
            return candidates.FirstOrDefault(p => !String.IsNullOrEmpty(p) && File.Exists(p));
        }

        // ── Vector Icons (116-unit key space, scaled by s) ──────────────────────

        public static void DrawTile(Canvas c, List<TextOp> texts, LauncherSpec spec, Double s)
        {
            Double W = c.Width, H = c.Height;
            var accent = spec.Accent;

            // Subtle tinted key frame + glowing squircle badge.
            c.FillRoundRect(2 * s, 2 * s, W - (4 * s), H - (4 * s), 10 * s, accent.WithAlpha(0.05));
            c.StrokeRoundRect(2 * s, 2 * s, W - (4 * s), H - (4 * s), 10 * s, 1.8 * s, accent.WithAlpha(0.45));

            Double cx = 58 * s, cy = 37 * s;
            c.FillRoundRect(36 * s, 15 * s, 44 * s, 44 * s, 12 * s, Rgba.Hex("#15161A"));
            c.FillRoundRect(37 * s, 16 * s, 42 * s, 42 * s, 11 * s, accent.WithAlpha(0.14));
            c.StrokeRoundRect(36 * s, 15 * s, 44 * s, 44 * s, 12 * s, 1.5 * s, accent.WithAlpha(0.75));

            DrawIcon(c, texts, spec.Icon, spec.Title, cx, cy, s, accent);

            var boxW = (Int32)(W - (10 * s));
            var titleFont = Math.Max(9, (Int32)Math.Round(13 * s));
            var subFont = Math.Max(8, (Int32)Math.Round(10 * s));
            texts.Add(new TextOp(KeyFace.Fit(spec.Title, boxW, titleFont), (Int32)(5 * s), (Int32)(65 * s), boxW, (Int32)(18 * s), Theme.Title, titleFont));
            texts.Add(new TextOp(KeyFace.Fit(spec.Subtitle, boxW, subFont), (Int32)(5 * s), (Int32)(84 * s), boxW, (Int32)(14 * s), accent.WithAlpha(0.9), subFont));
            c.FillRoundRect(46 * s, 104 * s, 24 * s, 2.6 * s, 1.3 * s, accent.WithAlpha(0.65));
        }

        public static void DrawIcon(Canvas c, List<TextOp> texts, String icon, String title, Double cx, Double cy, Double s, Rgba accent)
        {
            var white = Rgba.Hex("#F5F7FA");
            switch ((icon ?? "").ToLowerInvariant())
            {
                case "claude":
                {
                    // Warm 10-ray sunburst spark.
                    for (var i = 0; i < 10; i++)
                    {
                        var a = (i * Math.PI * 2 / 10) - 0.25;
                        var len = (i % 2 == 0 ? 12.8 : 9.4) * s;
                        c.Line(cx + (Math.Cos(a) * 2.4 * s), cy + (Math.Sin(a) * 2.4 * s),
                               cx + (Math.Cos(a) * len), cy + (Math.Sin(a) * len), 2.3 * s, accent);
                    }

                    c.FillCircle(cx, cy, 3.4 * s, Rgba.Hex("#FFD8C7"));
                    break;
                }

                case "agy":
                case "antigravity":
                {
                    // Levitating delta wing + glowing antigravity hover ring.
                    c.FillEllipse(cx, cy + (9.8 * s), 10.5 * s, 2.5 * s, accent.WithAlpha(0.42));
                    c.FillEllipse(cx, cy + (9.8 * s), 6.2 * s, 1.2 * s, Rgba.Hex("#0B0B0C"));
                    c.Line(cx, cy - (11.8 * s), cx - (9.8 * s), cy + (5.8 * s), 2.8 * s, white);
                    c.Line(cx, cy - (11.8 * s), cx + (9.8 * s), cy + (5.8 * s), 2.8 * s, white);
                    c.Line(cx - (5.5 * s), cy + (0.2 * s), cx + (5.5 * s), cy + (0.2 * s), 2.3 * s, accent);
                    Whimsy.Star(c, cx, cy - (4.5 * s), 3.4 * s, accent);
                    break;
                }

                case "codex":
                {
                    // Hexagonal prism with crisp ">_" code prompt inside.
                    var hex = new List<(Double, Double)>();
                    for (var i = 0; i <= 6; i++)
                    {
                        var a = (i * Math.PI / 3) - (Math.PI / 2);
                        hex.Add((cx + (Math.Cos(a) * 13.0 * s), cy + (Math.Sin(a) * 13.0 * s)));
                    }

                    c.Polyline(hex, 2.1 * s, accent);
                    c.Polyline(new List<(Double, Double)>
                    {
                        (cx - (5.8 * s), cy - (3.6 * s)),
                        (cx - (1.0 * s), cy),
                        (cx - (5.8 * s), cy + (3.6 * s)),
                    }, 2.1 * s, white);
                    c.Line(cx + (1.2 * s), cy + (3.6 * s), cx + (6.2 * s), cy + (3.6 * s), 2.1 * s, white);
                    break;
                }

                case "copilot":
                {
                    // Pilot helmet dome + flight goggles with two glowing cyan lenses.
                    c.FillEllipse(cx, cy - (3.5 * s), 11.5 * s, 8.5 * s, accent.WithAlpha(0.35));
                    c.StrokeCircle(cx, cy - (2.5 * s), 11.0 * s, 1.8 * s, white.WithAlpha(0.85));
                    c.FillRoundRect(cx - (15.0 * s), cy - (2.5 * s), 3.2 * s, 7.5 * s, 1.5 * s, accent);
                    c.FillRoundRect(cx + (11.8 * s), cy - (2.5 * s), 3.2 * s, 7.5 * s, 1.5 * s, accent);
                    c.FillRoundRect(cx - (12.5 * s), cy - (4.2 * s), 25.0 * s, 12.2 * s, 5.2 * s, Rgba.Hex("#0E131F"));
                    c.StrokeRoundRect(cx - (12.5 * s), cy - (4.2 * s), 25.0 * s, 12.2 * s, 5.2 * s, 1.8 * s, accent);
                    c.FillRoundRect(cx - (8.8 * s), cy - (1.4 * s), 6.2 * s, 6.8 * s, 2.6 * s, Rgba.Hex("#79C0FF"));
                    c.FillRoundRect(cx + (2.6 * s), cy - (1.4 * s), 6.2 * s, 6.8 * s, 2.6 * s, Rgba.Hex("#79C0FF"));
                    break;
                }

                case "gemini":
                {
                    // Twin 4-point Gemini stars.
                    Whimsy.Star(c, cx - (2.2 * s), cy + (1.8 * s), 12.8 * s, accent);
                    Whimsy.Star(c, cx - (2.2 * s), cy + (1.8 * s), 6.2 * s, Rgba.Hex("#B5D2FF"));
                    Whimsy.Star(c, cx + (9.6 * s), cy - (8.6 * s), 5.4 * s, Rgba.Hex("#C4B5FD"));
                    break;
                }

                case "cursor":
                {
                    // Isometric 3D cube with bright cursor pointer facet.
                    var r = 13.0 * s;
                    var pts = new (Double x, Double y)[6];
                    for (var i = 0; i < 6; i++)
                    {
                        var a = (i * Math.PI / 3) - (Math.PI / 2);
                        pts[i] = (cx + (Math.Cos(a) * r), cy + (Math.Sin(a) * r));
                    }

                    c.FillPolygon(new List<(Double, Double)> { pts[0], pts[1], (cx, cy), pts[5] }, accent.WithAlpha(0.42));
                    c.FillPolygon(new List<(Double, Double)> { pts[5], (cx, cy), pts[3], pts[4] }, accent.WithAlpha(0.22));
                    var closed = new List<(Double, Double)> { pts[0], pts[1], pts[2], pts[3], pts[4], pts[5], pts[0] };
                    c.Polyline(closed, 1.8 * s, white.WithAlpha(0.85));
                    c.FillPolygon(new List<(Double, Double)>
                    {
                        (cx - (4.5 * s), cy - (5.5 * s)),
                        (cx + (8.0 * s), cy - (0.5 * s)),
                        (cx + (1.2 * s), cy + (1.8 * s)),
                        (cx - (1.2 * s), cy + (8.2 * s)),
                    }, white);
                    break;
                }

                case "vscode":
                {
                    // Folded code-ribbon glyph.
                    var rx = cx + (8.5 * s);
                    var lx = cx - (10.5 * s);
                    c.Line(rx, cy - (10.5 * s), rx, cy + (10.5 * s), 3.4 * s, accent);
                    c.Line(rx, cy - (10.5 * s), lx, cy + (5.2 * s), 2.8 * s, Rgba.Hex("#58B4FF"));
                    c.Line(rx, cy + (10.5 * s), lx, cy - (5.2 * s), 2.8 * s, accent);
                    c.Line(lx, cy - (5.2 * s), lx + (3.2 * s), cy, 2.4 * s, white.WithAlpha(0.85));
                    c.Line(lx, cy + (5.2 * s), lx + (3.2 * s), cy, 2.4 * s, white.WithAlpha(0.85));
                    break;
                }

                case "iterm":
                {
                    // Split-pane terminal window with header dots and block cursor.
                    c.FillRoundRect(cx - (13.5 * s), cy - (10.5 * s), 27 * s, 21 * s, 3.8 * s, Rgba.Hex("#0B1414"));
                    c.StrokeRoundRect(cx - (13.5 * s), cy - (10.5 * s), 27 * s, 21 * s, 3.8 * s, 1.8 * s, accent);
                    c.Line(cx - (12.5 * s), cy - (5.2 * s), cx + (12.5 * s), cy - (5.2 * s), 1.3 * s, accent.WithAlpha(0.55));
                    c.FillCircle(cx - (9.5 * s), cy - (7.8 * s), 1.3 * s, Rgba.Hex("#F87171"));
                    c.FillCircle(cx - (5.8 * s), cy - (7.8 * s), 1.3 * s, Rgba.Hex("#FBBF24"));
                    c.Line(cx + (2.0 * s), cy - (4.5 * s), cx + (2.0 * s), cy + (9.5 * s), 1.3 * s, accent.WithAlpha(0.45));
                    c.Polyline(new List<(Double, Double)>
                    {
                        (cx - (9.2 * s), cy - (0.8 * s)),
                        (cx - (5.4 * s), cy + (2.2 * s)),
                        (cx - (9.2 * s), cy + (5.2 * s)),
                    }, 1.9 * s, accent);
                    c.FillRoundRect(cx - (3.5 * s), cy + (0.2 * s), 3.4 * s, 5.2 * s, 0.8 * s, white);
                    break;
                }

                case "ghostty":
                {
                    // Cute pixel-smooth ghost with dark eyes.
                    c.FillCircle(cx, cy - (2.8 * s), 9.8 * s, accent);
                    c.FillRoundRect(cx - (9.8 * s), cy - (2.8 * s), 19.6 * s, 11.5 * s, 2 * s, accent);
                    for (var i = -1; i <= 1; i++)
                    {
                        c.FillCircle(cx + (i * 6.2 * s), cy + (8.8 * s), 3.4 * s, accent);
                    }

                    c.FillCircle(cx - (3.4 * s), cy - (3.0 * s), 1.9 * s, Rgba.Hex("#0E1018"));
                    c.FillCircle(cx + (3.4 * s), cy - (3.0 * s), 1.9 * s, Rgba.Hex("#0E1018"));
                    break;
                }

                case "warp":
                {
                    // Lightning bolt inside terminal card.
                    c.FillPolygon(new List<(Double, Double)>
                    {
                        (cx + (2.5 * s), cy - (12.0 * s)),
                        (cx - (8.5 * s), cy + (1.2 * s)),
                        (cx - (0.8 * s), cy + (1.2 * s)),
                        (cx - (2.8 * s), cy + (12.0 * s)),
                        (cx + (8.5 * s), cy - (1.2 * s)),
                        (cx + (0.8 * s), cy - (1.2 * s)),
                    }, accent);
                    break;
                }

                case "terminal":
                {
                    // Classic macOS Terminal ">_" prompt screen.
                    c.FillRoundRect(cx - (13.5 * s), cy - (10.5 * s), 27 * s, 21 * s, 3.8 * s, Rgba.Hex("#0D1114"));
                    c.StrokeRoundRect(cx - (13.5 * s), cy - (10.5 * s), 27 * s, 21 * s, 3.8 * s, 1.8 * s, accent.WithAlpha(0.85));
                    c.Polyline(new List<(Double, Double)>
                    {
                        (cx - (8.5 * s), cy - (4.2 * s)),
                        (cx - (2.2 * s), cy + (0.4 * s)),
                        (cx - (8.5 * s), cy + (5.0 * s)),
                    }, 2.4 * s, white);
                    c.Line(cx + (0.8 * s), cy + (5.0 * s), cx + (8.2 * s), cy + (5.0 * s), 2.4 * s, accent);
                    break;
                }

                default:
                {
                    var letter = String.IsNullOrEmpty(title) ? ">" : title.Substring(0, 1).ToUpperInvariant();
                    var font = Math.Max(12, (Int32)Math.Round(20 * s));
                    texts.Add(new TextOp(letter, (Int32)(cx - (16 * s)), (Int32)(cy - (13 * s)), (Int32)(32 * s), (Int32)(26 * s), white, font));
                    break;
                }
            }
        }
    }
}
