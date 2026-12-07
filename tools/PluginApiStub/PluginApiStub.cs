// Minimal compile-only stub declarations matching Logitech's public LogiPluginApi surface for the
// members AgentPad uses. Lets offline environments check compilation without NuGet or Options+.
// Never shipped: release and CI builds compile against the official LogiPluginApi / PluginApi.dll.
#pragma warning disable CS1591
namespace Loupedeck
{
    using System;
    using System.Collections.Generic;

    [Flags]
    public enum DeviceType : UInt32
    {
        None = 0u,
        LoupedeckOriginalFamily = 255u,
        Loupedeck10 = 1u,
        Loupedeck15 = 2u,
        LoupedeckCtFamily = 65280u,
        Loupedeck20 = 256u,
        Loupedeck30 = 512u,
        Loupedeck40 = 1024u,
        Loupedeck50 = 2048u,
        Loupedeck60 = 4096u,
        LoupedeckExtendedFamily = 16711680u,
        Loupedeck70 = 65536u,
        Loupedeck71 = 131072u,
        Loupedeck72 = 262144u,
        All = 0xFFFFFFFFu,
    }

    [Flags]
    public enum DeviceTypeAliases : UInt32
    {
        LoupedeckPlusFamily = 255u,
        LoupedeckOriginal = 1u,
        LoupedeckPlus = 2u,
        LoupedeckCtFamily = 65280u,
        LoupedeckCt = 256u,
        LoupedeckLive = 512u,
        RazerStreamController = 1024u,
        LoupedeckLiveS = 2048u,
        RazerStreamControllerX = 4096u,
        LogitechCreativeFamily = 16711680u,
        MxCreativeKeypad = 65536u,
        MxCreativeDialpad = 131072u,
        ActionsRing = 262144u,
    }

    public enum PluginDynamicFolderNavigation
    {
        None = 0,
        ButtonArea = 1,
        EncoderArea = 2,
    }

    public enum DeviceButtonEventType
    {
        None = 0,
        Press = 1,
        LongPress = 2,
        RepeatPress = 3,
        Release = 4,
    }

    public abstract class DeviceEvent
    {
        public DeviceEvent(Int64 timeStamp, DeviceType deviceType, String deviceId) { }
    }

    public abstract class DeviceControlEvent : DeviceEvent
    {
        public Int32 ControlId { get; }
        public Int32 ModifierIds { get; }

        public DeviceControlEvent(Int64 timeStamp, DeviceType deviceType, String deviceId, Int32 controlId, Int32 modifierIds)
            : base(timeStamp, deviceType, deviceId)
        {
            this.ControlId = controlId;
            this.ModifierIds = modifierIds;
        }
    }

    public class DeviceButtonEvent2 : DeviceControlEvent
    {
        public DeviceButtonEventType EventType { get; }
        public Int32 PressDuration { get; }

        public DeviceButtonEvent2(
            Int64 timeStamp,
            DeviceType deviceType,
            String deviceId,
            Int32 controlId,
            Int32 modifierIds,
            DeviceButtonEventType eventType,
            Int32 pressDuration)
            : base(timeStamp, deviceType, deviceId, controlId, modifierIds)
        {
            this.EventType = eventType;
            this.PressDuration = pressDuration;
        }
    }

    public class DeviceButtonEvent : DeviceControlEvent
    {
        public Boolean IsPressed { get; }
        public Boolean IsLongPress { get; }
        public Int32 PressDuration { get; }

        public DeviceButtonEvent(DeviceButtonEvent2 deviceButtonEvent2)
            : base(0, DeviceType.None, "", deviceButtonEvent2?.ControlId ?? 0, deviceButtonEvent2?.ModifierIds ?? 0)
        {
            this.IsPressed = deviceButtonEvent2 != null && deviceButtonEvent2.IsButtonPressed();
            this.IsLongPress = deviceButtonEvent2 != null && deviceButtonEvent2.IsLongPress();
            this.PressDuration = deviceButtonEvent2?.PressDuration ?? 0;
        }
    }

    public static class DeviceButtonEventExtensions
    {
        public static Boolean IsPress(this DeviceButtonEventType deviceEventType) => deviceEventType == DeviceButtonEventType.Press;
        public static Boolean IsLongPress(this DeviceButtonEventType deviceEventType) => deviceEventType == DeviceButtonEventType.LongPress;
        public static Boolean IsRepeatPress(this DeviceButtonEventType deviceEventType) => deviceEventType == DeviceButtonEventType.RepeatPress;
        public static Boolean IsRelease(this DeviceButtonEventType deviceEventType) => deviceEventType == DeviceButtonEventType.Release;
        public static Boolean IsButtonPressed(this DeviceButtonEventType deviceEventType)
            => deviceEventType == DeviceButtonEventType.Press
            || deviceEventType == DeviceButtonEventType.LongPress
            || deviceEventType == DeviceButtonEventType.RepeatPress;
        public static Boolean DidButtonStateChange(this DeviceButtonEventType deviceEventType)
            => deviceEventType == DeviceButtonEventType.Press
            || deviceEventType == DeviceButtonEventType.Release;

        public static Boolean IsValid(this DeviceButtonEvent2 deviceEvent) => deviceEvent != null && deviceEvent.EventType != DeviceButtonEventType.None;
        public static Boolean IsPress(this DeviceButtonEvent2 deviceEvent) => deviceEvent != null && deviceEvent.EventType.IsPress();
        public static Boolean IsLongPress(this DeviceButtonEvent2 deviceEvent) => deviceEvent != null && deviceEvent.EventType.IsLongPress();
        public static Boolean IsRepeatPress(this DeviceButtonEvent2 deviceEvent) => deviceEvent != null && deviceEvent.EventType.IsRepeatPress();
        public static Boolean IsRelease(this DeviceButtonEvent2 deviceEvent) => deviceEvent != null && deviceEvent.EventType.IsRelease();
        public static Boolean IsButtonPressed(this DeviceButtonEvent2 deviceEvent) => deviceEvent != null && deviceEvent.EventType.IsButtonPressed();
        public static Boolean DidButtonStateChange(this DeviceButtonEvent2 deviceEvent) => deviceEvent != null && deviceEvent.EventType.DidButtonStateChange();
    }

    public class PluginLogFile
    {
        public void Info(String text) { }
        public void Warning(String text) { }
        public void Error(Exception ex, String text) { }
    }

    public class PluginInfo
    {
        public String Name { get; set; }
        public String OriginalName { get; set; }
        public String DisplayName { get; set; }
        public String Description { get; set; }
        public String Author { get; set; }
        public String Copyright { get; set; }
        public String Version { get; set; }
        public String Homepage { get; set; }
        public BitmapImage Icon16x16 { get; set; }
        public BitmapImage Icon32x32 { get; set; }
        public BitmapImage Icon48x48 { get; set; }
        public BitmapImage Icon256x256 { get; set; }
        public BitmapImage Icon => this.Icon256x256;
        public UInt32 BackgroundColor { get; set; }
        public UInt32 ForegroundColor { get; set; }
        public UInt32 TextColor { get; set; }
    }

    public abstract class Plugin
    {
        public virtual Boolean UsesApplicationApiOnly => false;
        public virtual Boolean HasNoApplication => false;
        public PluginInfo Info { get; } = new PluginInfo();
        public PluginLogFile Log { get; } = new PluginLogFile();
        public virtual void Load() { }
        public virtual void Unload() { }
        public void OnActionImageChanged(String actionName, String actionParameter, Boolean affectsAllParameters) { }
        protected void OnActionImageChanged(String actionName, String actionParameter) { }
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

    public abstract class PluginDynamicFolder
    {
        public const String DynamicFolderNamePrefix = "DynamicFolder#";
        public const String DynamicFolderCommandNamePrefix = "DynamicFolderCommand#";
        public const String DynamicFolderAdjustmentNamePrefix = "DynamicFolderAdjustment#";

        public static String NavigateUpActionName { get; } = "__DynamicFolderGoUp__";
        public static String NavigateLeftActionName { get; } = "__DynamicFolderGoLeft__";
        public static String NavigateRightActionName { get; } = "__DynamicFolderGoRight__";

        protected PluginLogFile Log => this.Plugin?.Log;
        public Plugin Plugin { get; internal set; }
        public String Name { get; }
        public String CommandName { get; protected set; }
        public String AdjustmentName { get; protected set; }
        public String DisplayName { get; protected set; } = "";
        public String Description { get; protected set; } = "";
        public String GroupName { get; protected set; } = "";
        public PluginDynamicFolderNavigation Navigation { get; protected set; }
        public DeviceType SupportedDevices { get; protected set; }
        public DeviceType UnsupportedDevices { get; protected set; }
        public IEnumerable<String> SupportedModes { get; private set; }

        public PluginDynamicFolder()
        {
            var fullName = this.GetType().FullName;
            this.Name = DynamicFolderNamePrefix + fullName;
            this.CommandName = DynamicFolderCommandNamePrefix + fullName;
            this.AdjustmentName = DynamicFolderAdjustmentNamePrefix + fullName;
        }

        public virtual Boolean Load() => true;
        public virtual Boolean Unload() => true;
        public virtual Boolean Activate() => true;
        public virtual Boolean Deactivate() => true;

        protected void SetSupportedModes(IEnumerable<String> supportedModes) => this.SupportedModes = supportedModes;

        public virtual String GetButtonDisplayName(PluginImageSize imageSize) => this.DisplayName;
        public virtual BitmapImage GetButtonImage(PluginImageSize imageSize) => null;
        public virtual PluginDynamicFolderNavigation GetNavigationArea(DeviceType _) => PluginDynamicFolderNavigation.None;

        [Obsolete]
        public virtual IEnumerable<String> GetButtonPressActionNames() => null;
        public virtual IEnumerable<String> GetButtonPressActionNames(DeviceType deviceType) => null;
        public virtual IEnumerable<String> GetEncoderRotateActionNames() => null;
        public virtual IEnumerable<String> GetEncoderRotateActionNames(DeviceType deviceType) => null;
        public virtual IEnumerable<String> GetEncoderPressActionNames() => null;
        public virtual IEnumerable<String> GetEncoderPressActionNames(DeviceType deviceType) => null;
        public virtual IEnumerable<String> GetWheelToolNames() => null;
        public virtual IEnumerable<String> GetWheelToolNames(DeviceType deviceType) => null;

        public virtual String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) => null;
        public virtual BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize) => null;
        public virtual String GetAdjustmentDisplayName(String actionParameter, PluginImageSize imageSize) => null;
        public virtual BitmapImage GetAdjustmentImage(String actionParameter, PluginImageSize imageSize) => null;
        public virtual String GetAdjustmentValue(String actionParameter) => null;

        public virtual void RunCommand(String actionParameter) { }
        public virtual void ApplyAdjustment(String actionParameter, Int32 diff) { }
        public virtual Boolean ProcessButtonEvent(String actionParameter, DeviceButtonEvent buttonEvent) => false;
        public virtual Boolean ProcessButtonEvent2(String actionParameter, DeviceButtonEvent2 buttonEvent) => false;

        protected void ButtonActionNamesChanged() { }
        protected void EncoderActionNamesChanged() { }
        protected void CommandImageChanged(String actionParameter) { }
        protected void AdjustmentImageChanged(String actionParameter) { }
        protected void AdjustmentValueChanged(String actionParameter) { }
        protected void ExecuteGenericAction(String actionName, String actionParameter, Int32 diff) { }
        protected void Close() { }
        protected String CreateCommandName(String actionParameter)
        {
            if (this.Plugin == null)
            {
                throw new NullReferenceException("CreateCommandName requires Plugin initialization (call in Load, not ctor).");
            }

            return String.IsNullOrEmpty(actionParameter) ? null : $"{this.CommandName}___{actionParameter}";
        }
        protected String CreateAdjustmentName(String actionParameter)
            => String.IsNullOrEmpty(actionParameter) ? null : $"{this.AdjustmentName}:{actionParameter}";
    }
}
