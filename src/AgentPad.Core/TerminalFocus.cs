namespace AgentPad.Core
{
    using System;
    using System.Diagnostics;

    /// <summary>
    /// Brings the terminal tab that owns a tty to the front (Terminal.app and iTerm2 expose each
    /// tab's tty to AppleScript). The tty travels as an osascript argument, never spliced into the
    /// script, so a hostile value can't inject AppleScript.
    /// </summary>
    public static class TerminalFocus
    {
        internal const String Script = @"
on run argv
  set targetTty to item 1 of argv
  if application ""iTerm2"" is running then
    tell application ""iTerm2""
      repeat with w in windows
        repeat with t in tabs of w
          repeat with s in sessions of t
            if (tty of s as text) is targetTty then
              select w
              tell t to select
              tell s to select
              activate
              return ""iTerm2""
            end if
          end repeat
        end repeat
      end repeat
    end tell
  end if
  if application ""Terminal"" is running then
    tell application ""Terminal""
      repeat with w in windows
        repeat with t in tabs of w
          if (tty of t as text) is targetTty then
            set selected of t to true
            set index of w to 1
            activate
            return ""Terminal""
          end if
        end repeat
      end repeat
    end tell
  end if
  return """"
end run";

        /// <summary>Returns the app that was focused ("iTerm2" / "Terminal"), or "" if no tab owns the tty.</summary>
        public static String Focus(String tty)
        {
            if (!IsValidTty(tty) || !OperatingSystem.IsMacOS())
            {
                return "";
            }

            try
            {
                var psi = new ProcessStartInfo("/usr/bin/osascript")
                {
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };
                psi.ArgumentList.Add("-");
                psi.ArgumentList.Add(tty);
                using var p = Process.Start(psi);
                p.StandardInput.Write(Script);
                p.StandardInput.Close();
                var output = p.StandardOutput.ReadToEndAsync();
                if (!p.WaitForExit(4000))
                {
                    p.Kill();
                    return "";
                }

                return output.Result.Trim();
            }
            catch (Exception)
            {
                return "";
            }
        }

        public static Boolean IsValidTty(String tty) =>
            !String.IsNullOrEmpty(tty)
            && System.Text.RegularExpressions.Regex.IsMatch(tty, @"^/dev/ttys?[0-9a-z]{1,6}$");
    }
}
