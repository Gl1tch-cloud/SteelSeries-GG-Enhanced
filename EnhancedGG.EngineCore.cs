using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.IO;
using System.Text.Json.Serialization;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace EnhancedGG.Engine
{
    #region Results
    public class EngineResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string ErrorCode { get; set; } = string.Empty;

        public static EngineResult Ok(string message = "Success") => new EngineResult { Success = true, Message = message };

        public static EngineResult Fail(string message, string errorCode = "ENGINE_ERROR") => new EngineResult
        {
            Success = false,
            Message = message,
            ErrorCode = errorCode
        };
    }

    public class EngineResult<T> : EngineResult
    {
        public T Value { get; set; } = default!;

        public static EngineResult<T> Ok(T value, string message = "Success") => new EngineResult<T>
        {
            Success = true,
            Message = message,
            Value = value
        };

        public new static EngineResult<T> Fail(string message, string errorCode = "ENGINE_ERROR") => new EngineResult<T>
        {
            Success = false,
            Message = message,
            ErrorCode = errorCode,
            Value = default!
        };
    }
    #endregion

    #region Device Model
    [Flags]
    public enum EngineCapability
    {
        None = 0,
        Lighting = 1 << 0,
        OledDisplay = 1 << 1,
        Macros = 1 << 2,
        Dpi = 1 << 3,
        ButtonBindings = 1 << 4,
        AnalogInput = 1 << 5,
        DynamicActuation = 1 << 6,
        BatteryTelemetry = 1 << 7,
        FirmwareUpdate = 1 << 8,
        Sidetone = 1 << 9,
        OnboardProfiles = 1 << 10,
        GameSenseEvents = 1 << 11,
        PerformanceTelemetry = 1 << 12
    }

    public enum DeviceType
    {
        Unknown = 0,
        Keyboard = 1,
        Mouse = 2,
        Headset = 3,
        Mousepad = 4,
        GameController = 5,
        Monitor = 6,
        Dock = 7,
        PortableCharger = 8,
        Dac = 9,
        ThirdParty = 10,
        OtherPeripheral = 11
    }

    public enum ConnectionType
    {
        Unknown = 0,
        Usb = 1,
        Bluetooth = 2,
        Wireless24Ghz = 3,
        WiFi = 4,
        Proprietary = 5,
        Network = 6,
        Virtual = 7
    }

    public enum BatteryStatus
    {
        Unknown = 0,
        Discharging = 1,
        Charging = 2,
        ChargingSlowly = 3,
        Full = 4,
        Low = 5,
        Critical = 6,
        NotAvailable = 7
    }

    public class BatteryInfo
    {
        [JsonPropertyName("hasBattery")] public bool HasBattery { get; set; }
        [JsonPropertyName("percentage")] public int Percentage { get; set; } = -1;
        [JsonPropertyName("status")] public BatteryStatus Status { get; set; } = BatteryStatus.Unknown;
        [JsonPropertyName("lastUpdatedUtc")] public DateTime? LastUpdatedUtc { get; set; }

        [JsonIgnore] public bool IsAvailable => HasBattery && Percentage >= 0;
    }

    public class FirmwareInfo
    {
        [JsonPropertyName("currentVersion")] public string CurrentVersion { get; set; } = string.Empty;
        [JsonPropertyName("updateAvailable")] public bool UpdateAvailable { get; set; }
        [JsonPropertyName("latestVersion")] public string LatestVersion { get; set; } = string.Empty;
        [JsonPropertyName("releaseNotes")] public string ReleaseNotes { get; set; } = string.Empty;
    }

    public class DevicePerformanceMetrics
    {
        [JsonPropertyName("signalStrength")] public int SignalStrength { get; set; } = -1;
        [JsonPropertyName("latencyMs")] public int LatencyMs { get; set; } = -1;
        [JsonPropertyName("pollingRateHz")] public int PollingRateHz { get; set; }
        [JsonPropertyName("lastUpdatedUtc")] public DateTime LastUpdatedUtc { get; set; } = DateTime.UtcNow;
    }

    public class LightingZone
    {
        [JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
        [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
        [JsonPropertyName("index")] public int Index { get; set; }
        [JsonPropertyName("width")] public int Width { get; set; } = 1;
        [JsonPropertyName("height")] public int Height { get; set; } = 1;
        [JsonPropertyName("supportsBitmap")] public bool SupportsBitmap { get; set; }
    }

    public class DeviceCapabilities
    {
        [JsonPropertyName("flags")] public EngineCapability Flags { get; set; } = EngineCapability.None;
        [JsonPropertyName("maxDpi")] public int MaxDpi { get; set; }
        [JsonPropertyName("pollingRateOptions")] public List<int> PollingRateOptions { get; set; } = new();
        [JsonPropertyName("maxMacroLength")] public int MaxMacroLength { get; set; }
        [JsonPropertyName("supportedLightingModes")] public List<LightingMode> SupportedLightingModes { get; set; } = new();
        [JsonPropertyName("supportsRgbLighting")] public bool SupportsRgbLighting { get; set; }
        [JsonPropertyName("supportsProfiles")] public bool SupportsProfiles { get; set; }
        [JsonPropertyName("supportsMacros")] public bool SupportsMacros { get; set; }
        [JsonPropertyName("supportsAnalogInput")] public bool SupportsAnalogInput { get; set; }
        [JsonPropertyName("supportsDynamicActuation")] public bool SupportsDynamicActuation { get; set; }
        [JsonPropertyName("supportsOled")] public bool SupportsOled { get; set; }

        public bool Supports(EngineCapability capability) => (Flags & capability) == capability;
    }

    public class EngineDevice
    {
        [JsonPropertyName("id")] public Guid Id { get; set; } = Guid.NewGuid();
        [JsonPropertyName("deviceId")] public string DeviceId { get; set; } = string.Empty;
        [JsonPropertyName("deviceName")] public string DeviceName { get; set; } = string.Empty;
        [JsonPropertyName("manufacturer")] public string Manufacturer { get; set; } = "SteelSeries";
        [JsonPropertyName("type")] public DeviceType Type { get; set; } = DeviceType.Unknown;
        [JsonPropertyName("vendorId")] public string VendorId { get; set; } = string.Empty;
        [JsonPropertyName("productId")] public string ProductId { get; set; } = string.Empty;
        [JsonPropertyName("serialNumber")] public string SerialNumber { get; set; } = string.Empty;
        [JsonPropertyName("connectionType")] public ConnectionType ConnectionType { get; set; } = ConnectionType.Unknown;
        [JsonPropertyName("isConnected")] public bool IsConnected { get; set; }
        [JsonPropertyName("lastSeenAtUtc")] public DateTime LastSeenAtUtc { get; set; } = DateTime.UtcNow;
        [JsonPropertyName("addedAtUtc")] public DateTime AddedAtUtc { get; set; } = DateTime.UtcNow;
        [JsonPropertyName("lastConfiguredAtUtc")] public DateTime? LastConfiguredAtUtc { get; set; }
        [JsonPropertyName("isEnabled")] public bool IsEnabled { get; set; } = true;
        [JsonPropertyName("currentProfileId")] public Guid? CurrentProfileId { get; set; }
        [JsonPropertyName("capabilities")] public DeviceCapabilities Capabilities { get; set; } = new();
        [JsonPropertyName("lightingZones")] public List<LightingZone> LightingZones { get; set; } = new();
        [JsonPropertyName("battery")] public BatteryInfo Battery { get; set; } = new();
        [JsonPropertyName("firmware")] public FirmwareInfo Firmware { get; set; } = new();
        [JsonPropertyName("performance")] public DevicePerformanceMetrics Performance { get; set; } = new();
        [JsonPropertyName("customSettings")] public Dictionary<string, object> CustomSettings { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        [JsonIgnore] public string DisplayName => string.IsNullOrWhiteSpace(DeviceName) ? DeviceId : DeviceName;

        public bool Supports(EngineCapability capability) => Capabilities.Supports(capability);
    }
    #endregion

    #region Colors And Lighting
    public enum LightingMode
    {
        Off = 0,
        Static = 1,
        Breathing = 2,
        Strobing = 3,
        Spectrum = 4,
        Wave = 5,
        CustomPattern = 6,
        Reactive = 7,
        RippleReactive = 8,
        AudioMeter = 9,
        GameSenseBitmap = 10
    }

    public readonly struct RgbColor
    {
        public RgbColor(byte red, byte green, byte blue)
        {
            Red = red;
            Green = green;
            Blue = blue;
        }

        [JsonPropertyName("red")] public byte Red { get; }
        [JsonPropertyName("green")] public byte Green { get; }
        [JsonPropertyName("blue")] public byte Blue { get; }

        public static RgbColor Black => new(0, 0, 0);
        public static RgbColor White => new(255, 255, 255);
        public static RgbColor SteelOrange => new(255, 82, 0);

        public static EngineResult<RgbColor> TryFromHex(string hex)
        {
            if (string.IsNullOrWhiteSpace(hex))
            {
                return EngineResult<RgbColor>.Fail("Hex color is required.", "COLOR_REQUIRED");
            }

            ReadOnlySpan<char> span = hex.AsSpan().Trim().TrimStart('#');
            if (span.Length != 6 && span.Length != 8)
            {
                return EngineResult<RgbColor>.Fail("Hex color must be RRGGBB or RRGGBBAA format.", "COLOR_INVALID");
            }

            try
            {
                byte red = byte.Parse(span[..2], System.Globalization.NumberStyles.HexNumber);
                byte green = byte.Parse(span[2..4], System.Globalization.NumberStyles.HexNumber);
                byte blue = byte.Parse(span[4..6], System.Globalization.NumberStyles.HexNumber);
                return EngineResult<RgbColor>.Ok(new RgbColor(red, green, blue));
            }
            catch (Exception)
            {
                return EngineResult<RgbColor>.Fail("Hex color contains invalid characters.", "COLOR_INVALID");
            }
        }

        public string ToHex() => $"#{Red:X2}{Green:X2}{Blue:X2}";
    }

    public class LightingSettings
    {
        [JsonPropertyName("mode")] public LightingMode Mode { get; set; } = LightingMode.Static;
        [JsonPropertyName("color")] public RgbColor Color { get; set; } = RgbColor.SteelOrange;
        [JsonPropertyName("brightness")] public int Brightness { get; set; } = 100;
        [JsonPropertyName("animationSpeed")] public int AnimationSpeed { get; set; } = 50;
        [JsonPropertyName("animationPattern")] public string AnimationPattern { get; set; } = string.Empty;
        [JsonPropertyName("keyColors")] public Dictionary<string, RgbColor> KeyColors { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        [JsonPropertyName("reactiveEnabled")] public bool ReactiveEnabled { get; set; }
        [JsonPropertyName("reactiveDecayMs")] public int ReactiveDecayMs { get; set; } = 500;
        [JsonPropertyName("reactiveColor")] public RgbColor ReactiveColor { get; set; } = new(0, 255, 0);
        [JsonPropertyName("syncWithOtherDevices")] public bool SyncWithOtherDevices { get; set; }
        [JsonPropertyName("syncedDeviceIds")] public List<string> SyncedDeviceIds { get; set; } = new();
    }

    public class LightingFrame
    {
        [JsonPropertyName("zoneId")] public string ZoneId { get; set; } = string.Empty;
        [JsonPropertyName("width")] public int Width { get; set; } = 1;
        [JsonPropertyName("height")] public int Height { get; set; } = 1;
        [JsonPropertyName("pixels")] public List<RgbColor> Pixels { get; set; } = new();

        public static LightingFrame Solid(string zoneId, int width, int height, RgbColor color)
        {
            int safeWidth = Math.Max(1, width);
            int safeHeight = Math.Max(1, height);
            int count = safeWidth * safeHeight;

            return new LightingFrame
            {
                ZoneId = zoneId,
                Width = safeWidth,
                Height = safeHeight,
                Pixels = Enumerable.Repeat(color, count).ToList()
            };
        }
    }

    public class PrismLayer
    {
        [JsonPropertyName("layerId")] public string LayerId { get; set; } = Guid.NewGuid().ToString("N");
        [JsonPropertyName("name")] public string Name { get; set; } = "Layer";
        [JsonPropertyName("mode")] public LightingMode Mode { get; set; } = LightingMode.Static;
        [JsonPropertyName("speed")] public int Speed { get; set; } = 50;
        [JsonPropertyName("opacity")] public float Opacity { get; set; } = 1f;
        [JsonPropertyName("primaryColor")] public RgbColor PrimaryColor { get; set; } = RgbColor.SteelOrange;
        [JsonPropertyName("secondaryColor")] public RgbColor SecondaryColor { get; set; } = RgbColor.Black;
        [JsonPropertyName("targetZones")] public List<string> TargetZones { get; set; } = new();
        [JsonPropertyName("metadata")] public Dictionary<string, string> Metadata { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public class PrismScene
    {
        [JsonPropertyName("sceneId")] public string SceneId { get; set; } = Guid.NewGuid().ToString("N");
        [JsonPropertyName("name")] public string Name { get; set; } = "New Prism Scene";
        [JsonPropertyName("syncAcrossDevices")] public bool SyncAcrossDevices { get; set; } = true;
        [JsonPropertyName("layers")] public List<PrismLayer> Layers { get; set; } = new();
    }
    #endregion

    #region Profiles And Game Presets
    public enum ProfileBindingType
    {
        Manual = 0,
        ProcessName = 1,
        ExecutablePath = 2,
        GameId = 3,
        WindowTitle = 4
    }

    public class ProfileBinding
    {
        [JsonPropertyName("type")] public ProfileBindingType Type { get; set; } = ProfileBindingType.Manual;
        [JsonPropertyName("value")] public string Value { get; set; } = string.Empty;
        [JsonPropertyName("priority")] public int Priority { get; set; }
    }

    public class AnalogActuationSettings
    {
        [JsonPropertyName("enabled")] public bool Enabled { get; set; }
        [JsonPropertyName("defaultActuationMm")] public float DefaultActuationMm { get; set; } = 1.8f;
        [JsonPropertyName("rapidTriggerEnabled")] public bool RapidTriggerEnabled { get; set; }
        [JsonPropertyName("perKeyActuationMm")] public Dictionary<string, float> PerKeyActuationMm { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public class DeviceProfileSettings
    {
        [JsonPropertyName("deviceId")] public string DeviceId { get; set; } = string.Empty;
        [JsonPropertyName("profileSlot")] public int ProfileSlot { get; set; }
        [JsonPropertyName("lightingSettings")] public LightingSettings LightingSettings { get; set; } = new();
        [JsonPropertyName("prismSceneId")] public string PrismSceneId { get; set; } = string.Empty;
        [JsonPropertyName("macroBindings")] public Dictionary<string, string> MacroBindings { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        [JsonPropertyName("performanceSettings")] public Dictionary<string, object> PerformanceSettings { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        [JsonPropertyName("buttonBindings")] public Dictionary<string, string> ButtonBindings { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        [JsonPropertyName("analogActuation")] public AnalogActuationSettings AnalogActuation { get; set; } = new();
    }

    public class EngineProfile
    {
        [JsonPropertyName("id")] public Guid Id { get; set; } = Guid.NewGuid();
        [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
        [JsonPropertyName("description")] public string Description { get; set; } = string.Empty;
        [JsonPropertyName("isSystemProfile")] public bool IsSystemProfile { get; set; }
        [JsonPropertyName("createdAtUtc")] public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        [JsonPropertyName("modifiedAtUtc")] public DateTime? ModifiedAtUtc { get; set; }
        [JsonPropertyName("bindings")] public List<ProfileBinding> Bindings { get; set; } = new();
        [JsonPropertyName("associatedApplications")] public List<string> AssociatedApplications { get; set; } = new();
        [JsonPropertyName("deviceSettings")] public Dictionary<string, DeviceProfileSettings> DeviceSettings { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        [JsonPropertyName("syncAcrossDevices")] public bool SyncAcrossDevices { get; set; }
        [JsonPropertyName("syncedDeviceIds")] public List<string> SyncedDeviceIds { get; set; } = new();
        [JsonPropertyName("isPublic")] public bool IsPublic { get; set; }
        [JsonPropertyName("downloadCount")] public int DownloadCount { get; set; }
        [JsonPropertyName("averageRating")] public double AverageRating { get; set; }
        [JsonPropertyName("author")] public string Author { get; set; } = string.Empty;
    }

    public class ApplicationContext
    {
        [JsonPropertyName("processName")] public string ProcessName { get; set; } = string.Empty;
        [JsonPropertyName("windowTitle")] public string WindowTitle { get; set; } = string.Empty;
        [JsonPropertyName("executablePath")] public string ExecutablePath { get; set; } = string.Empty;
        [JsonPropertyName("processId")] public int ProcessId { get; set; }
        [JsonPropertyName("isForegroundWindow")] public bool IsForegroundWindow { get; set; }
        [JsonPropertyName("detectedAtUtc")] public DateTime DetectedAtUtc { get; set; } = DateTime.UtcNow;
    }

    public class GamePreset
    {
        [JsonPropertyName("id")] public Guid Id { get; set; } = Guid.NewGuid();
        [JsonPropertyName("gameName")] public string GameName { get; set; } = string.Empty;
        [JsonPropertyName("executableNames")] public List<string> ExecutableNames { get; set; } = new();
        [JsonPropertyName("profilesByDeviceId")] public Dictionary<string, Guid> ProfilesByDeviceId { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        [JsonPropertyName("optimizationSettings")] public GameOptimizationSettings OptimizationSettings { get; set; } = new();
        [JsonPropertyName("autoApply")] public bool AutoApply { get; set; } = true;
        [JsonPropertyName("autoRevertOnClose")] public bool AutoRevertOnClose { get; set; } = true;
        [JsonPropertyName("gameIcon")] public string GameIcon { get; set; } = string.Empty;
        [JsonPropertyName("createdAtUtc")] public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        [JsonPropertyName("lastUsedAtUtc")] public DateTime? LastUsedAtUtc { get; set; }
    }

    public enum PerformanceProfile
    {
        Balanced = 0,
        Performance = 1,
        PowerSave = 2
    }

    public class GameOptimizationSettings
    {
        [JsonPropertyName("enableGameBooster")] public bool EnableGameBooster { get; set; }
        [JsonPropertyName("performanceProfile")] public PerformanceProfile PerformanceProfile { get; set; } = PerformanceProfile.Balanced;
        [JsonPropertyName("sidetoneMixDb")] public int SidetoneMixDb { get; set; }
        [JsonPropertyName("enableVoiceChat")] public bool EnableVoiceChat { get; set; } = true;
        [JsonPropertyName("prioritizeGameTraffic")] public bool PrioritizeGameTraffic { get; set; }
        [JsonPropertyName("enableLowLatencyMode")] public bool EnableLowLatencyMode { get; set; }
        [JsonPropertyName("targetFrameRate")] public int TargetFrameRate { get; set; } = 144;
        [JsonPropertyName("enableVSync")] public bool EnableVSync { get; set; }
        [JsonPropertyName("deviceOptimizations")] public Dictionary<string, object> DeviceOptimizations { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }
    #endregion

    #region Macros
    public enum MouseButton
    {
        Left = 0,
        Right = 1,
        Middle = 2,
        Button4 = 3,
        Button5 = 4
    }

    public enum MacroTriggerType
    {
        KeyPress = 0,
        MouseButton = 1,
        GameStarted = 2,
        TimerInterval = 3,
        Custom = 4
    }

    [JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
    [JsonDerivedType(typeof(KeyPressAction), "KeyPress")]
    [JsonDerivedType(typeof(MouseMoveAction), "MouseMove")]
    [JsonDerivedType(typeof(MouseClickAction), "MouseClick")]
    [JsonDerivedType(typeof(DelayAction), "Delay")]
    [JsonDerivedType(typeof(ConditionalAction), "Conditional")]
    public abstract class MacroAction
    {
        [JsonPropertyName("sequenceNumber")] public int SequenceNumber { get; set; }
        [JsonPropertyName("delayBeforeMs")] public int DelayBeforeMs { get; set; }
        public abstract string GetActionType();
    }

    public class KeyPressAction : MacroAction
    {
        [JsonPropertyName("keyCode")] public string KeyCode { get; set; } = string.Empty;
        [JsonPropertyName("durationMs")] public int DurationMs { get; set; } = 50;
        public override string GetActionType() => "KeyPress";
    }

    public class MouseMoveAction : MacroAction
    {
        [JsonPropertyName("deltaX")] public int DeltaX { get; set; }
        [JsonPropertyName("deltaY")] public int DeltaY { get; set; }
        public override string GetActionType() => "MouseMove";
    }

    public class MouseClickAction : MacroAction
    {
        [JsonPropertyName("button")] public MouseButton Button { get; set; } = MouseButton.Left;
        [JsonPropertyName("clickCount")] public int ClickCount { get; set; } = 1;
        public override string GetActionType() => "MouseClick";
    }

    public class DelayAction : MacroAction
    {
        [JsonPropertyName("durationMs")] public int DurationMs { get; set; } = 100;
        public override string GetActionType() => "Delay";
    }

    public class ConditionalAction : MacroAction
    {
        [JsonPropertyName("condition")] public string Condition { get; set; } = string.Empty;
        [JsonPropertyName("trueActions")] public List<MacroAction> TrueActions { get; set; } = new();
        [JsonPropertyName("falseActions")] public List<MacroAction> FalseActions { get; set; } = new();
        public override string GetActionType() => "Conditional";
    }

    public class MacroTrigger
    {
        [JsonPropertyName("type")] public MacroTriggerType Type { get; set; }
        [JsonPropertyName("triggerKey")] public string TriggerKey { get; set; } = string.Empty;
        [JsonPropertyName("requireModifier")] public bool RequireModifier { get; set; }
        [JsonPropertyName("modifiers")] public List<string> Modifiers { get; set; } = new();
    }

    public class Macro
    {
        [JsonPropertyName("id")] public Guid Id { get; set; } = Guid.NewGuid();
        [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
        [JsonPropertyName("description")] public string Description { get; set; } = string.Empty;
        [JsonPropertyName("deviceId")] public Guid DeviceId { get; set; }
        [JsonPropertyName("isPublic")] public bool IsPublic { get; set; }
        [JsonPropertyName("downloadCount")] public int DownloadCount { get; set; }
        [JsonPropertyName("createdAtUtc")] public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        [JsonPropertyName("modifiedAtUtc")] public DateTime? ModifiedAtUtc { get; set; }
        [JsonPropertyName("actions")] public List<MacroAction> Actions { get; set; } = new();
        [JsonPropertyName("repeatCount")] public int RepeatCount { get; set; } = 1;
        [JsonPropertyName("loopInfinite")] public bool LoopInfinite { get; set; }
        [JsonPropertyName("delayBetweenRepeatMs")] public int DelayBetweenRepeatMs { get; set; }
        [JsonPropertyName("triggers")] public List<MacroTrigger> Triggers { get; set; } = new();
        [JsonPropertyName("tags")] public List<string> Tags { get; set; } = new();
        [JsonPropertyName("author")] public string Author { get; set; } = string.Empty;

        public bool IsValid() => Actions.Any() && !string.IsNullOrWhiteSpace(Name);
    }

    public class MacroRecordingEvent
    {
        [JsonPropertyName("timestampMs")] public long TimestampMs { get; set; }
        [JsonPropertyName("action")] public MacroAction Action { get; set; } = null!;
    }

    public class MacroRecordingSession
    {
        [JsonPropertyName("sessionId")] public Guid SessionId { get; set; } = Guid.NewGuid();
        [JsonPropertyName("deviceId")] public Guid DeviceId { get; set; }
        [JsonPropertyName("macroName")] public string MacroName { get; set; } = string.Empty;
        [JsonPropertyName("startedAtUtc")] public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
        [JsonPropertyName("recordedActions")] public List<MacroRecordingEvent> RecordedActions { get; set; } = new();
    }
    #endregion

    #region Interfaces
    public class DeviceDetectedEventArgs : EventArgs
    {
        public EngineDevice Device { get; set; } = null!;
    }

    public class DeviceRemovedEventArgs : EventArgs
    {
        public Guid DeviceId { get; set; }
    }

    public class DeviceStateChangedEventArgs : EventArgs
    {
        public Guid DeviceId { get; set; }
        public EngineDevice Device { get; set; } = null!;
    }

    public class ApplicationChangedEventArgs : EventArgs
    {
        public ApplicationContext PreviousApplication { get; set; } = null!;
        public ApplicationContext CurrentApplication { get; set; } = null!;
    }

    public interface IDeviceDiscoveryProvider
    {
        string Name { get; }
        Task<IReadOnlyCollection<EngineDevice>> DiscoverAsync(CancellationToken cancellationToken = default);
    }

    public interface IEngineDeviceDriver
    {
        string DriverId { get; }
        bool CanHandle(EngineDevice device);
        Task<EngineResult> ApplyProfileAsync(EngineDevice device, DeviceProfileSettings settings, CancellationToken cancellationToken = default);
        Task<EngineResult> ApplyLightingAsync(EngineDevice device, PrismScene scene, CancellationToken cancellationToken = default);
        Task<EngineResult<DeviceDiagnostics>> ReadDiagnosticsAsync(EngineDevice device, CancellationToken cancellationToken = default);
        Task<EngineResult> SetAnalogActuationAsync(EngineDevice device, AnalogActuationSettings settings, CancellationToken cancellationToken = default);
        Task<EngineResult> UpdateBatteryStatusAsync(EngineDevice device, CancellationToken cancellationToken = default);
        Task<EngineResult> CheckFirmwareUpdatesAsync(EngineDevice device, CancellationToken cancellationToken = default);
    }

    public interface IHardwareManager : IDisposable
    {
        event EventHandler<DeviceDetectedEventArgs>? DeviceDetected;
        event EventHandler<DeviceRemovedEventArgs>? DeviceRemoved;
        event EventHandler<DeviceStateChangedEventArgs>? DeviceStateChanged;

        Task<IReadOnlyList<EngineDevice>> GetConnectedDevicesAsync(CancellationToken cancellationToken = default);
        Task<EngineResult<EngineDevice>> GetDeviceAsync(Guid deviceId, CancellationToken cancellationToken = default);
        Task StartDiscoveryAsync(CancellationToken cancellationToken = default);
        Task StopDiscoveryAsync(CancellationToken cancellationToken = default);
        Task<EngineResult> ApplyProfileAsync(Guid deviceId, EngineProfile profile, CancellationToken cancellationToken = default);
        Task<EngineResult> UpdateBatteryStatusAsync(Guid deviceId, CancellationToken cancellationToken = default);
        Task<EngineResult> CheckFirmwareUpdatesAsync(Guid deviceId, CancellationToken cancellationToken = default);
        Task<DeviceCapabilities> GetDeviceCapabilitiesAsync(Guid deviceId, CancellationToken cancellationToken = default);
    }

    public interface IProfileStore
    {
        Task<IReadOnlyCollection<EngineProfile>> LoadProfilesAsync(CancellationToken cancellationToken = default);
        Task SaveProfileAsync(EngineProfile profile, CancellationToken cancellationToken = default);
        Task DeleteProfileAsync(Guid profileId, CancellationToken cancellationToken = default);
    }

    public interface IProfileManager
    {
        Task<IReadOnlyList<EngineProfile>> GetProfilesAsync(string deviceId, CancellationToken cancellationToken = default);
        Task<EngineProfile> CreateProfileAsync(string deviceId, string profileName, CancellationToken cancellationToken = default);
        Task<EngineResult> UpdateProfileAsync(EngineProfile profile, CancellationToken cancellationToken = default);
        Task<EngineResult> DeleteProfileAsync(Guid profileId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<EngineProfile>> GetProfilesForApplicationAsync(string applicationName, CancellationToken cancellationToken = default);
        Task<EngineResult> LinkProfileToApplicationAsync(Guid profileId, string applicationName, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<EngineProfile>> GetCommunityProfilesAsync(string deviceName, int pageSize = 20, CancellationToken cancellationToken = default);
        Task<EngineResult> ShareProfileAsync(Guid profileId, CancellationToken cancellationToken = default);
    }

    public interface IMacroManager
    {
        Task<IReadOnlyList<Macro>> GetMacrosAsync(Guid deviceId, CancellationToken cancellationToken = default);
        Task<Macro> CreateMacroAsync(Guid deviceId, string macroName, CancellationToken cancellationToken = default);
        Task<EngineResult> UpdateMacroAsync(Macro macro, CancellationToken cancellationToken = default);
        Task<EngineResult> DeleteMacroAsync(Guid macroId, CancellationToken cancellationToken = default);
        Task<MacroRecordingSession> StartRecordingAsync(Guid deviceId, string macroName, CancellationToken cancellationToken = default);
        Task<Macro> StopRecordingAsync(MacroRecordingSession session, CancellationToken cancellationToken = default);
        Task<EngineResult> ExecuteMacroAsync(Guid macroId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<Macro>> GetCommunityMacrosAsync(string deviceName, string gameName, int pageSize = 20, CancellationToken cancellationToken = default);
        Task<EngineResult> ShareMacroAsync(Guid macroId, CancellationToken cancellationToken = default);
    }

    public interface IGameDetector
    {
        event EventHandler<ApplicationChangedEventArgs>? ApplicationChanged;
        Task<ApplicationContext> GetCurrentApplicationAsync(CancellationToken cancellationToken = default);
        Task StartMonitoringAsync(CancellationToken cancellationToken = default);
        Task StopMonitoringAsync(CancellationToken cancellationToken = default);
        Task<bool> IsGameRunningAsync(string gameName, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ApplicationContext>> GetRunningApplicationsAsync(CancellationToken cancellationToken = default);
    }

    public interface ICommunityContentProvider
    {
        Task<IReadOnlyList<EngineProfile>> GetProfilesAsync(string deviceName, int pageSize, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<Macro>> GetMacrosAsync(string deviceName, string gameName, int pageSize, CancellationToken cancellationToken = default);
        Task<EngineResult> ShareProfileAsync(EngineProfile profile, CancellationToken cancellationToken = default);
        Task<EngineResult> ShareMacroAsync(Macro macro, CancellationToken cancellationToken = default);
    }
    #endregion

    #region Device Registry And Hardware Manager
    public class EngineDeviceRegistry
    {
        private readonly List<IDeviceDiscoveryProvider> _discoveryProviders = new();
        private readonly List<IEngineDeviceDriver> _drivers = new();
        private readonly Dictionary<Guid, EngineDevice> _devicesByGuid = new();
        private readonly Dictionary<string, Guid> _deviceKeyToGuid = new(StringComparer.OrdinalIgnoreCase);
        private readonly object _syncLock = new();

        public IReadOnlyCollection<EngineDevice> Devices
        {
            get { lock (_syncLock) return _devicesByGuid.Values.ToList(); }
        }

        public void AddDiscoveryProvider(IDeviceDiscoveryProvider provider)
        {
            if (provider == null) throw new ArgumentNullException(nameof(provider));
            _discoveryProviders.Add(provider);
        }

        public void AddDriver(IEngineDeviceDriver driver)
        {
            if (driver == null) throw new ArgumentNullException(nameof(driver));
            _drivers.Add(driver);
        }

        public async Task<EngineResult<IReadOnlyCollection<EngineDevice>>> RefreshAsync(CancellationToken cancellationToken = default)
        {
            var discovered = new List<EngineDevice>();

            foreach (var provider in _discoveryProviders)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var providerDevices = await provider.DiscoverAsync(cancellationToken);
                discovered.AddRange(providerDevices.Where(d => !string.IsNullOrWhiteSpace(d.DeviceId)));
            }

            var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            lock (_syncLock)
            {
                foreach (var device in discovered)
                {
                    string key = BuildStableKey(device);
                    seenKeys.Add(key);

                    if (_deviceKeyToGuid.TryGetValue(key, out var existingGuid))
                    {
                        device.Id = existingGuid;
                        device.AddedAtUtc = _devicesByGuid[existingGuid].AddedAtUtc;
                    }
                    else
                    {
                        _deviceKeyToGuid[key] = device.Id;
                    }

                    device.IsConnected = true;
                    device.LastSeenAtUtc = DateTime.UtcNow;
                    _devicesByGuid[device.Id] = device;
                }

                foreach (var device in _devicesByGuid.Values)
                {
                    string key = BuildStableKey(device);
                    if (!seenKeys.Contains(key))
                    {
                        device.IsConnected = false;
                    }
                }
            }

            return EngineResult<IReadOnlyCollection<EngineDevice>>.Ok(Devices);
        }

        public EngineDevice? GetDevice(Guid deviceId)
        {
            lock (_syncLock)
            {
                _devicesByGuid.TryGetValue(deviceId, out var device);
                return device;
            }
        }

        public EngineResult<IEngineDeviceDriver> ResolveDriver(EngineDevice device)
        {
            if (device == null) return EngineResult<IEngineDeviceDriver>.Fail("Device is required.", "DEVICE_REQUIRED");

            var driver = _drivers.FirstOrDefault(d => d.CanHandle(device));
            return driver == null
                ? EngineResult<IEngineDeviceDriver>.Fail($"No driver found for {device.DisplayName}.", "DRIVER_NOT_FOUND")
                : EngineResult<IEngineDeviceDriver>.Ok(driver);
        }

        private static string BuildStableKey(EngineDevice device)
        {
            if (!string.IsNullOrWhiteSpace(device.SerialNumber))
            {
                return $"{device.VendorId}:{device.ProductId}:{device.SerialNumber}";
            }

            return $"{device.VendorId}:{device.ProductId}:{device.DeviceId}";
        }
    }

    public class HardwareManager : IHardwareManager
    {
        private readonly EngineDeviceRegistry _registry;
        private CancellationTokenSource? _discoveryCts;
        private Task? _discoveryTask;

        public event EventHandler<DeviceDetectedEventArgs>? DeviceDetected;
        public event EventHandler<DeviceRemovedEventArgs>? DeviceRemoved;
        public event EventHandler<DeviceStateChangedEventArgs>? DeviceStateChanged;

        public HardwareManager(EngineDeviceRegistry registry)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        }

        public async Task<IReadOnlyList<EngineDevice>> GetConnectedDevicesAsync(CancellationToken cancellationToken = default)
        {
            await Task.CompletedTask;
            return _registry.Devices.Where(d => d.IsConnected && d.IsEnabled).ToList();
        }

        public async Task<EngineResult<EngineDevice>> GetDeviceAsync(Guid deviceId, CancellationToken cancellationToken = default)
        {
            await Task.CompletedTask;
            var device = _registry.GetDevice(deviceId);
            return device != null 
                ? EngineResult<EngineDevice>.Ok(device) 
                : EngineResult<EngineDevice>.Fail($"Device {deviceId} not found.", "DEVICE_NOT_FOUND");
        }

        public async Task StartDiscoveryAsync(CancellationToken cancellationToken = default)
        {
            if (_discoveryTask != null) return;

            _discoveryCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _discoveryTask = RunDiscoveryLoopAsync(_discoveryCts.Token);
            await Task.CompletedTask;
        }

        private async Task RunDiscoveryLoopAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                var previousState = _registry.Devices.ToDictionary(d => d.Id, d => d.IsConnected);
                var refresh = await _registry.RefreshAsync(ct);

                if (refresh.Success)
                {
                    foreach (var device in refresh.Value)
                    {
                        bool wasConnected = previousState.TryGetValue(device.Id, out bool connected) && connected;

                        if (!previousState.ContainsKey(device.Id))
                            DeviceDetected?.Invoke(this, new DeviceDetectedEventArgs { Device = device });
                        else if (wasConnected && !device.IsConnected)
                            DeviceRemoved?.Invoke(this, new DeviceRemovedEventArgs { DeviceId = device.Id });
                        else if (device.IsConnected)
                            DeviceStateChanged?.Invoke(this, new DeviceStateChangedEventArgs { DeviceId = device.Id, Device = device });
                    }
                }

                await Task.Delay(TimeSpan.FromSeconds(5), ct);
            }
        }

        public Task StopDiscoveryAsync(CancellationToken cancellationToken = default)
        {
            _discoveryCts?.Cancel();
            _discoveryTask = null;
            return Task.CompletedTask;
        }

        public async Task<EngineResult> ApplyProfileAsync(Guid deviceId, EngineProfile profile, CancellationToken cancellationToken = default)
        {
            var device = _registry.GetDevice(deviceId);
            if (device == null) return EngineResult.Fail("Device not found.", "DEVICE_NOT_FOUND");
            if (profile == null) return EngineResult.Fail("Profile is required.", "PROFILE_REQUIRED");
            if (!profile.DeviceSettings.TryGetValue(device.DeviceId, out var settings))
            {
                return EngineResult.Fail("Profile has no settings for this device.", "PROFILE_DEVICE_SETTINGS_MISSING");
            }

            var driverResult = _registry.ResolveDriver(device);
            if (!driverResult.Success) return driverResult;

            var result = await driverResult.Value.ApplyProfileAsync(device, settings, cancellationToken);
            if (result.Success)
            {
                device.CurrentProfileId = profile.Id;
                device.LastConfiguredAtUtc = DateTime.UtcNow;
                DeviceStateChanged?.Invoke(this, new DeviceStateChangedEventArgs { DeviceId = device.Id, Device = device });
            }

            return result;
        }

        public async Task<EngineResult> UpdateBatteryStatusAsync(Guid deviceId, CancellationToken cancellationToken = default)
        {
            var device = _registry.GetDevice(deviceId);
            if (device == null) return EngineResult.Fail("Device not found.", "DEVICE_NOT_FOUND");

            var driverResult = _registry.ResolveDriver(device);
            if (!driverResult.Success) return driverResult;

            var result = await driverResult.Value.UpdateBatteryStatusAsync(device, cancellationToken);
            if (result.Success)
            {
                device.Battery.LastUpdatedUtc = DateTime.UtcNow;
                DeviceStateChanged?.Invoke(this, new DeviceStateChangedEventArgs { DeviceId = device.Id, Device = device });
            }

            return result;
        }

        public async Task<EngineResult> CheckFirmwareUpdatesAsync(Guid deviceId, CancellationToken cancellationToken = default)
        {
            var device = _registry.GetDevice(deviceId);
            if (device == null) return EngineResult.Fail("Device not found.", "DEVICE_NOT_FOUND");

            var driverResult = _registry.ResolveDriver(device);
            return driverResult.Success
                ? await driverResult.Value.CheckFirmwareUpdatesAsync(device, cancellationToken)
                : driverResult;
        }

        public async Task<DeviceCapabilities> GetDeviceCapabilitiesAsync(Guid deviceId, CancellationToken cancellationToken = default)
        {
            await Task.CompletedTask;
            return _registry.GetDevice(deviceId)?.Capabilities ?? new DeviceCapabilities();
        }

        public void Dispose()
        {
            _discoveryCts?.Cancel();
            _discoveryCts?.Dispose();
        }
    }
    #endregion

    #region Profile Manager
    public class InMemoryProfileStore : IProfileStore
    {
        private readonly Dictionary<Guid, EngineProfile> _profiles = new();

        public Task<IReadOnlyCollection<EngineProfile>> LoadProfilesAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyCollection<EngineProfile>>(_profiles.Values.ToList());

        public Task SaveProfileAsync(EngineProfile profile, CancellationToken cancellationToken = default)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            profile.ModifiedAtUtc = DateTime.UtcNow;
            _profiles[profile.Id] = profile;
            return Task.CompletedTask;
        }

        public Task DeleteProfileAsync(Guid profileId, CancellationToken cancellationToken = default)
        {
            _profiles.Remove(profileId);
            return Task.CompletedTask;
        }
    }

    public class ProfileManager : IProfileManager
    {
        private readonly IProfileStore _store;
        private readonly ICommunityContentProvider? _communityContentProvider;

        public ProfileManager(IProfileStore store, ICommunityContentProvider? communityContentProvider = null)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _communityContentProvider = communityContentProvider;
        }

        public async Task<IReadOnlyList<EngineProfile>> GetProfilesAsync(string deviceId, CancellationToken cancellationToken = default)
        {
            var profiles = await _store.LoadProfilesAsync(cancellationToken);
            return profiles
                .Where(p => string.IsNullOrWhiteSpace(deviceId) || p.DeviceSettings.ContainsKey(deviceId))
                .ToList();
        }

        public async Task<EngineProfile> CreateProfileAsync(string deviceId, string profileName, CancellationToken cancellationToken = default)
        {
            var profile = new EngineProfile
            {
                Name = string.IsNullOrWhiteSpace(profileName) ? "New Profile" : profileName.Trim()
            };

            if (!string.IsNullOrWhiteSpace(deviceId))
            {
                profile.DeviceSettings[deviceId] = new DeviceProfileSettings { DeviceId = deviceId };
            }

            await _store.SaveProfileAsync(profile, cancellationToken);
            return profile;
        }

        public async Task<EngineResult> UpdateProfileAsync(EngineProfile profile, CancellationToken cancellationToken = default)
        {
            if (profile == null) return EngineResult.Fail("Profile is required.", "PROFILE_REQUIRED");
            if (string.IsNullOrWhiteSpace(profile.Name)) return EngineResult.Fail("Profile name is required.", "PROFILE_NAME_REQUIRED");

            await _store.SaveProfileAsync(profile, cancellationToken);
            return EngineResult.Ok($"Saved profile: {profile.Name}");
        }

        public async Task<EngineResult> DeleteProfileAsync(Guid profileId, CancellationToken cancellationToken = default)
        {
            await _store.DeleteProfileAsync(profileId, cancellationToken);
            return EngineResult.Ok("Profile deleted.");
        }

        public async Task<IReadOnlyList<EngineProfile>> GetProfilesForApplicationAsync(string applicationName, CancellationToken cancellationToken = default)
        {
            var profiles = await _store.LoadProfilesAsync(cancellationToken);
            return profiles
                .Where(profile => profile.AssociatedApplications.Any(app => string.Equals(app, applicationName, StringComparison.OrdinalIgnoreCase))
                    || profile.Bindings.Any(binding => BindingMatchesApplication(binding, applicationName)))
                .ToList();
        }

        public async Task<EngineResult> LinkProfileToApplicationAsync(Guid profileId, string applicationName, CancellationToken cancellationToken = default)
        {
            var profiles = await _store.LoadProfilesAsync(cancellationToken);
            var profile = profiles.FirstOrDefault(p => p.Id == profileId);
            if (profile == null) return EngineResult.Fail("Profile not found.", "PROFILE_NOT_FOUND");
            if (string.IsNullOrWhiteSpace(applicationName)) return EngineResult.Fail("Application name is required.", "APPLICATION_REQUIRED");

            if (!profile.AssociatedApplications.Any(app => string.Equals(app, applicationName, StringComparison.OrdinalIgnoreCase)))
            {
                profile.AssociatedApplications.Add(applicationName.Trim());
            }

            profile.Bindings.Add(new ProfileBinding
            {
                Type = ProfileBindingType.ProcessName,
                Value = applicationName.Trim(),
                Priority = 100
            });

            await _store.SaveProfileAsync(profile, cancellationToken);
            return EngineResult.Ok("Profile linked to application.");
        }

        public async Task<IReadOnlyList<EngineProfile>> GetCommunityProfilesAsync(string deviceName, int pageSize = 20, CancellationToken cancellationToken = default)
        {
            if (_communityContentProvider == null) return new List<EngineProfile>();
            return await _communityContentProvider.GetProfilesAsync(deviceName, Math.Clamp(pageSize, 1, 100), cancellationToken);
        }

        public async Task<EngineResult> ShareProfileAsync(Guid profileId, CancellationToken cancellationToken = default)
        {
            if (_communityContentProvider == null) return EngineResult.Fail("Community provider is not configured.", "COMMUNITY_NOT_CONFIGURED");

            var profiles = await _store.LoadProfilesAsync(cancellationToken);
            var profile = profiles.FirstOrDefault(p => p.Id == profileId);
            if (profile == null) return EngineResult.Fail("Profile not found.", "PROFILE_NOT_FOUND");

            profile.IsPublic = true;
            await _store.SaveProfileAsync(profile, cancellationToken);
            return await _communityContentProvider.ShareProfileAsync(profile, cancellationToken);
        }

        public async Task<EngineResult<EngineProfile>> ResolveProfileForApplicationAsync(ApplicationContext context, CancellationToken cancellationToken = default)
        {
            if (context == null) return EngineResult<EngineProfile>.Fail("Application context is required.", "APP_CONTEXT_REQUIRED");

            var profiles = await _store.LoadProfilesAsync(cancellationToken);
            var match = profiles
                .Select(profile => (
                    Profile: profile,
                    MaxBinding: profile.Bindings
                        .Where(b => BindingMatchesContext(b, context))
                        .MaxBy(b => b.Priority)
                ))
                .Where(t => t.MaxBinding != null)
                .OrderByDescending(t => t.MaxBinding!.Priority)
                .Select(t => t.Profile)
                .FirstOrDefault();

            return match == null
                ? EngineResult<EngineProfile>.Fail("No matching profile found.", "PROFILE_NOT_FOUND")
                : EngineResult<EngineProfile>.Ok(match);
        }

        private static bool BindingMatchesApplication(ProfileBinding binding, string applicationName) => binding.Type == ProfileBindingType.ProcessName
                && string.Equals(binding.Value, applicationName, StringComparison.OrdinalIgnoreCase);

        private static bool BindingMatchesContext(ProfileBinding binding, ApplicationContext context)
        {
            if (binding == null || string.IsNullOrWhiteSpace(binding.Value)) return false;

            return binding.Type switch
            {
                ProfileBindingType.ProcessName => string.Equals(binding.Value, context.ProcessName, StringComparison.OrdinalIgnoreCase),
                ProfileBindingType.ExecutablePath => string.Equals(binding.Value, context.ExecutablePath, StringComparison.OrdinalIgnoreCase),
                ProfileBindingType.WindowTitle => context.WindowTitle.IndexOf(binding.Value, StringComparison.OrdinalIgnoreCase) >= 0,
                _ => false
            };
        }
    }
    #endregion

    #region Macro Manager
    public class MacroManager : IMacroManager
    {
        private readonly ConcurrentDictionary<Guid, Macro> _macros = new();
        private readonly ConcurrentDictionary<Guid, MacroRecordingSession> _sessions = new();
        private readonly ICommunityContentProvider? _communityContentProvider;

        public MacroManager(ICommunityContentProvider? communityContentProvider = null)
        {
            _communityContentProvider = communityContentProvider;
        }

        public Task<IReadOnlyList<Macro>> GetMacrosAsync(Guid deviceId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Macro> macros = _macros.Values.Where(m => m.DeviceId == deviceId).ToList();
            return Task.FromResult(macros);
        }

        public Task<Macro> CreateMacroAsync(Guid deviceId, string macroName, CancellationToken cancellationToken = default)
        {
            var macro = new Macro
            {
                DeviceId = deviceId,
                Name = string.IsNullOrWhiteSpace(macroName) ? "New Macro" : macroName.Trim()
            };

            _macros[macro.Id] = macro;
            return Task.FromResult(macro);
        }

        public Task<EngineResult> UpdateMacroAsync(Macro macro, CancellationToken cancellationToken = default)
        {
            if (macro == null) return Task.FromResult(EngineResult.Fail("Macro is required.", "MACRO_REQUIRED"));
            if (!macro.IsValid()) return Task.FromResult(EngineResult.Fail("Macro must have a name and at least one action.", "MACRO_INVALID"));

            macro.ModifiedAtUtc = DateTime.UtcNow;
            _macros[macro.Id] = macro;
            return Task.FromResult(EngineResult.Ok($"Saved macro: {macro.Name}"));
        }

        public Task<EngineResult> DeleteMacroAsync(Guid macroId, CancellationToken cancellationToken = default)
        {
            _ = _macros.TryRemove(macroId, out _);
            return Task.FromResult(EngineResult.Ok("Macro deleted."));
        }

        public Task<MacroRecordingSession> StartRecordingAsync(Guid deviceId, string macroName, CancellationToken cancellationToken = default)
        {
            var session = new MacroRecordingSession
            {
                DeviceId = deviceId,
                MacroName = string.IsNullOrWhiteSpace(macroName) ? "Recorded Macro" : macroName.Trim()
            };

            _sessions[session.SessionId] = session;
            return Task.FromResult(session);
        }

        public Task<Macro> StopRecordingAsync(MacroRecordingSession session, CancellationToken cancellationToken = default)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));

            var macro = new Macro
            {
                DeviceId = session.DeviceId,
                Name = session.MacroName,
                Actions = session.RecordedActions
                    .OrderBy(e => e.TimestampMs)
                    .Select(e => e.Action)
                    .Where(a => a != null)
                    .ToList()
            };

            _ = _sessions.TryRemove(session.SessionId, out _);
            _macros[macro.Id] = macro;
            return Task.FromResult(macro);
        }

        public Task<EngineResult> ExecuteMacroAsync(Guid macroId, CancellationToken cancellationToken = default) => Task.FromResult(_macros.ContainsKey(macroId)
                ? EngineResult.Ok("Macro execution queued.")
                : EngineResult.Fail("Macro not found.", "MACRO_NOT_FOUND"));

        public async Task<IReadOnlyList<Macro>> GetCommunityMacrosAsync(string deviceName, string gameName, int pageSize = 20, CancellationToken cancellationToken = default)
        {
            if (_communityContentProvider == null) return new List<Macro>();
            return await _communityContentProvider.GetMacrosAsync(deviceName, gameName, Math.Clamp(pageSize, 1, 100), cancellationToken);
        }

        public async Task<EngineResult> ShareMacroAsync(Guid macroId, CancellationToken cancellationToken = default)
        {
            if (_communityContentProvider == null) return EngineResult.Fail("Community provider is not configured.", "COMMUNITY_NOT_CONFIGURED");
            if (!_macros.TryGetValue(macroId, out var macro)) return EngineResult.Fail("Macro not found.", "MACRO_NOT_FOUND");

            macro.IsPublic = true;
            return await _communityContentProvider.ShareMacroAsync(macro, cancellationToken);
        }
    }
    #endregion

    #region Apps, GameSense, Diagnostics
    [Flags]
    public enum EngineAppPermission
    {
        None = 0,
        DeviceRead = 1 << 0,
        LightingWrite = 1 << 1,
        OledWrite = 1 << 2,
        TelemetryRead = 1 << 3,
        ProfileRead = 1 << 4,
        ProfileWrite = 1 << 5,
        MacroRead = 1 << 6,
        MacroWrite = 1 << 7
    }

    public class EngineAppManifest
    {
        [JsonPropertyName("appId")] public string AppId { get; set; } = string.Empty;
        [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
        [JsonPropertyName("publisher")] public string Publisher { get; set; } = string.Empty;
        [JsonPropertyName("version")] public string Version { get; set; } = "1.0.0";
        [JsonPropertyName("description")] public string Description { get; set; } = string.Empty;
        [JsonPropertyName("permissions")] public EngineAppPermission Permissions { get; set; } = EngineAppPermission.None;
        [JsonPropertyName("entryPoint")] public string EntryPoint { get; set; } = string.Empty;
        [JsonPropertyName("isCommunityApp")] public bool IsCommunityApp { get; set; } = true;
    }

    public class EngineAppRegistry
    {
        private readonly Dictionary<string, EngineAppManifest> _apps = new(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyCollection<EngineAppManifest> Apps => _apps.Values.ToList();

        public EngineResult Register(EngineAppManifest manifest)
        {
            if (manifest == null) return EngineResult.Fail("App manifest is required.", "APP_MANIFEST_REQUIRED");
            if (string.IsNullOrWhiteSpace(manifest.AppId)) return EngineResult.Fail("App id is required.", "APP_ID_REQUIRED");
            if (string.IsNullOrWhiteSpace(manifest.Name)) return EngineResult.Fail("App name is required.", "APP_NAME_REQUIRED");

            _apps[manifest.AppId] = manifest;
            return EngineResult.Ok($"Registered app: {manifest.Name}");
        }

        public bool HasPermission(string appId, EngineAppPermission permission) => _apps.TryGetValue(appId, out var app) && (app.Permissions & permission) == permission;
    }

    public class GameSenseRegistration
    {
        [JsonPropertyName("game")] public string Game { get; set; } = string.Empty;
        [JsonPropertyName("displayName")] public string DisplayName { get; set; } = string.Empty;
        [JsonPropertyName("developer")] public string Developer { get; set; } = string.Empty;
    }

    public class GameSenseEvent
    {
        [JsonPropertyName("game")] public string Game { get; set; } = string.Empty;
        [JsonPropertyName("event")] public string Event { get; set; } = string.Empty;
        [JsonPropertyName("value")] public int Value { get; set; }
        [JsonPropertyName("frame")] public LightingFrame Frame { get; set; } = new LightingFrame();
        [JsonPropertyName("metadata")] public Dictionary<string, string> Metadata { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public interface IGameSenseBridge
    {
        Task<EngineResult> RegisterGameAsync(GameSenseRegistration registration, CancellationToken cancellationToken = default);
        Task<EngineResult> SendEventAsync(GameSenseEvent gameEvent, CancellationToken cancellationToken = default);
        Task<EngineResult> RemoveGameAsync(string game, CancellationToken cancellationToken = default);
    }

    public class DeviceDiagnostics
    {
        [JsonPropertyName("deviceId")] public string DeviceId { get; set; } = string.Empty;
        [JsonPropertyName("isConnected")] public bool IsConnected { get; set; }
        [JsonPropertyName("battery")] public BatteryInfo Battery { get; set; } = new();
        [JsonPropertyName("firmware")] public FirmwareInfo Firmware { get; set; } = new();
        [JsonPropertyName("lastError")] public string LastError { get; set; } = string.Empty;
        [JsonPropertyName("sidetoneStable")] public bool? SidetoneStable { get; set; }
        [JsonPropertyName("latencyMs")] public float? LatencyMs { get; set; }
        [JsonPropertyName("timestampUtc")] public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
    }

    public class EngineDiagnosticsService
    {
        private readonly EngineDeviceRegistry _deviceRegistry;

        public EngineDiagnosticsService(EngineDeviceRegistry deviceRegistry)
        {
            _deviceRegistry = deviceRegistry ?? throw new ArgumentNullException(nameof(deviceRegistry));
        }

        public async Task<IReadOnlyCollection<DeviceDiagnostics>> CollectAsync(CancellationToken cancellationToken = default)
        {
            var diagnostics = new List<DeviceDiagnostics>();

            foreach (var device in _deviceRegistry.Devices)
            {
                var driverResult = _deviceRegistry.ResolveDriver(device);
                if (!driverResult.Success)
                {
                    diagnostics.Add(new DeviceDiagnostics
                    {
                        DeviceId = device.DeviceId,
                        IsConnected = device.IsConnected,
                        Battery = device.Battery,
                        Firmware = device.Firmware,
                        LastError = driverResult.Message
                    });
                    continue;
                }

                var readResult = await driverResult.Value.ReadDiagnosticsAsync(device, cancellationToken);
                diagnostics.Add(readResult.Success
                    ? readResult.Value
                    : new DeviceDiagnostics
                    {
                        DeviceId = device.DeviceId,
                        IsConnected = device.IsConnected,
                        Battery = device.Battery,
                        Firmware = device.Firmware,
                        LastError = readResult.Message
                    });
            }

            return diagnostics;
        }
    }
    #endregion

    #region GameSense Client Bridge
    /// <summary>
    /// Talks to the real SteelSeries GameSense server as a client.
    /// It reads coreProps.json only for discovery and never writes or overwrites GG files.
    /// </summary>
    public class GameSenseClientBridge : IGameSenseBridge, IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly bool _ownsHttpClient;
        private readonly string[] _corePropsPaths;
        private Uri? _cachedBaseUri;

        public GameSenseClientBridge(HttpClient? httpClient = null, IEnumerable<string>? corePropsPaths = null)
        {
            _httpClient = httpClient ?? new HttpClient();
            _ownsHttpClient = httpClient == null;
            _corePropsPaths = (corePropsPaths ?? GetDefaultCorePropsPaths()).ToArray();
        }

        public async Task<EngineResult> RegisterGameAsync(GameSenseRegistration registration, CancellationToken cancellationToken = default)
        {
            if (registration == null) return EngineResult.Fail("GameSense registration is required.", "GAMESENSE_REGISTRATION_REQUIRED");

            return await PostAsync("game_metadata", new
            {
                game = registration.Game,
                game_display_name = registration.DisplayName,
                developer = registration.Developer
            }, cancellationToken);
        }

        public async Task<EngineResult> SendEventAsync(GameSenseEvent gameEvent, CancellationToken cancellationToken = default)
        {
            if (gameEvent == null) return EngineResult.Fail("GameSense event is required.", "GAMESENSE_EVENT_REQUIRED");

            return await PostAsync("game_event", new
            {
                game = gameEvent.Game,
                @event = gameEvent.Event,
                data = new { value = gameEvent.Value },
                metadata = gameEvent.Metadata
            }, cancellationToken);
        }

        public async Task<EngineResult> RemoveGameAsync(string game, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(game)) return EngineResult.Fail("Game id is required.", "GAMESENSE_GAME_REQUIRED");
            return await PostAsync("remove_game", new { game = game.Trim() }, cancellationToken);
        }

        private async Task<EngineResult> PostAsync(string endpoint, object payload, CancellationToken cancellationToken)
        {
            var baseUriResult = TryResolveBaseUri();
            if (!baseUriResult.Success) return EngineResult.Fail(baseUriResult.Message, baseUriResult.ErrorCode);

            try
            {
                var url = new Uri(baseUriResult.Value, endpoint);
                string json = JsonSerializer.Serialize(payload);
                using var content = new StringContent(json, Encoding.UTF8, "application/json");
                using var response = await _httpClient.PostAsync(url, content, cancellationToken);
                return response.IsSuccessStatusCode
                    ? EngineResult.Ok($"GameSense request sent to {endpoint}.")
                    : EngineResult.Fail($"GameSense request failed: {(int)response.StatusCode} {response.ReasonPhrase}", "GAMESENSE_REQUEST_FAILED");
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                return EngineResult.Fail(ex.Message, "GAMESENSE_REQUEST_FAILED");
            }
        }

        private EngineResult<Uri> TryResolveBaseUri()
        {
            if (_cachedBaseUri != null) return EngineResult<Uri>.Ok(_cachedBaseUri);

            foreach (string path in _corePropsPaths)
            {
                if (!File.Exists(path)) continue;

                try
                {
                    using var json = JsonDocument.Parse(File.ReadAllText(path));
                    if (!json.RootElement.TryGetProperty("address", out var addressProperty)) continue;

                    string? address = addressProperty.GetString();
                    if (string.IsNullOrWhiteSpace(address)) continue;

                    _cachedBaseUri = new Uri($"http://{address.Trim().TrimEnd('/')}/");
                    return EngineResult<Uri>.Ok(_cachedBaseUri);
                }
                catch (Exception ex) when (ex is IOException or JsonException or UriFormatException)
                {
                    return EngineResult<Uri>.Fail($"Failed to read GameSense discovery file: {ex.Message}", "GAMESENSE_DISCOVERY_INVALID");
                }
            }

            return EngineResult<Uri>.Fail("SteelSeries GameSense discovery file was not found. Start GG/Sonar first, or disable GameSense integration.", "GAMESENSE_NOT_FOUND");
        }

        private static IEnumerable<string> GetDefaultCorePropsPaths()
        {
            string programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            yield return Path.Combine(programData, "SteelSeries", "SteelSeries Engine 3", "coreProps.json");
            yield return Path.Combine(programData, "SteelSeries", "GG", "coreProps.json");
        }

        public void Dispose()
        {
            if (_ownsHttpClient) _httpClient.Dispose();
        }
    }
    #endregion

    #region Native HID Infrastructure
    public class SteelSeriesHidDiscoveryProvider : IDeviceDiscoveryProvider
    {
        public string Name => "SteelSeries Native HID Provider";

        public async Task<IReadOnlyCollection<EngineDevice>> DiscoverAsync(CancellationToken cancellationToken = default)
        {
            // Simulating Arctis Nova 7 discovery via VID 0x1038
            var nova7 = new EngineDevice
            {
                Id = Guid.NewGuid(),
                DeviceId = "HID_NOVA_7_22A1",
                DeviceName = "Arctis Nova 7 (Native)",
                VendorId = "1038",
                ProductId = "22A1",
                Type = DeviceType.Headset,
                ConnectionType = ConnectionType.Wireless24Ghz,
                IsConnected = true
            };

            nova7.Capabilities.Flags = EngineCapability.Lighting | 
                                       EngineCapability.BatteryTelemetry | 
                                       EngineCapability.Sidetone | 
                                       EngineCapability.GameSenseEvents;

            return await Task.FromResult(new List<EngineDevice> { nova7 });
        }
    }
    #endregion

    #region Engine Core
    public class EngineCore
    {
        public EngineCore(
            EngineDeviceRegistry deviceRegistry,
            IHardwareManager hardwareManager,
            ProfileManager profileManager,
            IMacroManager macroManager,
            EngineAppRegistry appRegistry,
            EngineDiagnosticsService diagnosticsService,
            IGameSenseBridge? gameSenseBridge = null)
        {
            DeviceRegistry = deviceRegistry ?? throw new ArgumentNullException(nameof(deviceRegistry));
            HardwareManager = hardwareManager ?? throw new ArgumentNullException(nameof(hardwareManager));
            ProfileManager = profileManager ?? throw new ArgumentNullException(nameof(profileManager));
            MacroManager = macroManager ?? throw new ArgumentNullException(nameof(macroManager));
            AppRegistry = appRegistry ?? throw new ArgumentNullException(nameof(appRegistry));
            DiagnosticsService = diagnosticsService ?? throw new ArgumentNullException(nameof(diagnosticsService));
            GameSenseBridge = gameSenseBridge ?? new GameSenseClientBridge();
        }

        public EngineDeviceRegistry DeviceRegistry { get; }
        public IHardwareManager HardwareManager { get; }
        public ProfileManager ProfileManager { get; }
        public IMacroManager MacroManager { get; }
        public EngineAppRegistry AppRegistry { get; }
        public EngineDiagnosticsService DiagnosticsService { get; }
        public IGameSenseBridge GameSenseBridge { get; }

        public async Task<EngineResult> InitializeAsync(CancellationToken cancellationToken = default)
        {
            await HardwareManager.StartDiscoveryAsync(cancellationToken);
            var devices = await HardwareManager.GetConnectedDevicesAsync(cancellationToken);
            return EngineResult.Ok($"Engine initialized with {devices.Count} connected device(s).");
        }

        public async Task<EngineResult> ApplyProfileForApplicationAsync(ApplicationContext context, CancellationToken cancellationToken = default)
        {
            var profileResult = await ProfileManager.ResolveProfileForApplicationAsync(context, cancellationToken);
            if (!profileResult.Success) return profileResult;

            foreach (var device in DeviceRegistry.Devices.Where(d => d.IsConnected && d.IsEnabled))
            {
                if (profileResult.Value.DeviceSettings.ContainsKey(device.DeviceId))
                {
                    var result = await HardwareManager.ApplyProfileAsync(device.Id, profileResult.Value, cancellationToken);
                    if (!result.Success) return result;
                }
            }

            return EngineResult.Ok($"Applied profile: {profileResult.Value.Name}");
        }

        public async Task<EngineResult> ApplyPrismSceneAsync(PrismScene scene, CancellationToken cancellationToken = default)
        {
            if (scene == null) return EngineResult.Fail("Prism scene is required.", "SCENE_REQUIRED");

            foreach (var device in DeviceRegistry.Devices.Where(d => d.IsConnected && d.IsEnabled && d.Supports(EngineCapability.Lighting)))
            {
                var driverResult = DeviceRegistry.ResolveDriver(device);
                if (!driverResult.Success) return driverResult;

                var result = await driverResult.Value.ApplyLightingAsync(device, scene, cancellationToken);
                if (!result.Success) return result;
            }

            return EngineResult.Ok($"Applied Prism scene: {scene.Name}");
        }
    }
    #endregion

    #region Mock Implementations For Early Development
    public class MockSteelSeriesDiscoveryProvider : IDeviceDiscoveryProvider
    {
        public string Name => "Mock SteelSeries Discovery";

        public Task<IReadOnlyCollection<EngineDevice>> DiscoverAsync(CancellationToken cancellationToken = default)
        {
            IReadOnlyCollection<EngineDevice> devices = new List<EngineDevice>
            {
                new EngineDevice
                {
                    DeviceId = "mock-apex-pro-tkl",
                    DeviceName = "Apex Pro TKL",
                    Manufacturer = "SteelSeries",
                    VendorId = "1038",
                    ProductId = "1610",
                    SerialNumber = "MOCK-APEX-001",
                    Type = DeviceType.Keyboard,
                    ConnectionType = ConnectionType.Usb,
                    IsConnected = true,
                    Firmware = new FirmwareInfo { CurrentVersion = "1.0.0" },
                    Capabilities = new DeviceCapabilities
                    {
                        Flags = EngineCapability.Lighting
                            | EngineCapability.Macros
                            | EngineCapability.AnalogInput
                            | EngineCapability.DynamicActuation
                            | EngineCapability.OnboardProfiles
                            | EngineCapability.GameSenseEvents,
                        SupportsRgbLighting = true,
                        SupportsProfiles = true,
                        SupportsMacros = true,
                        SupportsAnalogInput = true,
                        SupportsDynamicActuation = true,
                        MaxMacroLength = 512,
                        SupportedLightingModes = new List<LightingMode>
                        {
                            LightingMode.Static,
                            LightingMode.Wave,
                            LightingMode.Reactive,
                            LightingMode.GameSenseBitmap
                        }
                    },
                    LightingZones = new List<LightingZone>
                    {
                        new LightingZone
                        {
                            Id = "keyboard-bitmap",
                            Name = "Keyboard Bitmap",
                            Index = 0,
                            Width = 22,
                            Height = 6,
                            SupportsBitmap = true
                        }
                    }
                },
                new EngineDevice
                {
                    DeviceId = "mock-rival-mouse",
                    DeviceName = "Rival Gaming Mouse",
                    Manufacturer = "SteelSeries",
                    VendorId = "1038",
                    ProductId = "1830",
                    SerialNumber = "MOCK-RIVAL-001",
                    Type = DeviceType.Mouse,
                    ConnectionType = ConnectionType.Usb,
                    IsConnected = true,
                    Firmware = new FirmwareInfo { CurrentVersion = "1.0.0" },
                    Capabilities = new DeviceCapabilities
                    {
                        Flags = EngineCapability.Lighting
                            | EngineCapability.Dpi
                            | EngineCapability.ButtonBindings
                            | EngineCapability.OnboardProfiles,
                        SupportsRgbLighting = true,
                        SupportsProfiles = true,
                        MaxDpi = 18000,
                        PollingRateOptions = new List<int> { 125, 250, 500, 1000 },
                        SupportedLightingModes = new List<LightingMode>
                        {
                            LightingMode.Static,
                            LightingMode.Breathing,
                            LightingMode.Reactive
                        }
                    },
                    LightingZones = new List<LightingZone>
                    {
                        new LightingZone { Id = "logo", Name = "Logo", Index = 0 },
                        new LightingZone { Id = "wheel", Name = "Scroll Wheel", Index = 1 }
                    }
                }
            };

            return Task.FromResult(devices);
        }
    }

    public class SteelSeriesNativeDriver : IEngineDeviceDriver
    {
        public string DriverId => "SteelSeries.NativeHID.Driver";

        public bool CanHandle(EngineDevice device) => string.Equals(device?.VendorId, "1038", StringComparison.OrdinalIgnoreCase);

        public async Task<EngineResult> ApplyLightingAsync(EngineDevice device, PrismScene scene, CancellationToken cancellationToken = default)
        {
            if (!CanHandle(device) || !device.Supports(EngineCapability.Lighting))
                return EngineResult.Fail("Hardware does not support lighting.", "NOT_SUPPORTED");

            var color = scene.Layers.FirstOrDefault()?.PrimaryColor ?? RgbColor.SteelOrange;
            
            // Native Win32/HID logic simulation
            // [ReportID, Cmd, R, G, B, ...]
            byte[] report = new byte[64];
            report[1] = 0x05; 
            report[2] = color.Red;
            report[3] = color.Green;
            report[4] = color.Blue;

            return await Task.FromResult(EngineResult.Ok($"HID Feature Report sent: {color.ToHex()}"));
        }

        public async Task<EngineResult> UpdateBatteryStatusAsync(EngineDevice device, CancellationToken cancellationToken = default)
        {
            if (!device.Capabilities.Supports(EngineCapability.BatteryTelemetry))
                return EngineResult.Fail("No battery telemetry.", "NO_BATTERY");

            device.Battery.Percentage = 84; 
            device.Battery.Status = BatteryStatus.Discharging;
            device.Battery.LastUpdatedUtc = DateTime.UtcNow;

            return await Task.FromResult(EngineResult.Ok("Battery status updated via native HID."));
        }

        public Task<EngineResult> ApplyProfileAsync(EngineDevice device, DeviceProfileSettings settings, CancellationToken cancellationToken = default) => Task.FromResult(EngineResult.Ok($"Applied profile settings to {device.DisplayName}."));

        public Task<EngineResult<DeviceDiagnostics>> ReadDiagnosticsAsync(EngineDevice device, CancellationToken cancellationToken = default)
        {
            var diagnostics = new DeviceDiagnostics
            {
                DeviceId = device.DeviceId,
                IsConnected = device.IsConnected,
                Battery = device.Battery,
                Firmware = device.Firmware,
                SidetoneStable = device.Supports(EngineCapability.Sidetone) ? true : null,
                LatencyMs = device.ConnectionType == ConnectionType.Usb ? 1.0f : 3.5f
            };

            return Task.FromResult(EngineResult<DeviceDiagnostics>.Ok(diagnostics));
        }

        public Task<EngineResult> SetAnalogActuationAsync(EngineDevice device, AnalogActuationSettings settings, CancellationToken cancellationToken = default)
        {
            if (!device.Supports(EngineCapability.DynamicActuation))
            {
                return Task.FromResult(EngineResult.Fail("Device does not support dynamic actuation.", "CAPABILITY_UNSUPPORTED"));
            }

            return Task.FromResult(EngineResult.Ok($"Applied analog actuation to {device.DisplayName}."));
        }

        public Task<EngineResult> CheckFirmwareUpdatesAsync(EngineDevice device, CancellationToken cancellationToken = default)
        {
            device.Firmware.UpdateAvailable = false;
            return Task.FromResult(EngineResult.Ok("Firmware is up to date."));
        }
    }

    public class NullCommunityContentProvider : ICommunityContentProvider
    {
        public Task<IReadOnlyList<EngineProfile>> GetProfilesAsync(string deviceName, int pageSize, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<EngineProfile>>(new List<EngineProfile>());

        public Task<IReadOnlyList<Macro>> GetMacrosAsync(string deviceName, string gameName, int pageSize, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Macro>>(new List<Macro>());

        public Task<EngineResult> ShareProfileAsync(EngineProfile profile, CancellationToken cancellationToken = default) => Task.FromResult(EngineResult.Fail("Community sharing is not configured.", "COMMUNITY_NOT_CONFIGURED"));

        public Task<EngineResult> ShareMacroAsync(Macro macro, CancellationToken cancellationToken = default) => Task.FromResult(EngineResult.Fail("Community sharing is not configured.", "COMMUNITY_NOT_CONFIGURED"));
    }
    #endregion
}
