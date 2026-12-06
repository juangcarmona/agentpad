namespace AgentPad.Core
{
    using System;
    using System.Runtime.InteropServices;

    /// <summary>
    /// Queries seconds since the last user keyboard, mouse, or trackpad input using zero-allocation
    /// OS APIs (CoreGraphics on macOS, User32 on Windows). Returns 0 on unsupported/headless platforms.
    /// </summary>
    public static class SystemIdle
    {
        private const Int32 HidSystemState = 1; // kCGEventSourceStateHIDSystemState
        private const UInt32 AnyInputEvent = 0xFFFFFFFFu; // kCGAnyInputEventType

        public static Double GetIdleSeconds()
        {
            try
            {
                if (OperatingSystem.IsMacOS())
                {
                    var secs = CGEventSourceSecondsSinceLastEventType(HidSystemState, AnyInputEvent);
                    return Double.IsNaN(secs) || Double.IsInfinity(secs) || secs < 0 ? 0 : secs;
                }

                if (OperatingSystem.IsWindows())
                {
                    var info = new LASTINPUTINFO { cbSize = (UInt32)Marshal.SizeOf<LASTINPUTINFO>() };
                    if (GetLastInputInfo(ref info))
                    {
                        var elapsedMs = unchecked(GetTickCount() - info.dwTime);
                        return elapsedMs / 1000.0;
                    }
                }
            }
            catch (Exception)
            {
            }

            return 0;
        }

        [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")]
        private static extern Double CGEventSourceSecondsSinceLastEventType(Int32 stateID, UInt32 eventType);

        [StructLayout(LayoutKind.Sequential)]
        private struct LASTINPUTINFO
        {
            public UInt32 cbSize;
            public UInt32 dwTime;
        }

        [DllImport("user32.dll")]
        private static extern Boolean GetLastInputInfo(ref LASTINPUTINFO plii);

        [DllImport("kernel32.dll")]
        private static extern UInt32 GetTickCount();
    }
}
