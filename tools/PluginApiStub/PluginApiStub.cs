// Minimal compile-only stub declarations matching Logitech's public LogiPluginApi surface for the
// members AgentPad uses. Lets offline environments check compilation without NuGet or Options+.
// Never shipped: release and CI builds compile against the official LogiPluginApi / PluginApi.dll.
#pragma warning disable CS1591
namespace Loupedeck
{
    using System;

    public class PluginLogFile
    {
        public void Info(String text) { }
        public void Warning(String text) { }
        public void Error(Exception ex, String text) { }
    }

    public abstract class Plugin
    {
        public virtual Boolean UsesApplicationApiOnly => false;
        public virtual Boolean HasNoApplication => false;
        public PluginLogFile Log { get; } = new PluginLogFile();
        public virtual void Load() { }
        public virtual void Unload() { }
    }

    public enum ClientApplicationStatus { Unknown, Installed, NotInstalled }

    public abstract class ClientApplication
    {
        protected virtual String GetProcessName() => "";
        protected virtual String GetBundleName() => "";
        public virtual ClientApplicationStatus GetApplicationStatus() => ClientApplicationStatus.Unknown;
    }

    public enum PluginImageSize { None, Width60, Width80, Width90, Width116 }

    public static class PluginImageSizeExtensions
    {
        public static Int32 GetButtonWidth(this PluginImageSize s) => 116;
        public static Int32 GetButtonHeight(this PluginImageSize s) => 116;
    }

    public struct BitmapColor
    {
        public BitmapColor(Int32 r, Int32 g, Int32 b) { }
        public static BitmapColor Black => default;
        public static BitmapColor White => default;
    }

    public class BitmapImage
    {
        public static BitmapImage FromArray(Byte[] data) => new BitmapImage();
    }

    public class BitmapBuilder : IDisposable
    {
        public BitmapBuilder(Int32 width, Int32 height) { }
        public void Clear(BitmapColor color) { }
        public void DrawImage(BitmapImage image, Int32 x, Int32 y, Int32 width, Int32 height) { }
        public void DrawText(String text, Int32 x, Int32 y, Int32 width, Int32 height, BitmapColor color, Int32 fontSize = 12) { }
        public BitmapImage ToImage() => new BitmapImage();
        public void Dispose() { }
    }

    public abstract class PluginDynamicCommand
    {
        protected PluginDynamicCommand() { }
        protected PluginDynamicCommand(String displayName, String description, String groupName) { }
        protected void SetWidget(Boolean isWidget) { }
        protected void AddParameter(String name, String displayName, String groupName) { }
        protected void ActionImageChanged(String actionParameter) { }
        protected void ActionImageChanged() { }
        protected void AdjustmentValueChanged(String actionParameter) { }
        protected void AdjustmentValueChanged() { }
        protected virtual void RunCommand(String actionParameter) { }
        protected virtual String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) => "";
        protected virtual BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize) => null;
    }

    public abstract class PluginDynamicAdjustment : PluginDynamicCommand
    {
        protected PluginDynamicAdjustment(Boolean hasReset) { }
        protected PluginDynamicAdjustment(String displayName, String description, String groupName, Boolean hasReset) { }
        protected virtual void ApplyAdjustment(String actionParameter, Int32 diff) { }
        protected virtual String GetAdjustmentValue(String actionParameter) => "";
        protected virtual BitmapImage GetAdjustmentImage(String actionParameter, PluginImageSize imageSize) => null;
    }
}
