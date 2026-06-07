#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace EnhancedGG.Sonar
{
    #region Infrastructure
    public enum FeatureTier { Standard, Enhanced, Professional }

    public enum PackageId
    {
        Core,
        Sonar,
        Moments,
        Engine,
        Performance,
        ProfessionalAudioTools
    }

    public class InstallPackage
    {
        public PackageId Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool Required { get; set; }
        public bool SelectedByDefault { get; set; }
        public FeatureTier MinimumTier { get; set; } = FeatureTier.Standard;
        public List<PackageId> Dependencies { get; set; } = new();
    }

    public class PackageCatalog
    {
        public List<InstallPackage> Packages { get; set; } = new();

        public static PackageCatalog CreateDefault() => new PackageCatalog
        {
            Packages = new List<InstallPackage>
                {
                    new InstallPackage
                    {
                        Id = PackageId.Core,
                        Name = "Core",
                        Description = "Base app shell, settings, updater, and shared services.",
                        Required = true,
                        SelectedByDefault = true
                    },
                    new InstallPackage
                    {
                        Id = PackageId.Engine,
                        Name = "Engine",
                        Description = "Device configuration, lighting, macros, HID control, and profiles.",
                        SelectedByDefault = true,
                        Dependencies = new List<PackageId> { PackageId.Core }
                    },
                    new InstallPackage
                    {
                        Id = PackageId.Sonar,
                        Name = "Sonar",
                        Description = "Audio routing, EQ, microphone processing, and GameSense audio hooks.",
                        SelectedByDefault = true,
                        Dependencies = new List<PackageId> { PackageId.Core }
                    },
                    new InstallPackage
                    {
                        Id = PackageId.Moments,
                        Name = "Moments",
                        Description = "Optional capture, replay buffer, and clip library.",
                        SelectedByDefault = false,
                        Dependencies = new List<PackageId> { PackageId.Core }
                    },
                    new InstallPackage
                    {
                        Id = PackageId.Performance,
                        Name = "Performance",
                        Description = "Game-focused performance profiles and diagnostics.",
                        SelectedByDefault = false,
                        Dependencies = new List<PackageId> { PackageId.Core }
                    },
                    new InstallPackage
                    {
                        Id = PackageId.ProfessionalAudioTools,
                        Name = "Professional Audio Tools",
                        Description = "Advanced EQ, dynamics, metering, and routing controls.",
                        SelectedByDefault = false,
                        MinimumTier = FeatureTier.Professional,
                        Dependencies = new List<PackageId> { PackageId.Core, PackageId.Sonar }
                    }
                }
        };

        public IReadOnlyCollection<PackageId> ResolveDependencies(IEnumerable<PackageId> selectedPackages)
        {
            var resolved = new HashSet<PackageId>(selectedPackages ?? Array.Empty<PackageId>());

            foreach (var required in Packages.Where(package => package.Required))
            {
                resolved.Add(required.Id);
            }

            bool changed;
            do
            {
                changed = false;
                foreach (var package in Packages.Where(package => resolved.Contains(package.Id)))
                {
                    foreach (var dependency in package.Dependencies)
                    {
                        changed |= resolved.Add(dependency);
                    }
                }
            }
            while (changed);

            return resolved;
        }
    }

    public class OperationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int StatusCode { get; set; }

        public static OperationResult Ok(string message = "Success", int statusCode = 200) => new OperationResult { Success = true, Message = message, StatusCode = statusCode };

        public static OperationResult Fail(string message, int statusCode = 500) => new OperationResult { Success = false, Message = message, StatusCode = statusCode };
    }

    public class OperationResult<T> : OperationResult
    {
        public T Value { get; set; } = default!;

        public static OperationResult<T> Ok(T value, string message = "Success", int statusCode = 200) => new OperationResult<T>
        {
            Success = true,
            Message = message,
            StatusCode = statusCode,
            Value = value
        };

        public new static OperationResult<T> Fail(string message, int statusCode = 500) => new OperationResult<T>
        {
            Success = false,
            Message = message,
            StatusCode = statusCode,
            Value = default!
        };
    }
    #endregion

    #region Audio Models
    public enum FilterType { HighPass, LowPass, BandPass, Peaking, HighShelf, LowShelf, AllPass }
    public enum EQQualityLevel { Standard, Enhanced, Professional, Extreme }
    public enum EQResponseType { Linear, SharpStepped, SmoothBezier }
    public enum PresetCategory { Flat, Gaming, Streaming, Podcast, Music, VoiceChat, Custom }
    public enum KneeType { Hard, Soft }
    public enum SpectrumDisplayMode { Linear, Logarithmic, Smooth, Peak, RMS, Octave, AverageHold }
    public enum LimiterStyle { Transparent, Punchy, Aggressive, Brickwall, SoftClip }
    public enum DeEsserMode { Gentle, Medium, Aggressive }
    public enum VoiceEQPreset { Flat, Podcast, Streaming, Gaming, CallCenter, Radio, ASMR }
    public enum BusLinkingMode { Independent, ProportionalInverse, ExclusiveCrossfade, Parallel }
    public enum BalanceCurveType { Linear, Logarithmic, Exponential, Custom }
    public enum CurveDisplayMode { Linear, Smooth, Sharp }
    public enum FrequencyScale { Linear, Logarithmic }
    public enum GainScale { Linear, Logarithmic }

    public class ProfessionalParametricEQConfig
    {
        [JsonPropertyName("id")] public string ConfigurationId { get; set; } = Guid.NewGuid().ToString("N");
        [JsonPropertyName("name")] public string PresetName { get; set; } = string.Empty;
        [JsonPropertyName("description")] public string Description { get; set; } = string.Empty;
        [JsonPropertyName("eqBands")] public List<SVFTPTEQBand> EQBands { get; set; } = new();
        [JsonPropertyName("eqQuality")] public EQQualityLevel QualityLevel { get; set; } = EQQualityLevel.Professional;
        [JsonPropertyName("responseType")] public EQResponseType ResponseType { get; set; } = EQResponseType.SmoothBezier;
        [JsonPropertyName("compressorSettings")] public CompressorSettings Compressor { get; set; } = new();
        [JsonPropertyName("expanderSettings")] public ExpanderSettings Expander { get; set; } = new();
        [JsonPropertyName("limiterSettings")] public LimiterSettings Limiter { get; set; } = new();
        [JsonPropertyName("spectrumAnalyzer")] public SpectrumAnalyzerConfig SpectrumAnalyzer { get; set; } = new();
        [JsonPropertyName("makeupGain")] public float MakeupGain { get; set; }
        [JsonPropertyName("dryWetMix")] public float DryWetMix { get; set; } = 1.0f;
        [JsonPropertyName("enabled")] public bool IsEnabled { get; set; } = true;
        [JsonPropertyName("presetCategory")] public PresetCategory Category { get; set; } = PresetCategory.Custom;
    }

    public class SVFTPTEQBand
    {
        [JsonPropertyName("bandId")] public int BandId { get; set; }
        [JsonPropertyName("filterType")] public FilterType Type { get; set; }
        [JsonPropertyName("centerFrequency")] public float CenterFrequency { get; set; }
        [JsonPropertyName("gain")] public float Gain { get; set; }
        [JsonPropertyName("qFactor")] public float QFactor { get; set; } = 1f;
        [JsonPropertyName("enabled")] public bool IsEnabled { get; set; } = true;

        public float GetBandwidth() => QFactor <= 0f ? 0f : 1f / QFactor;
    }

    public class CompressorSettings
    {
        [JsonPropertyName("enabled")] public bool Enabled { get; set; } = true;
        [JsonPropertyName("threshold")] public float Threshold { get; set; } = -20f;
        [JsonPropertyName("ratio")] public float Ratio { get; set; } = 4f;
        [JsonPropertyName("attack")] public float AttackMs { get; set; } = 10f;
        [JsonPropertyName("release")] public float ReleaseMs { get; set; } = 100f;
        [JsonPropertyName("makeupGain")] public float MakeupGain { get; set; }
        [JsonPropertyName("kneeType")] public KneeType Knee { get; set; } = KneeType.Soft;
        [JsonPropertyName("kneeWidth")] public float KneeWidth { get; set; } = 6f;
        [JsonPropertyName("lookahead")] public float LookaheadMs { get; set; } = 5f;
        [JsonPropertyName("autoMakeupGain")] public bool AutoMakeupGain { get; set; } = true;
        [JsonPropertyName("sidechain")] public SidechainSettings Sidechain { get; set; } = new();
        [JsonPropertyName("mix")] public float DryWetMix { get; set; } = 1.0f;
    }

    public class ExpanderSettings
    {
        [JsonPropertyName("enabled")] public bool Enabled { get; set; }
        [JsonPropertyName("threshold")] public float Threshold { get; set; } = -40f;
        [JsonPropertyName("range")] public float Range { get; set; } = -80f;
        [JsonPropertyName("attack")] public float AttackMs { get; set; } = 5f;
        [JsonPropertyName("release")] public float ReleaseMs { get; set; } = 100f;
        [JsonPropertyName("hold")] public float HoldMs { get; set; } = 50f;
        [JsonPropertyName("ratio")] public float Ratio { get; set; } = 4f;
    }

    public class LimiterSettings
    {
        [JsonPropertyName("enabled")] public bool Enabled { get; set; } = true;
        [JsonPropertyName("ceiling")] public float Ceiling { get; set; } = -1f;
        [JsonPropertyName("lookahead")] public float LookaheadMs { get; set; } = 5f;
        [JsonPropertyName("release")] public float ReleaseMs { get; set; } = 50f;
        [JsonPropertyName("truePeakMode")] public bool UseTruePeak { get; set; } = true;
        [JsonPropertyName("linkStereo")] public bool LinkStereoChannels { get; set; } = true;
        [JsonPropertyName("style")] public LimiterStyle Style { get; set; } = LimiterStyle.Transparent;
    }

    public class SpectrumAnalyzerConfig
    {
        [JsonPropertyName("enabled")] public bool Enabled { get; set; } = true;
        [JsonPropertyName("displayMode")] public SpectrumDisplayMode DisplayMode { get; set; } = SpectrumDisplayMode.Logarithmic;
        [JsonPropertyName("fftSize")] public int FFTSize { get; set; } = 8192;
        [JsonPropertyName("smoothingFactor")] public float SmoothingFactor { get; set; } = 0.85f;
        [JsonPropertyName("peakHold")] public float PeakHoldMs { get; set; } = 2000f;
    }

    public class SidechainSettings
    {
        [JsonPropertyName("enabled")] public bool Enabled { get; set; }
        [JsonPropertyName("highPassFreq")] public float HighPassFrequency { get; set; } = 80f;
        [JsonPropertyName("lowPassFreq")] public float LowPassFrequency { get; set; } = 12000f;
        [JsonPropertyName("listen")] public bool ListenToSidechain { get; set; }
    }
    #endregion

    #region Microphone Configuration
    public enum MicrophonePresetType { Streaming, Podcast, Gaming, CallCenter, VoiceChat, Custom }

    public class MicrophoneConfig
    {
        [JsonPropertyName("id")] public string ConfigId { get; set; } = Guid.NewGuid().ToString("N");
        [JsonPropertyName("name")] public string PresetName { get; set; } = string.Empty;
        [JsonPropertyName("description")] public string Description { get; set; } = string.Empty;
        [JsonPropertyName("inputSource")] public InputSourceSettings InputSource { get; set; } = new();
        [JsonPropertyName("noiseGate")] public NoiseGateSettings NoiseGate { get; set; } = new();
        [JsonPropertyName("deEsser")] public DeEsserSettings DeEsser { get; set; } = new();
        [JsonPropertyName("microphone")] public MicrophoneEQSettings MicEQ { get; set; } = new();
        [JsonPropertyName("compressor")] public MicrophoneCompressorSettings Compressor { get; set; } = new();
        [JsonPropertyName("limiter")] public LimiterSettings Limiter { get; set; } = new();
        [JsonPropertyName("dualBusLinking")] public DualBusLinkingSettings DualBusLinking { get; set; } = new();
        [JsonPropertyName("outputRouting")] public OutputRoutingSettings OutputRouting { get; set; } = new();
        [JsonPropertyName("makeupGain")] public float MakeupGain { get; set; }
        [JsonPropertyName("enabled")] public bool Enabled { get; set; } = true;
    }

    public class InputSourceSettings
    {
        [JsonPropertyName("inputDevice")] public string InputDeviceId { get; set; } = "default";
        [JsonPropertyName("inputLevel")] public float InputGain { get; set; }
        [JsonPropertyName("sampleRate")] public int SampleRate { get; set; } = 48000;
        [JsonPropertyName("channels")] public int Channels { get; set; } = 1;
        [JsonPropertyName("bitDepth")] public int BitDepth { get; set; } = 24;
        [JsonPropertyName("phantom")] public bool PhantomPower { get; set; }
        [JsonPropertyName("padding")] public float PadGain { get; set; }
    }

    public class NoiseGateSettings
    {
        [JsonPropertyName("enabled")] public bool Enabled { get; set; } = true;
        [JsonPropertyName("threshold")] public float Threshold { get; set; } = -40f;
        [JsonPropertyName("range")] public float Range { get; set; } = -80f;
        [JsonPropertyName("attack")] public float AttackMs { get; set; } = 3f;
        [JsonPropertyName("release")] public float ReleaseMs { get; set; } = 125f;
        [JsonPropertyName("hold")] public float HoldMs { get; set; } = 20f;
        [JsonPropertyName("lookAhead")] public float LookAheadMs { get; set; } = 2f;
    }

    public class DeEsserSettings
    {
        [JsonPropertyName("enabled")] public bool Enabled { get; set; }
        [JsonPropertyName("mode")] public DeEsserMode Mode { get; set; } = DeEsserMode.Gentle;
        [JsonPropertyName("frequency")] public float CenterFrequency { get; set; } = 6000f;
        [JsonPropertyName("bandwidth")] public float BandwidthOctaves { get; set; } = 1.5f;
        [JsonPropertyName("threshold")] public float Threshold { get; set; } = -20f;
        [JsonPropertyName("ratio")] public float Ratio { get; set; } = 4f;
        [JsonPropertyName("attack")] public float AttackMs { get; set; } = 10f;
        [JsonPropertyName("release")] public float ReleaseMs { get; set; } = 100f;
        [JsonPropertyName("mix")] public float DryWetMix { get; set; } = 1.0f;
    }

    public class MicrophoneEQSettings
    {
        [JsonPropertyName("enabled")] public bool Enabled { get; set; } = true;
        [JsonPropertyName("preset")] public VoiceEQPreset Preset { get; set; } = VoiceEQPreset.Podcast;
        [JsonPropertyName("bassFrequency")] public float BassFrequency { get; set; } = 100f;
        [JsonPropertyName("bassGain")] public float BassGain { get; set; } = -2f;
        [JsonPropertyName("presenceFrequency")] public float PresenceFrequency { get; set; } = 3000f;
        [JsonPropertyName("presenceGain")] public float PresenceGain { get; set; } = 3f;
        [JsonPropertyName("presenceQ")] public float PresenceQ { get; set; } = 1.5f;
        [JsonPropertyName("airFrequency")] public float AirFrequency { get; set; } = 8000f;
        [JsonPropertyName("airGain")] public float AirGain { get; set; } = 1.5f;
        [JsonPropertyName("lowPass")] public float LowPassFrequency { get; set; } = 14000f;
    }

    public class MicrophoneCompressorSettings
    {
        [JsonPropertyName("enabled")] public bool Enabled { get; set; } = true;
        [JsonPropertyName("threshold")] public float Threshold { get; set; } = -18f;
        [JsonPropertyName("ratio")] public float Ratio { get; set; } = 3f;
        [JsonPropertyName("attack")] public float AttackMs { get; set; } = 5f;
        [JsonPropertyName("release")] public float ReleaseMs { get; set; } = 100f;
        [JsonPropertyName("makeupGain")] public float MakeupGain { get; set; } = 4f;
        [JsonPropertyName("knee")] public KneeType KneeType { get; set; } = KneeType.Soft;
    }

    public class DualBusLinkingSettings
    {
        [JsonPropertyName("enabled")] public bool Enabled { get; set; } = true;
        [JsonPropertyName("linkingMode")] public BusLinkingMode LinkingMode { get; set; } = BusLinkingMode.ProportionalInverse;
        [JsonPropertyName("masterBalance")] public float MasterBalance { get; set; } = 50f;
        [JsonPropertyName("primaryBusName")] public string PrimaryBusName { get; set; } = "Chat";
        [JsonPropertyName("primaryBusMinGain")] public float PrimaryBusMinGain { get; set; } = -80f;
        [JsonPropertyName("primaryBusMaxGain")] public float PrimaryBusMaxGain { get; set; }
        [JsonPropertyName("secondaryBusName")] public string SecondaryBusName { get; set; } = "Game";
        [JsonPropertyName("secondaryBusMinGain")] public float SecondaryBusMinGain { get; set; } = -80f;
        [JsonPropertyName("secondaryBusMaxGain")] public float SecondaryBusMaxGain { get; set; }
        [JsonPropertyName("curveType")] public BalanceCurveType CurveType { get; set; } = BalanceCurveType.Logarithmic;
        [JsonPropertyName("smoothing")] public float SmoothingFactor { get; set; } = 0.95f;
        [JsonPropertyName("crossfadeMode")] public bool CrossfadeMode { get; set; }
    }

    public class OutputRoutingSettings
    {
        [JsonPropertyName("streamOutputBus")] public string StreamOutputBus { get; set; } = "OBS_Mic";
        [JsonPropertyName("chatOutputBus")] public string ChatOutputBus { get; set; } = "Discord";
        [JsonPropertyName("monitorOutputBus")] public string MonitorOutputBus { get; set; } = "Monitor";
        [JsonPropertyName("monitoringEnabled")] public bool MonitoringEnabled { get; set; } = true;
        [JsonPropertyName("monitorGain")] public float MonitorGain { get; set; } = -12f;
        [JsonPropertyName("latencyMs")] public float LatencyMs { get; set; } = 5f;
    }
    #endregion

    #region Native GameSense Bridge
    public enum GameSenseEventType
    {
        Unknown,
        GameMetadata,
        RegisterGameEvent,
        BindGameEvent,
        GameEvent,
        RemoveGame
    }

    public class GameSenseEventEnvelope
    {
        public GameSenseEventType Type { get; set; }
        public string Path { get; set; } = string.Empty;
        public string RawJson { get; set; } = string.Empty;
        public JsonElement Json { get; set; }
        public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;
    }

    public interface IGameSenseEventHandler
    {
        Task<OperationResult> HandleAsync(GameSenseEventEnvelope gameSenseEvent, CancellationToken cancellationToken = default);
    }

    [Obsolete("Use GameSenseClient instead. Running a local GameSense server can conflict with the real SteelSeries GG service.")]
    public class NativeGameSenseHttpServer : IDisposable
    {
        private readonly HttpListener _listener = new();
        private readonly IGameSenseEventHandler _handler;
        private readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };
        private CancellationTokenSource? _cts;
        private Task? _listenerTask;
        private bool _disposed;

        public NativeGameSenseHttpServer(string prefix, IGameSenseEventHandler handler)
        {
            if (string.IsNullOrWhiteSpace(prefix)) throw new ArgumentException("Prefix is required.", nameof(prefix));
            _handler = handler ?? throw new ArgumentNullException(nameof(handler));
            _listener.Prefixes.Add(prefix.EndsWith("/") ? prefix : prefix + "/");
        }

        public OperationResult Start()
        {
            ThrowIfDisposed();
            if (_listener.IsListening) return OperationResult.Ok("GameSense server is already running.");

            try
            {
                _cts = new CancellationTokenSource();
                _listener.Start();
                _listenerTask = Task.Run(() => ListenLoopAsync(_cts.Token));
                return OperationResult.Ok("Native GameSense HTTP server started.");
            }
            catch (HttpListenerException ex)
            {
                return OperationResult.Fail($"Failed to start GameSense listener: {ex.Message}", ex.ErrorCode);
            }
            catch (Exception ex)
            {
                return OperationResult.Fail($"Failed to start GameSense listener: {ex.Message}");
            }
        }

        public async Task StopAsync()
        {
            if (!_listener.IsListening) return;

            _cts?.Cancel();
            _listener.Stop();

            if (_listenerTask != null)
            {
                try { await _listenerTask; }
                catch (OperationCanceledException) { }
                catch (ObjectDisposedException) { }
                catch (HttpListenerException) { }
            }
        }

        private async Task ListenLoopAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested && _listener.IsListening)
            {
                HttpListenerContext context;
                try
                {
                    context = await _listener.GetContextAsync();
                }
                catch when (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                _ = Task.Run(() => ProcessRequestAsync(context, cancellationToken), cancellationToken);
            }
        }

        private async Task ProcessRequestAsync(HttpListenerContext context, CancellationToken cancellationToken)
        {
            try
            {
                string body;
                using (var reader = new System.IO.StreamReader(context.Request.InputStream, context.Request.ContentEncoding))
                {
                    body = await reader.ReadToEndAsync();
                }

                using var json = string.IsNullOrWhiteSpace(body)
                    ? JsonDocument.Parse("{}")
                    : JsonDocument.Parse(body);

                var envelope = new GameSenseEventEnvelope
                {
                    Type = ResolveEventType(context.Request.Url?.AbsolutePath ?? "/"),
                    Path = context.Request.Url?.AbsolutePath ?? "/",
                    RawJson = body,
                    Json = json.RootElement.Clone()
                };

                var result = await _handler.HandleAsync(envelope, cancellationToken);
                int errorStatusCode = result.StatusCode >= 400 ? result.StatusCode : 500;
                await WriteJsonResponseAsync(context.Response, result.Success ? 200 : errorStatusCode, new
                {
                    success = result.Success,
                    message = result.Message
                });
            }
            catch (JsonException ex)
            {
                await WriteJsonResponseAsync(context.Response, 400, new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                await WriteJsonResponseAsync(context.Response, 500, new { success = false, message = ex.Message });
            }
        }

        private static GameSenseEventType ResolveEventType(string path)
        {
            string normalized = path?.Trim('/').ToLowerInvariant() ?? string.Empty;
            return normalized switch
            {
                "game_metadata" => GameSenseEventType.GameMetadata,
                "register_game_event" => GameSenseEventType.RegisterGameEvent,
                "bind_game_event" => GameSenseEventType.BindGameEvent,
                "game_event" => GameSenseEventType.GameEvent,
                "remove_game" => GameSenseEventType.RemoveGame,
                _ => GameSenseEventType.Unknown
            };
        }

        private async Task WriteJsonResponseAsync(HttpListenerResponse response, int statusCode, object payload)
        {
            response.StatusCode = Math.Clamp(statusCode, 100, 599);
            response.ContentType = "application/json";
            byte[] bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload, _jsonOptions));
            response.ContentLength64 = bytes.Length;
            await response.OutputStream.WriteAsync(bytes, 0, bytes.Length);
            response.OutputStream.Close();
        }

        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(NativeGameSenseHttpServer));
        }

        public void Dispose()
        {
            if (_disposed) return;
            _cts?.Cancel();
            if (_listener.IsListening) _listener.Stop();
            _listener.Close();
            _cts?.Dispose();
            _disposed = true;
        }
    }

    public class GameSenseClient : IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly bool _ownsHttpClient;
        private readonly string[] _corePropsPaths;
        private Uri? _cachedBaseUri;

        public GameSenseClient(HttpClient? httpClient = null, IEnumerable<string>? corePropsPaths = null)
        {
            _httpClient = httpClient ?? new HttpClient();
            _ownsHttpClient = httpClient == null;
            _corePropsPaths = (corePropsPaths ?? GetDefaultCorePropsPaths()).ToArray();
        }

        public Task<OperationResult> SendGameMetadataAsync(string game, string displayName, string developer, CancellationToken cancellationToken = default)
        {
            return PostAsync("game_metadata", new
            {
                game,
                game_display_name = displayName,
                developer
            }, cancellationToken);
        }

        public Task<OperationResult> SendGameEventAsync(string game, string eventName, int value, CancellationToken cancellationToken = default)
        {
            return PostAsync("game_event", new
            {
                game,
                @event = eventName,
                data = new { value }
            }, cancellationToken);
        }

        public Task<OperationResult> RemoveGameAsync(string game, CancellationToken cancellationToken = default)
        {
            return PostAsync("remove_game", new { game }, cancellationToken);
        }

        private async Task<OperationResult> PostAsync(string endpoint, object payload, CancellationToken cancellationToken)
        {
            var baseUriResult = TryResolveBaseUri();
            if (!baseUriResult.Success) return OperationResult.Fail(baseUriResult.Message, baseUriResult.StatusCode);

            try
            {
                var url = new Uri(baseUriResult.Value, endpoint);
                string json = JsonSerializer.Serialize(payload);
                using var content = new StringContent(json, Encoding.UTF8, "application/json");
                using var response = await _httpClient.PostAsync(url, content, cancellationToken);
                return response.IsSuccessStatusCode
                    ? OperationResult.Ok($"GameSense request sent to {endpoint}.")
                    : OperationResult.Fail($"GameSense request failed: {(int)response.StatusCode} {response.ReasonPhrase}", (int)response.StatusCode);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                return OperationResult.Fail(ex.Message, 502);
            }
        }

        private OperationResult<Uri> TryResolveBaseUri()
        {
            if (_cachedBaseUri != null) return OperationResult<Uri>.Ok(_cachedBaseUri);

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
                    return OperationResult<Uri>.Ok(_cachedBaseUri);
                }
                catch (Exception ex) when (ex is IOException or JsonException or UriFormatException)
                {
                    return OperationResult<Uri>.Fail($"Failed to read GameSense discovery file: {ex.Message}", 500);
                }
            }

            return OperationResult<Uri>.Fail("SteelSeries GameSense discovery file was not found. Start GG/Sonar first, or disable GameSense integration.", 404);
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

    #region Direct HID Abstraction
    public class HidDeviceInfo
    {
        public string DevicePath { get; set; } = string.Empty;
        public int VendorId { get; set; }
        public int ProductId { get; set; }
        public string SerialNumber { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
    }

    public class HidReport
    {
        public byte ReportId { get; set; }
        public byte[] Data { get; set; } = Array.Empty<byte>();
    }

    public interface IHidTransport : IDisposable
    {
        Task<IReadOnlyList<HidDeviceInfo>> EnumerateAsync(int? vendorId = null, int? productId = null, CancellationToken cancellationToken = default);
        Task<OperationResult> OpenAsync(HidDeviceInfo device, CancellationToken cancellationToken = default);
        Task<OperationResult> WriteFeatureReportAsync(HidReport report, CancellationToken cancellationToken = default);
        Task<OperationResult<HidReport>> ReadFeatureReportAsync(byte reportId, int length, CancellationToken cancellationToken = default);
        Task CloseAsync();
    }

    public class NullHidTransport : IHidTransport
    {
        public Task<IReadOnlyList<HidDeviceInfo>> EnumerateAsync(int? vendorId = null, int? productId = null, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<HidDeviceInfo>>(new List<HidDeviceInfo>());

        public Task<OperationResult> OpenAsync(HidDeviceInfo device, CancellationToken cancellationToken = default) => Task.FromResult(OperationResult.Fail("No native HID transport is configured.", 501));

        public Task<OperationResult> WriteFeatureReportAsync(HidReport report, CancellationToken cancellationToken = default) => Task.FromResult(OperationResult.Fail("No native HID transport is configured.", 501));

        public Task<OperationResult<HidReport>> ReadFeatureReportAsync(byte reportId, int length, CancellationToken cancellationToken = default) => Task.FromResult(OperationResult<HidReport>.Fail("No native HID transport is configured.", 501));

        public Task CloseAsync() => Task.CompletedTask;

        public void Dispose() { }
    }

    public class DirectHidController
    {
        private readonly IHidTransport _transport;

        public DirectHidController(IHidTransport transport)
        {
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        public Task<IReadOnlyList<HidDeviceInfo>> FindSteelSeriesDevicesAsync(CancellationToken cancellationToken = default) => _transport.EnumerateAsync(0x1038, null, cancellationToken);

        public async Task<OperationResult> SendFeatureReportAsync(HidDeviceInfo device, byte reportId, byte[] data, CancellationToken cancellationToken = default)
        {
            if (device == null) return OperationResult.Fail("HID device is required.", 400);
            if (data == null) return OperationResult.Fail("HID report data is required.", 400);

            var openResult = await _transport.OpenAsync(device, cancellationToken);
            if (!openResult.Success) return openResult;

            try
            {
                return await _transport.WriteFeatureReportAsync(new HidReport
                {
                    ReportId = reportId,
                    Data = data
                }, cancellationToken);
            }
            finally
            {
                await _transport.CloseAsync();
            }
        }
    }
    #endregion

    #region Professional DSP Components (BiQuad / IIR)
    /// <summary>
    /// Professional BiQuad Filter Implementation (IIR).
    /// Based on Robert Bristow-Johnson's Audio EQ Cookbook formulas.
    /// </summary>
    public class BiQuadFilter
    {
        private double _a0, _a1, _a2, _b1, _b2;
        private double _z1, _z2;

        public bool IsEnabled { get; set; } = true;

        public void UpdateCoefficients(FilterType type, float sampleRate, float frequency, float qFactor, float gainDb)
        {
            double fs = Math.Max(1, sampleRate);
            double f0 = Math.Clamp(frequency, 10f, (float)fs / 2f - 1f);
            double q = Math.Max(0.01, qFactor);
            double a = Math.Pow(10, gainDb / 40.0);

            double w0 = 2.0 * Math.PI * f0 / fs;
            double cosW0 = Math.Cos(w0);
            double sinW0 = Math.Sin(w0);
            double alpha = sinW0 / (2.0 * q);

            double b0 = 1, b1 = 0, b2 = 0, a0 = 1, a1 = 0, a2 = 0;

            switch (type)
            {
                case FilterType.Peaking:
                    b0 = 1.0 + alpha * a;
                    b1 = -2.0 * cosW0;
                    b2 = 1.0 - alpha * a;
                    a0 = 1.0 + alpha / a;
                    a1 = -2.0 * cosW0;
                    a2 = 1.0 - alpha / a;
                    break;
                case FilterType.HighPass:
                    b0 = (1.0 + cosW0) / 2.0;
                    b1 = -(1.0 + cosW0);
                    b2 = (1.0 + cosW0) / 2.0;
                    a0 = 1.0 + alpha;
                    a1 = -2.0 * cosW0;
                    a2 = 1.0 - alpha;
                    break;
                case FilterType.LowPass:
                    b0 = (1.0 - cosW0) / 2.0;
                    b1 = 1.0 - cosW0;
                    b2 = (1.0 - cosW0) / 2.0;
                    a0 = 1.0 + alpha;
                    a1 = -2.0 * cosW0;
                    a2 = 1.0 - alpha;
                    break;
                case FilterType.HighShelf:
                    b0 = a * ((a + 1.0) + (a - 1.0) * cosW0 + 2.0 * Math.Sqrt(a) * alpha);
                    b1 = -2.0 * a * ((a - 1.0) + (a + 1.0) * cosW0);
                    b2 = a * ((a + 1.0) + (a - 1.0) * cosW0 - 2.0 * Math.Sqrt(a) * alpha);
                    a0 = (a + 1.0) - (a - 1.0) * cosW0 + 2.0 * Math.Sqrt(a) * alpha;
                    a1 = 2.0 * ((a - 1.0) - (a + 1.0) * cosW0);
                    a2 = (a + 1.0) - (a - 1.0) * cosW0 - 2.0 * Math.Sqrt(a) * alpha;
                    break;
                case FilterType.LowShelf:
                    b0 = a * ((a + 1.0) - (a - 1.0) * cosW0 + 2.0 * Math.Sqrt(a) * alpha);
                    b1 = 2.0 * a * ((a - 1.0) - (a + 1.0) * cosW0);
                    b2 = a * ((a + 1.0) - (a - 1.0) * cosW0 - 2.0 * Math.Sqrt(a) * alpha);
                    a0 = (a + 1.0) + (a - 1.0) * cosW0 + 2.0 * Math.Sqrt(a) * alpha;
                    a1 = -2.0 * ((a - 1.0) + (a + 1.0) * cosW0);
                    a2 = (a + 1.0) + (a - 1.0) * cosW0 - 2.0 * Math.Sqrt(a) * alpha;
                    break;
            }

            _a0 = b0 / a0; _a1 = b1 / a0; _a2 = b2 / a0;
            _b1 = a1 / a0; _b2 = a2 / a0;
        }

        public void Process(float[] buffer)
        {
            if (!IsEnabled) return;
            for (int i = 0; i < buffer.Length; i++)
            {
                double input = buffer[i];
                double output = input * _a0 + _z1;
                _z1 = input * _a1 + _z2 - _b1 * output;
                _z2 = input * _a2 - _b2 * output;

                // Anti-Denormal
                if (Math.Abs(_z1) < 1e-15) _z1 = 0;
                if (Math.Abs(_z2) < 1e-15) _z2 = 0;

                buffer[i] = (float)output;
            }
        }

        public void Reset() => _z1 = _z2 = 0;
    }

    public class MultiBandEqualizer
    {
        private readonly List<BiQuadFilter> _bands = new();
        private float _sampleRate = 48000f;

        public void UpdateFromConfig(ProfessionalParametricEQConfig config, float sampleRate)
        {
            _sampleRate = sampleRate;
            while (_bands.Count < config.EQBands.Count) _bands.Add(new BiQuadFilter());
            while (_bands.Count > config.EQBands.Count) _bands.RemoveAt(_bands.Count - 1);

            for (int i = 0; i < config.EQBands.Count; i++)
            {
                var band = config.EQBands[i];
                _bands[i].IsEnabled = band.IsEnabled;
                _bands[i].UpdateCoefficients(band.Type, _sampleRate, band.CenterFrequency, band.QFactor, band.Gain);
            }
        }

        public void Process(float[] buffer) { foreach (var band in _bands) band.Process(buffer); }
    }

    /// <summary>
    /// Real-time FFT Analysis system with windowing and smoothing.
    /// Inspired by professional DAW spectrum analyzers.
    /// </summary>
    public class SpectrumAnalyzer
    {
        private readonly int _fftSize;
        private readonly float[] _window;
        private readonly Complex[] _fftBuffer;
        private readonly float[] _magnitudes;
        private readonly float[] _smoothedMagnitudes;
        private const float SmoothingFactor = 0.8f; // For visual fluidity

        public SpectrumAnalyzer(int fftSize = 2048)
        {
            _fftSize = fftSize;
            _window = new float[fftSize];
            _fftBuffer = new Complex[fftSize];
            _magnitudes = new float[fftSize / 2];
            _smoothedMagnitudes = new float[fftSize / 2];

            // Pre-calculate Hann Window
            for (int i = 0; i < fftSize; i++)
            {
                _window[i] = 0.5f * (1f - (float)Math.Cos(2 * Math.PI * i / (fftSize - 1)));
            }
        }

        public float[] Analyze(float[] samples)
        {
            int count = Math.Min(samples.Length, _fftSize);
            
            // Apply window and fill buffer
            for (int i = 0; i < count; i++)
            {
                _fftBuffer[i] = new Complex(samples[i] * _window[i], 0);
            }
            // Zero padding if necessary
            for (int i = count; i < _fftSize; i++) _fftBuffer[i] = Complex.Zero;

            // Execute FFT (Iterative Cooley-Tukey)
            PerformFFT(_fftBuffer);

            // Calculate Magnitudes (dB scale normalized 0..1)
            for (int i = 0; i < _fftSize / 2; i++)
            {
                float mag = (float)_fftBuffer[i].Magnitude;
                float db = 20f * (float)Math.Log10(Math.Max(mag, 1e-6f));
                
                // Normalize dB range (-60dB to 0dB) to 0.0 to 1.0
                float normalized = Math.Clamp((db + 60f) / 60f, 0f, 1f);
                
                // Apply temporal smoothing
                _smoothedMagnitudes[i] = (normalized * (1f - SmoothingFactor)) + (_smoothedMagnitudes[i] * SmoothingFactor);
            }

            return _smoothedMagnitudes;
        }

        private void PerformFFT(Complex[] data)
        {
            int n = data.Length;
            // Bit-reversal permutation
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j) (data[i], data[j]) = (data[j], data[i]);
            }

            // Butterfly computations
            for (int len = 2; len <= n; len <<= 1)
            {
                double ang = 2 * Math.PI / len;
                Complex wlen = new Complex(Math.Cos(ang), Math.Sin(ang));
                for (int i = 0; i < n; i += len)
                {
                    Complex w = new Complex(1, 0);
                    for (int j = 0; j < len / 2; j++)
                    {
                        Complex u = data[i + j];
                        Complex v = data[i + j + len / 2] * w;
                        data[i + j] = u + v;
                        data[i + j + len / 2] = u - v;
                        w *= wlen;
                    }
                }
            }
        }

        public int GetBinFromFrequency(float frequency, float sampleRate)
        {
            return (int)Math.Clamp(frequency * _fftSize / sampleRate, 0, _fftSize / 2 - 1);
        }
    }
    #endregion

    #region Microphone Processing
    public class MicrophoneDeviceInfo
    {
        public string DeviceId { get; set; } = string.Empty;
        public string FriendlyName { get; set; } = string.Empty;
        public int SampleRate { get; set; } = 48000;
        public int Channels { get; set; } = 1;
        public bool IsDefault { get; set; }
    }

    public interface IMicrophoneDeviceProvider
    {
        List<MicrophoneDeviceInfo> EnumerateInputDevices();
    }

    public class NullMicrophoneDeviceProvider : IMicrophoneDeviceProvider
    {
        public List<MicrophoneDeviceInfo> EnumerateInputDevices() => new List<MicrophoneDeviceInfo>
            {
                new MicrophoneDeviceInfo
                {
                    DeviceId = "default",
                    FriendlyName = "Default Microphone",
                    IsDefault = true
                }
            };
    }

    public class RealtimeMeterInformation
    {
        [JsonPropertyName("inputPeak")] public float InputPeakLevel { get; set; }
        [JsonPropertyName("rmsLevel")] public float RmsLevel { get; set; }
        [JsonPropertyName("headroom")] public float Headroom { get; set; }
        [JsonPropertyName("gateActive")] public bool GateActive { get; set; }
        [JsonPropertyName("compressorGainReduction")] public float CompressorGainReduction { get; set; }
        [JsonPropertyName("frequencyMagnitudes")] public float[] FrequencyMagnitudes { get; set; } = Array.Empty<float>();
    }

    public class MeterUpdateEventArgs : EventArgs
    {
        public RealtimeMeterInformation MeterInfo { get; set; } = new();
    }

    public class ProfessionalMicrophoneProcessor
    {
        private readonly IMicrophoneDeviceProvider _deviceProvider;
        private readonly RealtimeMeterInformation _meterInfo = new();
        private MicrophoneConfig _config = new();
        private float _sampleRate = 48000f;

        private float _highPassFiltered;
        private float _highPassPrevious;
        private float _gateEnvelope = 1f;
        private float _compressorGain = 1f;
        private float _deEsserDetector;
        private readonly SpectrumAnalyzer _analyzer = new(2048);
        private readonly float[] _analysisBuffer = new float[2048];
        private int _analysisBufferPtr;
        private readonly BiQuadFilter highPassFilter = new();
        private readonly MultiBandEqualizer equalizer = new();

        public event EventHandler<MeterUpdateEventArgs>? MeterUpdated;

        public ProfessionalMicrophoneProcessor(IMicrophoneDeviceProvider? deviceProvider = null)
        {
            _deviceProvider = deviceProvider ?? new NullMicrophoneDeviceProvider();
            SetSampleRate(_config.InputSource.SampleRate);
        }

        public void LoadPreset(MicrophonePresetType preset)
        {
            _config = preset switch
            {
                MicrophonePresetType.Streaming => SonarPresetFactory.CreateStreamingPreset(),
                MicrophonePresetType.Podcast => SonarPresetFactory.CreateProfessionalVoicePreset(),
                MicrophonePresetType.Gaming => SonarPresetFactory.CreateCompetitiveVoicePreset(),
                MicrophonePresetType.VoiceChat => SonarPresetFactory.CreateVoiceChatPreset(),
                _ => new MicrophoneConfig()
            };

            SetSampleRate(_config.InputSource.SampleRate);
            ResetProcessingState();
            
            // Initialize Professional EQ Cascade
            var eqConfig = SonarPresetFactory.CreateCompetitiveGamingEqPreset(); 
            equalizer.UpdateFromConfig(eqConfig, _sampleRate);
            highPassFilter.UpdateCoefficients(FilterType.HighPass, _sampleRate, 80f, 0.707f, 0f);
        }

        public void LoadConfig(MicrophoneConfig config)
        {
            _config = config ?? new MicrophoneConfig();
            SetSampleRate(_config.InputSource.SampleRate);
            ResetProcessingState();
        }

        public void ProcessAudioBlock(float[] inputSamples, float[] outputBuffer)
        {
            if (inputSamples == null) throw new ArgumentNullException(nameof(inputSamples));
            if (outputBuffer == null) throw new ArgumentNullException(nameof(outputBuffer));

            if (!_config.Enabled)
            {
                CopyToOutput(inputSamples, outputBuffer);
                return;
            }

            UpdateMetering(inputSamples);
            ApplyInputGain(inputSamples, _config.InputSource.InputGain + _config.InputSource.PadGain);
            
            // Analysis: Feed the analysis buffer for FFT
            for(int i = 0; i < inputSamples.Length; i++)
            {
                _analysisBuffer[_analysisBufferPtr++] = inputSamples[i];
                if (_analysisBufferPtr >= _analysisBuffer.Length)
                {
                    _meterInfo.FrequencyMagnitudes = _analyzer.Analyze(_analysisBuffer);
                    _analysisBufferPtr = 0;
                }
            }

            highPassFilter.Process(inputSamples);

            if (_config.NoiseGate.Enabled) ApplyNoiseGate(inputSamples, _config.NoiseGate);
            if (_config.DeEsser.Enabled) ApplyBasicDeEsser(inputSamples, _config.DeEsser);
            if (_config.MicEQ.Enabled) 
            
            equalizer.Process(inputSamples);
            if (_config.Compressor.Enabled) ApplyCompression(inputSamples, _config.Compressor);
            if (_config.Limiter.Enabled) ApplyBasicLimiter(inputSamples, _config.Limiter.Ceiling);
            ApplyOutputGain(inputSamples, _config.MakeupGain);

            CopyToOutput(inputSamples, outputBuffer);
        }

        public List<MicrophoneDeviceInfo> GetAvailableMicrophones() => _deviceProvider.EnumerateInputDevices();

        private void SetSampleRate(int sampleRate) => _sampleRate = Math.Clamp(sampleRate, 8000, 384000);

        private void ResetProcessingState()
        {
            _highPassFiltered = 0f;
            _highPassPrevious = 0f;
            _gateEnvelope = 1f;
            _compressorGain = 1f;
            _deEsserDetector = 0f;
            highPassFilter.Reset();
        }

        private void UpdateMetering(float[] samples)
        {
            _meterInfo.InputPeakLevel = samples.Length > 0 ? samples.Max(Math.Abs) : 0f;
            float sum = samples.Sum(sample => sample * sample);
            _meterInfo.RmsLevel = samples.Length > 0 ? (float)Math.Sqrt(sum / samples.Length) : 0f;
            _meterInfo.Headroom = -1f - LinearToDb(_meterInfo.InputPeakLevel);
            MeterUpdated?.Invoke(this, new MeterUpdateEventArgs { MeterInfo = _meterInfo });
        }

        private void ApplyInputGain(float[] samples, float gainDb)
        {
            float gainLinear = DbToLinear(gainDb);
            for (int i = 0; i < samples.Length; i++) samples[i] *= gainLinear;
        }

        private void ApplyNoiseGate(float[] samples, NoiseGateSettings gate)
        {
            float thresholdLinear = DbToLinear(gate.Threshold);
            float closedGain = DbToLinear(Math.Min(gate.Range, 0f));
            float attackCoeff = CalculateTimeCoefficient(gate.AttackMs);
            float releaseCoeff = CalculateTimeCoefficient(gate.ReleaseMs);

            for (int i = 0; i < samples.Length; i++)
            {
                float target = Math.Abs(samples[i]) >= thresholdLinear ? 1f : closedGain;
                float coeff = target > _gateEnvelope ? attackCoeff : releaseCoeff;
                _gateEnvelope = coeff * _gateEnvelope + (1f - coeff) * target;
                samples[i] *= _gateEnvelope;
            }

            _meterInfo.GateActive = _gateEnvelope < 0.99f;
        }

        private void ApplyBasicDeEsser(float[] samples, DeEsserSettings deEsser)
        {
            float thresholdLinear = DbToLinear(deEsser.Threshold);
            float ratio = Math.Max(1f, deEsser.Ratio);
            float mix = Math.Clamp(deEsser.DryWetMix, 0f, 1f);
            float attackCoeff = CalculateTimeCoefficient(deEsser.AttackMs);
            float releaseCoeff = CalculateTimeCoefficient(deEsser.ReleaseMs);
            
            // De-Esser uses a hidden internal BiQuad to detect sibilance
            var detectorFilter = new BiQuadFilter();
            detectorFilter.UpdateCoefficients(FilterType.HighPass, _sampleRate, deEsser.CenterFrequency, 1.0f, 0f);
            
            float[] sidechainBuffer = new float[samples.Length];
            Array.Copy(samples, sidechainBuffer, samples.Length);
            detectorFilter.Process(sidechainBuffer);

            for (int i = 0; i < samples.Length; i++)
            {
                float targetDetector = Math.Abs(sidechainBuffer[i]);
                float detectorCoeff = targetDetector > _deEsserDetector ? attackCoeff : releaseCoeff;
                _deEsserDetector = detectorCoeff * _deEsserDetector + (1f - detectorCoeff) * targetDetector;

                float reduction = 1f;
                if (_deEsserDetector > thresholdLinear) reduction = 1.0f / ratio;
                samples[i] = samples[i] * ((1f - mix) + mix * reduction);
            }
        }

        private void ApplyCompression(float[] samples, MicrophoneCompressorSettings comp)
        {
            float thresholdLinear = DbToLinear(comp.Threshold);
            float ratio = Math.Max(1f, comp.Ratio);
            float attackCoeff = CalculateTimeCoefficient(comp.AttackMs);
            float releaseCoeff = CalculateTimeCoefficient(comp.ReleaseMs);
            float makeupGainLinear = DbToLinear(comp.MakeupGain);

            for (int i = 0; i < samples.Length; i++)
            {
                float abs = Math.Abs(samples[i]);
                float targetGain = 1f;

                if (abs > thresholdLinear)
                {
                    float overshoot = abs / Math.Max(thresholdLinear, 1e-6f);
                    targetGain = 1f / (float)Math.Pow(overshoot, 1f - 1f / ratio);
                }

                float coeff = targetGain < _compressorGain ? attackCoeff : releaseCoeff;
                _compressorGain = coeff * _compressorGain + (1f - coeff) * targetGain;
                samples[i] *= _compressorGain * makeupGainLinear;
            }

            _meterInfo.CompressorGainReduction = Math.Max(0f, -LinearToDb(_compressorGain));
        }

        private void ApplyBasicLimiter(float[] samples, float ceilingDb)
        {
            float ceiling = DbToLinear(ceilingDb);
            for (int i = 0; i < samples.Length; i++)
            {
                float abs = Math.Abs(samples[i]);
                if (abs > ceiling) samples[i] = Math.Sign(samples[i]) * ceiling;
            }
        }

        private void ApplyOutputGain(float[] samples, float gainDb)
        {
            float gainLinear = DbToLinear(gainDb);
            for (int i = 0; i < samples.Length; i++) samples[i] *= gainLinear;
        }

        private void CopyToOutput(float[] inputSamples, float[] outputBuffer)
        {
            int count = Math.Min(inputSamples.Length, outputBuffer.Length);
            Array.Copy(inputSamples, outputBuffer, count);
            if (outputBuffer.Length > count) Array.Clear(outputBuffer, count, outputBuffer.Length - count);
        }

        private float CalculateHighPassAlpha(float cutoff)
        {
            float safeCutoff = Math.Clamp(cutoff, 10f, _sampleRate * 0.45f);
            float dt = 1f / _sampleRate;
            float rc = 1f / (2f * (float)Math.PI * safeCutoff);
            return rc / (rc + dt);
        }

        private float CalculateTimeCoefficient(float timeMs)
        {
            float sampleCount = Math.Max(1f, timeMs * (_sampleRate / 1000f));
            return (float)Math.Exp(-1f / sampleCount);
        }

        private static float DbToLinear(float db) => (float)Math.Pow(10, db / 20f);

        private static float LinearToDb(float linear) => 20f * (float)Math.Log10(Math.Max(linear, 1e-6f));
    }
    #endregion

    #region Routing, EQ Editor, and Presets
    public class DualBusBalanceCalculator
    {
        public static (float primaryGainDb, float secondaryGainDb) CalculateProportionalInverse(
            float masterBalancePosition,
            float primaryMinDb,
            float primaryMaxDb,
            float secondaryMinDb,
            float secondaryMaxDb,
            BalanceCurveType curveType = BalanceCurveType.Logarithmic)
        {
            float normalized = Math.Clamp(masterBalancePosition / 100f, 0f, 1f);
            return (
                Lerp(primaryMinDb, primaryMaxDb, ApplyCurve(normalized, curveType)),
                Lerp(secondaryMinDb, secondaryMaxDb, ApplyCurve(1f - normalized, curveType))
            );
        }

        private static float ApplyCurve(float value, BalanceCurveType curveType)
        {
            value = Math.Clamp(value, 0f, 1f);
            return curveType switch
            {
                BalanceCurveType.Linear => value,
                BalanceCurveType.Logarithmic => (float)Math.Log10(1f + 9f * value),
                BalanceCurveType.Exponential => value * value,
                _ => value
            };
        }

        private static float Lerp(float min, float max, float amount) => min + (max - min) * Math.Clamp(amount, 0f, 1f);
    }

    public class ProfessionalEQCurveEditor
    {
        public class InteractiveEQBand
        {
            [JsonPropertyName("id")] public int BandId { get; set; }
            [JsonPropertyName("frequency")] public float Frequency { get; set; }
            [JsonPropertyName("gain")] public float Gain { get; set; }
            [JsonPropertyName("qFactor")] public float QFactor { get; set; } = 1f;
            [JsonPropertyName("filterType")] public FilterType Type { get; set; }
            [JsonPropertyName("enabled")] public bool Enabled { get; set; } = true;
            [JsonIgnore] public float ScreenX { get; set; }
            [JsonIgnore] public float ScreenY { get; set; }
            [JsonIgnore] public bool IsSelected { get; set; }
            [JsonIgnore] public bool IsHovered { get; set; }
        }

        public class CurveEditorState
        {
            [JsonPropertyName("bands")] public List<InteractiveEQBand> Bands { get; set; } = new();
            [JsonPropertyName("curveDisplayMode")] public CurveDisplayMode DisplayMode { get; set; } = CurveDisplayMode.Smooth;
            [JsonPropertyName("frequencyScale")] public FrequencyScale FrequencyScale { get; set; } = FrequencyScale.Logarithmic;
            [JsonPropertyName("gainScale")] public GainScale GainScale { get; set; } = GainScale.Linear;
            [JsonIgnore] public InteractiveEQBand? SelectedBand { get; set; }
            [JsonIgnore] public List<InteractiveEQBand> SelectedBands { get; set; } = new();
            [JsonIgnore] public float MinFrequency { get; set; } = 20f;
            [JsonIgnore] public float MaxFrequency { get; set; } = 20000f;
            [JsonIgnore] public float MinGain { get; set; } = -24f;
            [JsonIgnore] public float MaxGain { get; set; } = 24f;
            [JsonIgnore] public int CurveResolution { get; set; } = 512;
            [JsonIgnore] public float[] SpectrumData { get; set; } = Array.Empty<float>();
        }

        public static class CurveEditorOperations
        {
            public static float FrequencyToScreenX(float frequency, float minFreq, float maxFreq, float screenWidth, FrequencyScale scale)
            {
                if (screenWidth <= 0f) return 0f;
                minFreq = Math.Max(1f, minFreq);
                maxFreq = Math.Max(minFreq + 1f, maxFreq);
                frequency = Math.Clamp(frequency, minFreq, maxFreq);

                return scale == FrequencyScale.Logarithmic
                    ? (float)(Math.Log10(frequency) - Math.Log10(minFreq)) / (float)(Math.Log10(maxFreq) - Math.Log10(minFreq)) * screenWidth
                    : (frequency - minFreq) / (maxFreq - minFreq) * screenWidth;
            }

            public static float ScreenXToFrequency(float screenX, float minFreq, float maxFreq, float screenWidth, FrequencyScale scale)
            {
                if (screenWidth <= 0f) return minFreq;
                minFreq = Math.Max(1f, minFreq);
                maxFreq = Math.Max(minFreq + 1f, maxFreq);
                float normalized = Math.Clamp(screenX / screenWidth, 0f, 1f);

                return scale == FrequencyScale.Logarithmic
                    ? (float)Math.Pow(10, Math.Log10(minFreq) + (Math.Log10(maxFreq) - Math.Log10(minFreq)) * normalized)
                    : minFreq + (maxFreq - minFreq) * normalized;
            }

            public static float ScreenYToGain(float screenY, float minGain, float maxGain, float screenHeight)
            {
                if (screenHeight <= 0f || Math.Abs(maxGain - minGain) < 0.001f) return minGain;
                float normalized = 1f - Math.Clamp(screenY / screenHeight, 0f, 1f);
                return minGain + (maxGain - minGain) * normalized;
            }

            public static float[] CalculateCurveResponse(List<InteractiveEQBand> bands, CurveEditorState state)
            {
                int resolution = Math.Max(2, state.CurveResolution);
                var response = new float[resolution];

                for (int i = 0; i < resolution; i++)
                {
                    float normalized = (float)i / (resolution - 1);
                    float freq = state.FrequencyScale == FrequencyScale.Logarithmic
                        ? (float)Math.Pow(10, Math.Log10(state.MinFrequency) + (Math.Log10(state.MaxFrequency) - Math.Log10(state.MinFrequency)) * normalized)
                        : state.MinFrequency + (state.MaxFrequency - state.MinFrequency) * normalized;

                    float totalGain = 0f;
                    foreach (var band in bands.Where(band => band.Enabled && band.Frequency > 0f && band.QFactor > 0f))
                    {
                        float distance = Math.Abs(freq - band.Frequency) / band.Frequency;
                        totalGain += band.Gain * (float)Math.Exp(-Math.Pow(distance * band.QFactor, 2));
                    }

                    response[i] = Math.Clamp((totalGain - state.MinGain) / (state.MaxGain - state.MinGain), 0f, 1f);
                }

                return response;
            }
        }
    }

    public class AdvancedEQEditorController
    {
        private readonly ProfessionalEQCurveEditor.CurveEditorState _state;

        public AdvancedEQEditorController(ProfessionalEQCurveEditor.CurveEditorState? state = null)
        {
            _state = state ?? new ProfessionalEQCurveEditor.CurveEditorState();
        }

        public ProfessionalEQCurveEditor.CurveEditorState State => _state;

        public void OnBandClicked(int bandId, bool shiftHeld)
        {
            var band = _state.Bands.FirstOrDefault(item => item.BandId == bandId);
            if (band == null) return;

            if (!shiftHeld) _state.Bands.ForEach(item => item.IsSelected = false);
            band.IsSelected = !band.IsSelected;
            _state.SelectedBands = _state.Bands.Where(item => item.IsSelected).ToList();
            _state.SelectedBand = band.IsSelected ? band : _state.SelectedBands.FirstOrDefault();
        }

        public void OnBandDragged(int bandId, float newScreenX, float newScreenY)
        {
            var band = _state.Bands.FirstOrDefault(item => item.BandId == bandId);
            if (band == null) return;

            float deltaX = newScreenX - band.ScreenX;
            float deltaY = newScreenY - band.ScreenY;

            if (Math.Abs(deltaX) > Math.Abs(deltaY))
            {
                if (_state.SelectedBands.Count > 1)
                {
                    foreach (var selectedBand in _state.SelectedBands)
                    {
                        float currentX = ProfessionalEQCurveEditor.CurveEditorOperations.FrequencyToScreenX(
                            selectedBand.Frequency,
                            _state.MinFrequency,
                            _state.MaxFrequency,
                            1000,
                            _state.FrequencyScale);

                        selectedBand.Frequency = ProfessionalEQCurveEditor.CurveEditorOperations.ScreenXToFrequency(
                            currentX + deltaX,
                            _state.MinFrequency,
                            _state.MaxFrequency,
                            1000,
                            _state.FrequencyScale);
                    }
                }
                else
                {
                    band.Frequency = ProfessionalEQCurveEditor.CurveEditorOperations.ScreenXToFrequency(
                        newScreenX,
                        _state.MinFrequency,
                        _state.MaxFrequency,
                        1000,
                        _state.FrequencyScale);
                }
            }
            else
            {
                band.Gain = ProfessionalEQCurveEditor.CurveEditorOperations.ScreenYToGain(
                    newScreenY,
                    _state.MinGain,
                    _state.MaxGain,
                    500);
            }

            band.ScreenX = newScreenX;
            band.ScreenY = newScreenY;
        }
    }

    public static class SonarPresetFactory
    {
        public static MicrophoneConfig CreateStreamingPreset() => new MicrophoneConfig
        {
            PresetName = "Broadcaster Core",
            Description = "Optimized voice chain for streaming with dual-bus balance.",
            InputSource = new InputSourceSettings { InputDeviceId = "default", InputGain = 0f, PadGain = -6f, SampleRate = 48000 },
            NoiseGate = new NoiseGateSettings { Enabled = true, Threshold = -38f, AttackMs = 2f, ReleaseMs = 110f },
            DeEsser = new DeEsserSettings { Enabled = true, CenterFrequency = 5500f, Threshold = -15f, Ratio = 3f },
            MicEQ = new MicrophoneEQSettings { Enabled = true, Preset = VoiceEQPreset.Streaming, PresenceGain = 4f, AirGain = 2f },
            Compressor = new MicrophoneCompressorSettings { Enabled = true, Threshold = -16f, Ratio = 3.5f, AttackMs = 5f, ReleaseMs = 100f, MakeupGain = 5f },
            Limiter = new LimiterSettings { Enabled = true, Ceiling = -1f },
            DualBusLinking = new DualBusLinkingSettings { Enabled = true, LinkingMode = BusLinkingMode.ProportionalInverse, MasterBalance = 60f, PrimaryBusName = "Discord", SecondaryBusName = "Game" },
            OutputRouting = new OutputRoutingSettings { StreamOutputBus = "OBS", ChatOutputBus = "Discord", MonitoringEnabled = true },
            Enabled = true
        };

        public static MicrophoneConfig CreateProfessionalVoicePreset() => new MicrophoneConfig
        {
            PresetName = "Professional Voice",
            Description = "Balanced voice preset for meetings, podcasting, and recording.",
            NoiseGate = new NoiseGateSettings { Enabled = true, Threshold = -42f, AttackMs = 3f, ReleaseMs = 140f },
            DeEsser = new DeEsserSettings { Enabled = true, Threshold = -18f, CenterFrequency = 6000f, Ratio = 3f },
            Compressor = new MicrophoneCompressorSettings { Enabled = true, Threshold = -18f, Ratio = 3f, AttackMs = 6f, ReleaseMs = 110f, MakeupGain = 3f }
        };

        public static MicrophoneConfig CreateCompetitiveVoicePreset() => new MicrophoneConfig
        {
            PresetName = "Competitive Gaming",
            Description = "Clear voice preset tuned for low-distraction game communication.",
            NoiseGate = new NoiseGateSettings { Enabled = true, Threshold = -38f, AttackMs = 2f, ReleaseMs = 100f },
            DeEsser = new DeEsserSettings { Enabled = false },
            Compressor = new MicrophoneCompressorSettings { Enabled = true, Threshold = -16f, Ratio = 3.5f, AttackMs = 4f, ReleaseMs = 90f, MakeupGain = 3f }
        };

        public static MicrophoneConfig CreateVoiceChatPreset() => new MicrophoneConfig
        {
            PresetName = "Voice Chat",
            Description = "Lightweight preset for clear everyday chat.",
            NoiseGate = new NoiseGateSettings { Enabled = true, Threshold = -45f, AttackMs = 4f, ReleaseMs = 150f },
            DeEsser = new DeEsserSettings { Enabled = false },
            Compressor = new MicrophoneCompressorSettings { Enabled = true, Threshold = -20f, Ratio = 2.5f, MakeupGain = 2f }
        };

        public static ProfessionalParametricEQConfig CreateCompetitiveGamingEqPreset() => new ProfessionalParametricEQConfig
        {
            PresetName = "Competitive Gaming",
            Description = "Gaming EQ focused on clarity, positional cues, and controlled low-end.",
            Category = PresetCategory.Gaming,
            IsEnabled = true,
            EQBands = new List<SVFTPTEQBand>
                {
                    new SVFTPTEQBand { BandId = 1, Type = FilterType.HighPass, CenterFrequency = 20f, Gain = 0f, QFactor = 0.707f },
                    new SVFTPTEQBand { BandId = 3, Type = FilterType.Peaking, CenterFrequency = 150f, Gain = -3.5f, QFactor = 2.0f },
                    new SVFTPTEQBand { BandId = 7, Type = FilterType.Peaking, CenterFrequency = 2000f, Gain = 2.5f, QFactor = 1.5f },
                    new SVFTPTEQBand { BandId = 8, Type = FilterType.Peaking, CenterFrequency = 4000f, Gain = 3.0f, QFactor = 1.3f }
                },
            Compressor = new CompressorSettings { Enabled = true, Threshold = -18f, Ratio = 3f, AttackMs = 8f },
            Limiter = new LimiterSettings { Enabled = true, Ceiling = -0.5f },
            SpectrumAnalyzer = new SpectrumAnalyzerConfig { Enabled = true, DisplayMode = SpectrumDisplayMode.Logarithmic }
        };
    }
    #endregion

    #region Sonar API
    public interface ISonarApiClient
    {
        Task SendRequestAsync(string endpoint, object payload, CancellationToken cancellationToken = default);
    }

    public class HttpSonarApiClient : ISonarApiClient, IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly Uri _baseUri;
        private readonly bool _ownsClient;

        public HttpSonarApiClient(string baseUrl, HttpClient? httpClient = null)
        {
            if (string.IsNullOrWhiteSpace(baseUrl)) throw new ArgumentException("Base URL is required.", nameof(baseUrl));
            _baseUri = new Uri(baseUrl.TrimEnd('/') + "/");
            _httpClient = httpClient ?? new HttpClient();
            _ownsClient = httpClient == null;
        }

        public async Task SendRequestAsync(string endpoint, object payload, CancellationToken cancellationToken = default)
        {
            var url = new Uri(_baseUri, endpoint.TrimStart('/'));
            string json = JsonSerializer.Serialize(payload);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            using var response = await _httpClient.PostAsync(url, content, cancellationToken);
            response.EnsureSuccessStatusCode();
        }

        public void Dispose()
        {
            if (_ownsClient) _httpClient.Dispose();
        }
    }

    public interface ISonarAudioController
    {
        Task<OperationResult> SetVolume(string channel, float volume, CancellationToken cancellationToken = default);
        Task<OperationResult> SetEQBand(int bandId, float frequency, float gain, float qFactor, string filterType, bool enabled, CancellationToken cancellationToken = default);
        Task<OperationResult> SetCompressor(float threshold, float ratio, float attackMs, float releaseMs, float makeupGain, string knee, float lookaheadMs, CancellationToken cancellationToken = default);
        Task<OperationResult> SetExpander(float threshold, float range, float attackMs, float releaseMs, float holdMs, CancellationToken cancellationToken = default);
        Task<OperationResult> SetLimiter(float ceiling, float lookaheadMs, float releaseMs, string style, CancellationToken cancellationToken = default);
        Task<OperationResult> EnableSpectrumAnalyzer(string displayMode, int fftSize, CancellationToken cancellationToken = default);
        Task<OperationResult> SetNoiseGate(float threshold, float range, float attackMs, float releaseMs, float holdMs, CancellationToken cancellationToken = default);
        Task<OperationResult> SetDeEsser(bool enabled, float threshold, float frequency, float ratio, CancellationToken cancellationToken = default);
        Task<OperationResult> SetMicInput(string deviceId, float gain, bool phantomPower, CancellationToken cancellationToken = default);
        Task<OperationResult> LoadMicrophonePreset(MicrophonePresetType preset, CancellationToken cancellationToken = default);
        Task<OperationResult> LoadEqualizerPreset(string channel, string presetName, CancellationToken cancellationToken = default);
        List<MicrophoneDeviceInfo> GetAvailableMicrophones();
    }

    public class SonarController : ISonarAudioController, IGameSenseEventHandler
    {
        private readonly ISonarApiClient _client;
        private readonly IMicrophoneDeviceProvider _micProvider;
        private readonly ProfessionalMicrophoneProcessor _micProcessor;
        private string _activeChannel = "master";

        public SonarController(ISonarApiClient client, IMicrophoneDeviceProvider? micProvider = null)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _micProvider = micProvider ?? new NullMicrophoneDeviceProvider();
            _micProcessor = new ProfessionalMicrophoneProcessor(_micProvider);
        }

        public void SetActiveChannel(string channel) => _activeChannel = string.IsNullOrWhiteSpace(channel) ? "master" : channel.Trim();

        private async Task<OperationResult> SafeApiCall(string endpoint, object payload, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(endpoint)) return OperationResult.Fail("Endpoint is required.", 400);

            try
            {
                await _client.SendRequestAsync(endpoint, payload, cancellationToken);
                return OperationResult.Ok($"Applied request to {endpoint}.");
            }
            catch (HttpRequestException ex)
            {
                return OperationResult.Fail(ex.Message, 502);
            }
            catch (TaskCanceledException ex)
            {
                return OperationResult.Fail(ex.Message, 408);
            }
            catch (Exception ex)
            {
                return OperationResult.Fail(ex.Message);
            }
        }

        public Task<OperationResult> SetVolume(string channel, float volume, CancellationToken cancellationToken = default)
        {
            string safeChannel = string.IsNullOrWhiteSpace(channel) ? _activeChannel : channel.Trim();
            return SafeApiCall("api/v1/sonar/volume", new { channel = safeChannel, volume = Math.Clamp(volume, 0f, 1f) }, cancellationToken);
        }

        public Task<OperationResult> SetEQBand(int bandId, float frequency, float gain, float qFactor, string filterType, bool enabled, CancellationToken cancellationToken = default)
        {
            var payload = new
            {
                bandId,
                frequency = Math.Clamp(frequency, 20f, 20000f),
                gain = Math.Clamp(gain, -24f, 24f),
                q = Math.Max(0.1f, qFactor),
                type = string.IsNullOrWhiteSpace(filterType) ? FilterType.Peaking.ToString() : filterType,
                enabled
            };

            return SafeApiCall($"api/v1/sonar/dag/{_activeChannel}/eq/band/{bandId}", payload, cancellationToken);
        }

        public Task<OperationResult> SetCompressor(float threshold, float ratio, float attackMs, float releaseMs, float makeupGain, string knee, float lookaheadMs, CancellationToken cancellationToken = default)
        {
            var payload = new
            {
                threshold,
                ratio = Math.Max(1f, ratio),
                attack = Math.Max(0.1f, attackMs),
                release = Math.Max(1f, releaseMs),
                makeupGain,
                knee = string.IsNullOrWhiteSpace(knee) ? KneeType.Soft.ToString() : knee,
                lookahead = Math.Max(0f, lookaheadMs)
            };

            return SafeApiCall($"api/v1/sonar/dag/{_activeChannel}/dynamics/compressor", payload, cancellationToken);
        }

        public Task<OperationResult> SetExpander(float threshold, float range, float attackMs, float releaseMs, float holdMs, CancellationToken cancellationToken = default)
        {
            var payload = new { threshold, range, attack = Math.Max(0.1f, attackMs), release = Math.Max(1f, releaseMs), hold = Math.Max(0f, holdMs) };
            return SafeApiCall($"api/v1/sonar/dag/{_activeChannel}/dynamics/expander", payload, cancellationToken);
        }

        public Task<OperationResult> SetLimiter(float ceiling, float lookaheadMs, float releaseMs, string style, CancellationToken cancellationToken = default)
        {
            var payload = new { ceiling, lookahead = Math.Max(0f, lookaheadMs), release = Math.Max(1f, releaseMs), style = string.IsNullOrWhiteSpace(style) ? LimiterStyle.Transparent.ToString() : style };
            return SafeApiCall($"api/v1/sonar/dag/{_activeChannel}/dynamics/limiter", payload, cancellationToken);
        }

        public Task<OperationResult> EnableSpectrumAnalyzer(string displayMode, int fftSize, CancellationToken cancellationToken = default)
        {
            var payload = new { enabled = true, displayMode = string.IsNullOrWhiteSpace(displayMode) ? SpectrumDisplayMode.Logarithmic.ToString() : displayMode, fftSize = Math.Clamp(fftSize, 512, 32768) };
            return SafeApiCall($"api/v1/sonar/dag/{_activeChannel}/analyzer", payload, cancellationToken);
        }

        public Task<OperationResult> SetNoiseGate(float threshold, float range, float attackMs, float releaseMs, float holdMs, CancellationToken cancellationToken = default)
        {
            var payload = new { threshold, range, attack = Math.Max(0.1f, attackMs), release = Math.Max(1f, releaseMs), hold = Math.Max(0f, holdMs) };
            return SafeApiCall("api/v1/sonar/dag/mic/dynamics/gate", payload, cancellationToken);
        }

        public Task<OperationResult> SetDeEsser(bool enabled, float threshold, float frequency, float ratio, CancellationToken cancellationToken = default)
        {
            var payload = new { enabled, threshold, frequency = Math.Clamp(frequency, 1000f, 14000f), ratio = Math.Max(1f, ratio) };
            return SafeApiCall("api/v1/sonar/dag/mic/dynamics/deesser", payload, cancellationToken);
        }

        public Task<OperationResult> SetMicInput(string deviceId, float gain, bool phantomPower, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(deviceId)) return Task.FromResult(OperationResult.Fail("Device id is required.", 400));
            return SafeApiCall("api/v1/sonar/mic/input", new { deviceId = deviceId.Trim(), gain, phantomPower }, cancellationToken);
        }

        public Task<OperationResult> LoadMicrophonePreset(MicrophonePresetType preset, CancellationToken cancellationToken = default)
        {
            _micProcessor.LoadPreset(preset);
            return SafeApiCall("api/v1/sonar/mic/preset/load", new { preset = preset.ToString() }, cancellationToken);
        }

        public Task<OperationResult> LoadEqualizerPreset(string channel, string presetName, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(presetName)) return Task.FromResult(OperationResult.Fail("Preset name is required.", 400));
            string safeChannel = string.IsNullOrWhiteSpace(channel) ? _activeChannel : channel.Trim();
            return SafeApiCall("api/v1/sonar/eq/preset/load", new { channel = safeChannel, presetName = presetName.Trim() }, cancellationToken);
        }

        public List<MicrophoneDeviceInfo> GetAvailableMicrophones()
        {
            try { return _micProvider.EnumerateInputDevices(); }
            catch { return new List<MicrophoneDeviceInfo>(); }
        }

        public async Task<OperationResult> HandleAsync(GameSenseEventEnvelope gameSenseEvent, CancellationToken cancellationToken = default)
        {
            if (gameSenseEvent == null) return OperationResult.Fail("GameSense event is required.", 400);

            if (gameSenseEvent.Type == GameSenseEventType.GameEvent)
            {
                return await SafeApiCall("api/v1/gamesense/event", new
                {
                    path = gameSenseEvent.Path,
                    payload = gameSenseEvent.Json
                }, cancellationToken);
            }

            return OperationResult.Ok($"Received GameSense event: {gameSenseEvent.Type}");
        }
    }

    public class CompetitiveGamingPresetExample
    {
        public Task<ProfessionalParametricEQConfig> CreateGamingPreset() => Task.FromResult(SonarPresetFactory.CreateCompetitiveGamingEqPreset());

        public async Task<OperationResult> ApplyGamingPresetToAudio(ISonarAudioController controller, CancellationToken cancellationToken = default)
        {
            if (controller == null) return OperationResult.Fail("Controller is required.", 400);

            var config = await CreateGamingPreset();
            foreach (var band in config.EQBands)
            {
                var result = await controller.SetEQBand(
                    band.BandId,
                    band.CenterFrequency,
                    band.Gain,
                    band.QFactor,
                    band.Type.ToString(),
                    band.IsEnabled,
                    cancellationToken);

                if (!result.Success) return result;
            }

            if (config.Compressor.Enabled)
            {
                var result = await controller.SetCompressor(
                    config.Compressor.Threshold,
                    config.Compressor.Ratio,
                    config.Compressor.AttackMs,
                    config.Compressor.ReleaseMs,
                    config.Compressor.MakeupGain,
                    config.Compressor.Knee.ToString(),
                    config.Compressor.LookaheadMs,
                    cancellationToken);

                if (!result.Success) return result;
            }

            if (config.Limiter.Enabled)
            {
                var result = await controller.SetLimiter(
                    config.Limiter.Ceiling,
                    config.Limiter.LookaheadMs,
                    config.Limiter.ReleaseMs,
                    config.Limiter.Style.ToString(),
                    cancellationToken);

                if (!result.Success) return result;
            }

            return OperationResult.Ok($"Applied preset: {config.PresetName}");
        }
    }
    #endregion
}
