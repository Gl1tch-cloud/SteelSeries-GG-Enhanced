#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace EnhancedGG.Moments
{
    #region Results And Logging
    public class MomentsResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string ErrorCode { get; set; } = string.Empty;
        public string ExportedFilePath { get; set; } = string.Empty;

        public static MomentsResult Ok(string message = "Success") => new MomentsResult { Success = true, Message = message };

        public static MomentsResult Fail(string message, string errorCode = "MOMENTS_ERROR") => new MomentsResult
        {
            Success = false,
            Message = message,
            ErrorCode = errorCode
        };
    }

    public class MomentsResult<T> : MomentsResult
    {
        public T Value { get; set; } = default!;

        public static MomentsResult<T> Ok(T value, string message = "Success") => new MomentsResult<T>
        {
            Success = true,
            Message = message,
            Value = value
        };

        public new static MomentsResult<T> Fail(string message, string errorCode = "MOMENTS_ERROR") => new MomentsResult<T>
        {
            Success = false,
            Message = message,
            ErrorCode = errorCode,
            Value = default!
        };
    }

    public interface IMomentsLogger
    {
        void Debug(string message, params object[] args);
        void Information(string message, params object[] args);
        void Warning(string message, params object[] args);
        void Error(string message, Exception? exception = null, params object[] args);
    }

    public class NullMomentsLogger : IMomentsLogger
    {
        public void Debug(string message, params object[] args) { }
        public void Information(string message, params object[] args) { }
        public void Warning(string message, params object[] args) { }
        public void Error(string message, Exception? exception = null, params object[] args) { }
    }
    #endregion

    #region Clip Models
    public enum ClipDetectionType
    {
        Manual = 0,
        Automatic = 1,
        HotKey = 2,
        AiDetected = 3,
        AudioPeak = 4,
        SceneChange = 5,
        GameEvent = 6
    }

    public enum ClipVisibility
    {
        Private = 0,
        Unlisted = 1,
        Public = 2
    }

    public enum ClipExportFormat
    {
        Mp4 = 0,
        WebM = 1,
        Gif = 2,
        Mov = 3
    }

    public class ClipMarker
    {
        [JsonPropertyName("id")] public Guid Id { get; set; } = Guid.NewGuid();
        [JsonPropertyName("timestamp")] public TimeSpan Timestamp { get; set; }
        [JsonPropertyName("label")] public string Label { get; set; } = string.Empty;
        [JsonPropertyName("type")] public ClipDetectionType Type { get; set; } = ClipDetectionType.Manual;
        [JsonPropertyName("confidence")] public float Confidence { get; set; }
    }

    public class ClipMetadata
    {
        [JsonPropertyName("id")] public Guid Id { get; set; } = Guid.NewGuid();
        [JsonPropertyName("fileName")] public string FileName { get; set; } = string.Empty;
        [JsonPropertyName("relativePath")] public string RelativePath { get; set; } = string.Empty;
        [JsonPropertyName("createdAtUtc")] public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        [JsonPropertyName("modifiedAtUtc")] public DateTime? ModifiedAtUtc { get; set; }
        [JsonPropertyName("duration")] public TimeSpan Duration { get; set; }
        [JsonPropertyName("fileSizeBytes")] public long FileSizeBytes { get; set; }
        [JsonPropertyName("gameName")] public string GameName { get; set; } = string.Empty;
        [JsonPropertyName("processName")] public string ProcessName { get; set; } = string.Empty;
        [JsonPropertyName("resolutionWidth")] public int ResolutionWidth { get; set; }
        [JsonPropertyName("resolutionHeight")] public int ResolutionHeight { get; set; }
        [JsonPropertyName("frameRate")] public int FrameRate { get; set; }
        [JsonPropertyName("bitrateMbps")] public int BitrateMbps { get; set; }
        [JsonPropertyName("title")] public string Title { get; set; } = string.Empty;
        [JsonPropertyName("description")] public string Description { get; set; } = string.Empty;
        [JsonPropertyName("tags")] public List<string> Tags { get; set; } = new();
        [JsonPropertyName("categories")] public List<string> Categories { get; set; } = new();
        [JsonPropertyName("notes")] public string Notes { get; set; } = string.Empty;
        [JsonPropertyName("detectionType")] public ClipDetectionType DetectionType { get; set; }
        [JsonPropertyName("highlightScore")] public float HighlightScore { get; set; }
        [JsonPropertyName("detectionReason")] public string DetectionReason { get; set; } = string.Empty;
        [JsonPropertyName("markers")] public List<ClipMarker> Markers { get; set; } = new();
        [JsonPropertyName("hasAudio")] public bool HasAudio { get; set; }
        [JsonPropertyName("audioChannels")] public int? AudioChannels { get; set; }
        [JsonPropertyName("audioSampleRate")] public int? AudioSampleRate { get; set; }
        [JsonPropertyName("viewCount")] public int ViewCount { get; set; }
        [JsonPropertyName("isFavorite")] public bool IsFavorite { get; set; }
        [JsonPropertyName("isArchived")] public bool IsArchived { get; set; }
        [JsonPropertyName("visibility")] public ClipVisibility Visibility { get; set; } = ClipVisibility.Private;
        [JsonPropertyName("lastWatchedAtUtc")] public DateTime? LastWatchedAtUtc { get; set; }
        [JsonPropertyName("isDirty")] public bool IsDirty { get; set; }
    }
    #endregion

    #region Recording Settings
    public enum VideoResolutionOption { Res_720p, Res_1080p, Res_1440p, Native }
    public enum FrameRateOption { FPS_30, FPS_60 }
    public enum VideoCodec { H264, HEVC }

    public enum CaptureBackend
    {
        Auto = 0,
        ObsLib = 1,
        WindowsGraphicsCapture = 2,
        DesktopDuplication = 3,
        Mock = 4
    }

    public enum EncoderPreference
    {
        Auto = 0,
        Nvenc = 1,
        QuickSync = 2,
        AmdAmf = 3,
        SoftwareX264 = 4
    }

    public class RecordingSettings
    {
        [JsonPropertyName("resolutionWidth")] public int ResolutionWidth { get; set; } = 1920;
        [JsonPropertyName("resolutionHeight")] public int ResolutionHeight { get; set; } = 1080;
        [JsonPropertyName("frameRate")] public int FrameRate { get; set; } = 60;
        [JsonPropertyName("resolutionOption")] public VideoResolutionOption ResolutionOption { get; set; } = VideoResolutionOption.Native;
        [JsonPropertyName("frameRateOption")] public FrameRateOption FrameRateOpt { get; set; } = FrameRateOption.FPS_60;
        [JsonPropertyName("codec")] public VideoCodec Codec { get; set; } = VideoCodec.H264;
        [JsonPropertyName("bitrateMbps")] public int BitrateMbps { get; set; } = 15;
        [JsonPropertyName("backend")] public CaptureBackend Backend { get; set; } = CaptureBackend.WindowsGraphicsCapture;
        [JsonPropertyName("encoder")] public EncoderPreference Encoder { get; set; } = EncoderPreference.Auto;
        [JsonPropertyName("ringBufferEnabled")] public bool RingBufferEnabled { get; set; } = true;
        [JsonPropertyName("ringBufferDurationSeconds")] public int RingBufferDurationSeconds { get; set; } = 300;
        [JsonPropertyName("preRollSeconds")] public int PreRollSeconds { get; set; } = 15;
        [JsonPropertyName("postRollSeconds")] public int PostRollSeconds { get; set; } = 8;
        [JsonPropertyName("storagePath")] public string StoragePath { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "EnhancedGG", "Moments");
        [JsonPropertyName("maxStorageMb")] public long MaxStorageMb { get; set; } = 50000;
        [JsonPropertyName("autoCleanupEnabled")] public bool AutoCleanupEnabled { get; set; } = true;
        [JsonPropertyName("autoCleanupIntervalMinutes")] public int AutoCleanupIntervalMinutes { get; set; } = 60;
        [JsonPropertyName("retentionDays")] public int RetentionDays { get; set; } = 30;
        [JsonPropertyName("deleteNonFavoritesFirst")] public bool DeleteNonFavoritesFirst { get; set; } = true;
        [JsonPropertyName("recordAudio")] public bool RecordAudio { get; set; } = true;
        [JsonPropertyName("audioChannels")] public int AudioChannels { get; set; } = 2;
        [JsonPropertyName("audioSampleRate")] public int AudioSampleRate { get; set; } = 48000;
        [JsonPropertyName("useHardwareAcceleration")] public bool UseHardwareAcceleration { get; set; } = true;
        [JsonPropertyName("maxGpuMemoryMb")] public int MaxGpuMemoryMb { get; set; } = 2048;
        [JsonPropertyName("recordHotkey")] public string RecordHotkey { get; set; } = "Alt+R";
        [JsonPropertyName("saveClipHotkey")] public string SaveClipHotkey { get; set; } = "Alt+S";
        [JsonPropertyName("autoDetectGame")] public bool AutoDetectGame { get; set; } = true;
        [JsonPropertyName("enableHighlightDetection")] public bool EnableHighlightDetection { get; set; } = true;
        [JsonPropertyName("enableAiHighlightDetection")] public bool EnableAiHighlightDetection { get; set; }

        public void Normalize()
        {
            ResolutionWidth = Math.Clamp(ResolutionWidth, 640, 7680);
            ResolutionHeight = Math.Clamp(ResolutionHeight, 360, 4320);
            FrameRate = Math.Clamp(FrameRate, 15, 240);
            BitrateMbps = Math.Clamp(BitrateMbps, 2, 120);
            RingBufferDurationSeconds = Math.Clamp(RingBufferDurationSeconds, 15, 3600);
            PreRollSeconds = Math.Clamp(PreRollSeconds, 0, RingBufferDurationSeconds);
            PostRollSeconds = Math.Clamp(PostRollSeconds, 0, 120);
            MaxStorageMb = Math.Max(1024, MaxStorageMb);
            AudioChannels = Math.Clamp(AudioChannels, 1, 8);
            AudioSampleRate = Math.Clamp(AudioSampleRate, 8000, 192000);
            MaxGpuMemoryMb = Math.Clamp(MaxGpuMemoryMb, 256, 24576);
        }
    }
    #endregion

    #region Storage
    public class StoragePolicy
    {
        [JsonPropertyName("maxStorageMb")] public long MaxStorageMb { get; set; } = 50000;
        [JsonPropertyName("retentionDays")] public int RetentionDays { get; set; } = 30;
        [JsonPropertyName("deleteNonFavoritesFirst")] public bool DeleteNonFavoritesFirst { get; set; } = true;
        [JsonPropertyName("deleteArchivedFirst")] public bool DeleteArchivedFirst { get; set; }
        [JsonPropertyName("deleteOldestFirst")] public bool DeleteOldestFirst { get; set; } = true;
        [JsonPropertyName("minimumFreeDiskMb")] public int MinimumFreeDiskMb { get; set; } = 1024;

        public bool ShouldKeepClip(ClipMetadata clip, long currentStorageBytes, long maxStorageBytes)
        {
            if (clip == null) return false;
            if (clip.IsFavorite) return true;

            double ageInDays = (DateTime.UtcNow - clip.CreatedAtUtc).TotalDays;
            if (RetentionDays > 0 && ageInDays > RetentionDays) return false;

            return currentStorageBytes <= maxStorageBytes;
        }

        public int GetDeletionPriority(ClipMetadata clip)
        {
            if (clip == null) return int.MaxValue;

            int priority = 0;
            if (clip.IsFavorite) priority -= 10000;
            if (clip.IsArchived && !DeleteArchivedFirst) priority -= 5000;
            if (clip.IsArchived && DeleteArchivedFirst) priority += 500;
            if (!clip.IsFavorite && DeleteNonFavoritesFirst) priority += 1000;

            if (clip.LastWatchedAtUtc.HasValue)
            {
                double daysSinceWatch = (DateTime.UtcNow - clip.LastWatchedAtUtc.Value).TotalDays;
                priority -= (int)(100 / (daysSinceWatch + 1));
            }

            double ageInDays = (DateTime.UtcNow - clip.CreatedAtUtc).TotalDays;
            priority += DeleteOldestFirst ? (int)ageInDays : -(int)ageInDays;
            priority += (int)(clip.FileSizeBytes / (1024 * 1024 * 10));
            return priority;
        }
    }

    public class StorageCleanupResult
    {
        [JsonPropertyName("isSuccessful")] public bool IsSuccessful { get; set; }
        [JsonPropertyName("deletedClips")] public List<Guid> DeletedClips { get; set; } = new();
        [JsonPropertyName("freedSpaceBytes")] public long FreedSpaceBytes { get; set; }
        [JsonPropertyName("errors")] public List<string> Errors { get; set; } = new();
    }

    public interface IClipMetadataRepository
    {
        Task<ClipMetadata?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ClipMetadata>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ClipMetadata>> GetByGameAsync(string gameName, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ClipMetadata>> GetByTagAsync(string tag, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ClipMetadata>> GetFavoritesAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ClipMetadata>> GetByDateRangeAsync(DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken = default);
        Task SaveAsync(ClipMetadata metadata, CancellationToken cancellationToken = default);
        Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
        Task<int> GetCountAsync(CancellationToken cancellationToken = default);
        Task<long> GetTotalStorageAsync(CancellationToken cancellationToken = default);
    }

    public class FileClipMetadataRepository : IClipMetadataRepository
    {
        private readonly string _metadataPath;
        private readonly IMomentsLogger _logger;
        private readonly Dictionary<Guid, ClipMetadata> _cache = new();
        private readonly object _syncLock = new();
        private bool _isLoaded;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        public FileClipMetadataRepository(string storagePath, IMomentsLogger? logger = null)
        {
            if (string.IsNullOrWhiteSpace(storagePath)) throw new ArgumentException("Storage path is required.", nameof(storagePath));

            _metadataPath = Path.Combine(storagePath, ".metadata");
            _logger = logger ?? new NullMomentsLogger();
            Directory.CreateDirectory(_metadataPath);
        }

        public async Task<ClipMetadata?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            await EnsureLoadedAsync(cancellationToken);
            lock (_syncLock)
            {
                _cache.TryGetValue(id, out var metadata);
                return metadata;
            }
        }

        public async Task<IReadOnlyList<ClipMetadata>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            await EnsureLoadedAsync(cancellationToken);
            lock (_syncLock) return _cache.Values.OrderByDescending(c => c.CreatedAtUtc).ToList();
        }

        public async Task<IReadOnlyList<ClipMetadata>> GetByGameAsync(string gameName, CancellationToken cancellationToken = default)
        {
            await EnsureLoadedAsync(cancellationToken);
            lock (_syncLock)
            {
                return _cache.Values
                    .Where(c => string.Equals(c.GameName, gameName, StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(c => c.CreatedAtUtc)
                    .ToList();
            }
        }

        public async Task<IReadOnlyList<ClipMetadata>> GetByTagAsync(string tag, CancellationToken cancellationToken = default)
        {
            await EnsureLoadedAsync(cancellationToken);
            lock (_syncLock)
            {
                return _cache.Values
                    .Where(c => c.Tags.Any(t => string.Equals(t, tag, StringComparison.OrdinalIgnoreCase)))
                    .OrderByDescending(c => c.CreatedAtUtc)
                    .ToList();
            }
        }

        public async Task<IReadOnlyList<ClipMetadata>> GetFavoritesAsync(CancellationToken cancellationToken = default)
        {
            await EnsureLoadedAsync(cancellationToken);
            lock (_syncLock) return _cache.Values.Where(c => c.IsFavorite).OrderByDescending(c => c.CreatedAtUtc).ToList();
        }

        public async Task<IReadOnlyList<ClipMetadata>> GetByDateRangeAsync(DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken = default)
        {
            await EnsureLoadedAsync(cancellationToken);
            lock (_syncLock)
            {
                return _cache.Values
                    .Where(c => c.CreatedAtUtc >= startUtc && c.CreatedAtUtc <= endUtc)
                    .OrderByDescending(c => c.CreatedAtUtc)
                    .ToList();
            }
        }

        public async Task SaveAsync(ClipMetadata metadata, CancellationToken cancellationToken = default)
        {
            if (metadata == null) throw new ArgumentNullException(nameof(metadata));

            metadata.ModifiedAtUtc = DateTime.UtcNow;
            metadata.IsDirty = false;
            lock (_syncLock) _cache[metadata.Id] = metadata;
            await WriteMetadataFileAsync(metadata, cancellationToken);
        }

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            lock (_syncLock) _cache.Remove(id);

            string filePath = GetMetadataFilePath(id);
            if (File.Exists(filePath)) File.Delete(filePath);
            return Task.CompletedTask;
        }

        public async Task<int> GetCountAsync(CancellationToken cancellationToken = default)
        {
            await EnsureLoadedAsync(cancellationToken);
            lock (_syncLock) return _cache.Count;
        }

        public async Task<long> GetTotalStorageAsync(CancellationToken cancellationToken = default)
        {
            await EnsureLoadedAsync(cancellationToken);
            lock (_syncLock) return _cache.Values.Sum(c => c.FileSizeBytes);
        }

        private async Task EnsureLoadedAsync(CancellationToken cancellationToken)
        {
            if (_isLoaded) return;

            foreach (string file in Directory.GetFiles(_metadataPath, "*.json"))
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    string json = await File.ReadAllTextAsync(file, cancellationToken);
                    var metadata = JsonSerializer.Deserialize<ClipMetadata>(json, JsonOptions);
                    if (metadata != null)
                    {
                        lock (_syncLock) _cache[metadata.Id] = metadata;
                    }
                }
                catch (Exception ex)
                {
                    _logger.Warning("Failed to load metadata file {0}: {1}", file, ex.Message);
                }
            }

            _isLoaded = true;
        }

        private async Task WriteMetadataFileAsync(ClipMetadata metadata, CancellationToken cancellationToken)
        {
            string json = JsonSerializer.Serialize(metadata, JsonOptions);
            await File.WriteAllTextAsync(GetMetadataFilePath(metadata.Id), json, cancellationToken);
        }

        private string GetMetadataFilePath(Guid id) => Path.Combine(_metadataPath, $"{id:N}.json");
    }

    public class StorageManager
    {
        private readonly string _storagePath;
        private readonly IClipMetadataRepository _repository;
        private readonly StoragePolicy _policy;
        private readonly IMomentsLogger _logger;

        public StorageManager(string storagePath, IClipMetadataRepository repository, StoragePolicy policy, IMomentsLogger? logger = null)
        {
            _storagePath = storagePath ?? throw new ArgumentNullException(nameof(storagePath));
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _policy = policy ?? throw new ArgumentNullException(nameof(policy));
            _logger = logger ?? new NullMomentsLogger();
        }

        public async Task<StorageCleanupResult> PerformCleanupAsync(CancellationToken cancellationToken = default)
        {
            var result = new StorageCleanupResult();

            try
            {
                Directory.CreateDirectory(_storagePath);
                var clips = await _repository.GetAllAsync(cancellationToken);
                long currentStorageBytes = clips.Sum(c => c.FileSizeBytes);
                long maxStorageBytes = _policy.MaxStorageMb * 1024L * 1024L;
                long freeDiskMb = GetAvailableFreeDiskMb();

                if (currentStorageBytes <= maxStorageBytes && freeDiskMb >= _policy.MinimumFreeDiskMb)
                {
                    result.IsSuccessful = true;
                    return result;
                }

                var candidates = clips
                    .Where(c => !_policy.ShouldKeepClip(c, currentStorageBytes, maxStorageBytes))
                    .OrderByDescending(_policy.GetDeletionPriority)
                    .ToList();

                foreach (var clip in candidates)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    string clipPath = ResolveClipPath(clip);

                    try
                    {
                        if (File.Exists(clipPath)) File.Delete(clipPath);
                        await _repository.DeleteAsync(clip.Id, cancellationToken);
                        result.DeletedClips.Add(clip.Id);
                        result.FreedSpaceBytes += clip.FileSizeBytes;
                        currentStorageBytes -= clip.FileSizeBytes;

                        if (currentStorageBytes <= maxStorageBytes && GetAvailableFreeDiskMb() >= _policy.MinimumFreeDiskMb)
                        {
                            break;
                        }
                    }
                    catch (Exception ex)
                    {
                        result.Errors.Add(ex.Message);
                        _logger.Error("Failed to delete clip {0}", ex, clipPath);
                    }
                }

                result.IsSuccessful = result.Errors.Count == 0;
                return result;
            }
            catch (Exception ex)
            {
                result.Errors.Add(ex.Message);
                _logger.Error("Storage cleanup failed.", ex);
                return result;
            }
        }

        private string ResolveClipPath(ClipMetadata clip)
        {
            string relativeOrFile = string.IsNullOrWhiteSpace(clip.RelativePath) ? clip.FileName : clip.RelativePath;
            string fullPath = Path.GetFullPath(Path.Combine(_storagePath, relativeOrFile));
            
            
            string root = Path.GetFullPath(_storagePath);
            if (!root.EndsWith(Path.DirectorySeparatorChar.ToString()))
            {
                root += Path.DirectorySeparatorChar;
            }

            
            if (!fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Clip path '{fullPath}' escapes storage root '{root}'.");
            }

            return fullPath;
        }

        private long GetAvailableFreeDiskMb()
        {
            string root = Path.GetPathRoot(Path.GetFullPath(_storagePath)) ?? Path.GetFullPath(_storagePath);
            var drive = new DriveInfo(root);
            return drive.AvailableFreeSpace / (1024 * 1024);
        }
    }
    #endregion

    #region Recording And Buffer
    public enum RecordingState
    {
        Idle = 0,
        Buffering = 1,
        Recording = 2,
        Paused = 3,
        Stopping = 4,
        Error = 5
    }

    public class RecordingStateChangedEventArgs : EventArgs
    {
        public RecordingState OldState { get; set; }
        public RecordingState NewState { get; set; }
        public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
    }

    public class RecordingErrorEventArgs : EventArgs
    {
        public string ErrorMessage { get; set; } = string.Empty;
        public Exception? Exception { get; set; }
    }

    public class EncodedFrame
    {
        public long TimestampMs { get; set; }
        public bool IsKeyFrame { get; set; }
        public byte[] Data { get; set; } = Array.Empty<byte>();
    }

    public interface IRingBuffer : IDisposable
    {
        long BufferSizeBytes { get; }
        TimeSpan BufferDuration { get; }
        void WriteFrame(ReadOnlyMemory<byte> frameData, long timestampMs, bool isKeyFrame = false);
        Task<byte[]> ExtractClipAsync(long startTimestampMs, long endTimestampMs, CancellationToken cancellationToken = default);
        long GetCurrentPosition();
        void Clear();
    }

    public class InMemoryRingBuffer : IRingBuffer
    {
        private readonly Queue<EncodedFrame> _frames = new();
        private readonly object _syncLock = new();
        private long _currentBytes;
        private long _position;

        public InMemoryRingBuffer(long bufferSizeBytes, TimeSpan bufferDuration)
        {
            BufferSizeBytes = Math.Max(1024 * 1024, bufferSizeBytes);
            BufferDuration = bufferDuration <= TimeSpan.Zero ? TimeSpan.FromMinutes(5) : bufferDuration;
        }

        public long BufferSizeBytes { get; }
        public TimeSpan BufferDuration { get; }

        public void WriteFrame(ReadOnlyMemory<byte> frameData, long timestampMs, bool isKeyFrame = false)
        {
            if (frameData.Length == 0) return;
            // NOTE: This buffer currently stores raw bitstream segments without a container (MP4/WebM).

            lock (_syncLock)
            {
                var frame = new EncodedFrame
                {
                    TimestampMs = timestampMs,
                    IsKeyFrame = isKeyFrame,
                    Data = frameData.ToArray()
                };

                _frames.Enqueue(frame);
                _currentBytes += frame.Data.Length;
                _position += frame.Data.Length;

                long minTimestamp = timestampMs - (long)BufferDuration.TotalMilliseconds;
                while (_frames.Count > 0 && (_currentBytes > BufferSizeBytes || _frames.Peek().TimestampMs < minTimestamp))
                {
                    var removed = _frames.Dequeue();
                    _currentBytes -= removed.Data.Length;
                }
            }
        }

        public Task<byte[]> ExtractClipAsync(long startTimestampMs, long endTimestampMs, CancellationToken cancellationToken = default)
        {
            // NOTE: Concatenating raw H.264/HEVC frames without a proper Muxer/Container Header 
            // will result in an unplayable file. This remains a Mock implementation for now.
            
            lock (_syncLock)
            {
                var frames = _frames
                    .Where(f => f.TimestampMs >= startTimestampMs && f.TimestampMs <= endTimestampMs)
                    .OrderBy(f => f.TimestampMs)
                    .ToList();

                int totalBytes = frames.Sum(f => f.Data.Length);
                var output = new byte[totalBytes];
                int offset = 0;

                foreach (var frame in frames)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    Buffer.BlockCopy(frame.Data, 0, output, offset, frame.Data.Length);
                    offset += frame.Data.Length;
                }

                return Task.FromResult(output);
            }
        }

        public long GetCurrentPosition()
        {
            lock (_syncLock) return _position;
        }

        public void Clear()
        {
            lock (_syncLock)
            {
                _frames.Clear();
                _currentBytes = 0;
                _position = 0;
            }
        }

        public void Dispose() => Clear();
    }

    public interface IRecordingEngine : IDisposable
    {
        event EventHandler<RecordingStateChangedEventArgs>? RecordingStateChanged;
        event EventHandler<RecordingErrorEventArgs>? RecordingError;
        RecordingState State { get; }
        bool IsRecording { get; }
        TimeSpan ElapsedTime { get; }
        Task<MomentsResult> InitializeAsync(RecordingSettings settings, CancellationToken cancellationToken = default);
        Task<MomentsResult> StartRecordingAsync(string? gameName = null, CancellationToken cancellationToken = default);
        Task<MomentsResult<ClipMetadata>> StopRecordingAsync(CancellationToken cancellationToken = default);
        Task<MomentsResult> PauseRecordingAsync(CancellationToken cancellationToken = default);
        Task<MomentsResult> ResumeRecordingAsync(CancellationToken cancellationToken = default);
        Task<MomentsResult<ClipMetadata>> SaveReplayBufferAsync(string gameName, TimeSpan duration, ClipDetectionType detectionType, string reason, CancellationToken cancellationToken = default);
        Task<byte[]> CaptureFrameAsync(CancellationToken cancellationToken = default);
        string GetRecordingPath();
    }

    public class MockRecordingEngine : IRecordingEngine
    {
        private readonly IRingBuffer _ringBuffer;
        private readonly IMomentsLogger _logger;
        private RecordingSettings _settings = new();
        private DateTime _recordingStartUtc;
        private RecordingState _state = RecordingState.Idle;
        private bool _disposed;

        public event EventHandler<RecordingStateChangedEventArgs>? RecordingStateChanged;
        public event EventHandler<RecordingErrorEventArgs>? RecordingError;

        public MockRecordingEngine(IRingBuffer? ringBuffer = null, IMomentsLogger? logger = null)
        {
            _ringBuffer = ringBuffer ?? new InMemoryRingBuffer(256 * 1024 * 1024, TimeSpan.FromMinutes(5));
            _logger = logger ?? new NullMomentsLogger();
        }

        public RecordingState State
        {
            get => _state;
            private set
            {
                if (_state == value) return;

                var oldState = _state;
                _state = value;
                RecordingStateChanged?.Invoke(this, new RecordingStateChangedEventArgs
                {
                    OldState = oldState,
                    NewState = value,
                    TimestampUtc = DateTime.UtcNow
                });
            }
        }

        public bool IsRecording => State == RecordingState.Recording || State == RecordingState.Buffering;
        public TimeSpan ElapsedTime => IsRecording ? DateTime.UtcNow - _recordingStartUtc : TimeSpan.Zero;

        public Task<MomentsResult> InitializeAsync(RecordingSettings settings, CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            _settings = settings ?? new RecordingSettings();
            _settings.Normalize();
            Directory.CreateDirectory(_settings.StoragePath);
            State = _settings.RingBufferEnabled ? RecordingState.Buffering : RecordingState.Idle;
            return Task.FromResult(MomentsResult.Ok("Recording engine initialized."));
        }

        public Task<MomentsResult> StartRecordingAsync(string? gameName = null, CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            if (State == RecordingState.Recording) return Task.FromResult(MomentsResult.Ok("Recording is already active."));

            _recordingStartUtc = DateTime.UtcNow;
            State = RecordingState.Recording;
            _logger.Information("Recording started for {0}.", gameName ?? "Unknown");
            return Task.FromResult(MomentsResult.Ok("Recording started."));
        }

        public Task<MomentsResult<ClipMetadata>> StopRecordingAsync(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            if (State != RecordingState.Recording && State != RecordingState.Paused)
            {
                return Task.FromResult(MomentsResult<ClipMetadata>.Fail("Recording is not active.", "NOT_RECORDING"));
            }

            var duration = ElapsedTime; // Capture duration BEFORE changing state to Stopping
            State = RecordingState.Stopping;
            
            var metadata = CreateMockClipMetadata("Manual Recording", ClipDetectionType.Manual, "Recording stopped manually.", duration);
            
            try
            {
                // Mock output is intentionally a placeholder, not a playable video stream.
                string fullPath = Path.Combine(_settings.StoragePath, metadata.FileName);
                File.WriteAllBytes(fullPath, new byte[1024]);
                metadata.FileSizeBytes = 1024;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return Task.FromResult(ReportRecordingError<ClipMetadata>("Failed to write mock recording file.", ex, "MOCK_WRITE_FAILED"));
            }

            State = _settings.RingBufferEnabled ? RecordingState.Buffering : RecordingState.Idle;
            return Task.FromResult(MomentsResult<ClipMetadata>.Ok(metadata, "Recording stopped."));
        }

        public Task<MomentsResult> PauseRecordingAsync(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            if (State != RecordingState.Recording) return Task.FromResult(MomentsResult.Fail("Recording is not active.", "NOT_RECORDING"));
            State = RecordingState.Paused;
            return Task.FromResult(MomentsResult.Ok("Recording paused."));
        }

        public Task<MomentsResult> ResumeRecordingAsync(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            if (State != RecordingState.Paused) return Task.FromResult(MomentsResult.Fail("Recording is not paused.", "NOT_PAUSED"));
            State = RecordingState.Recording;
            return Task.FromResult(MomentsResult.Ok("Recording resumed."));
        }

        public async Task<MomentsResult<ClipMetadata>> SaveReplayBufferAsync(string gameName, TimeSpan duration, ClipDetectionType detectionType, string reason, CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            long end = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            long start = end - (long)Math.Clamp(duration.TotalMilliseconds, 1000, _settings.RingBufferDurationSeconds * 1000);
            byte[] bytes = await _ringBuffer.ExtractClipAsync(start, end, cancellationToken);

            var metadata = CreateMockClipMetadata(gameName, detectionType, reason, duration);
            metadata.FileSizeBytes = bytes.LongLength;

            try
            {
                string fullPath = Path.Combine(_settings.StoragePath, metadata.FileName);
                await File.WriteAllBytesAsync(fullPath, bytes, cancellationToken);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return ReportRecordingError<ClipMetadata>("Failed to write replay buffer file.", ex, "REPLAY_WRITE_FAILED");
            }

            return MomentsResult<ClipMetadata>.Ok(metadata, "Replay buffer saved.");
        }

        public Task<byte[]> CaptureFrameAsync(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            byte[] frame = new byte[4096];
            long timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            _ringBuffer.WriteFrame(frame, timestamp, timestamp % 2000 < 16);
            return Task.FromResult(frame);
        }

        public string GetRecordingPath() => _settings.StoragePath;

        private ClipMetadata CreateMockClipMetadata(string gameName, ClipDetectionType detectionType, string reason, TimeSpan duration)
        {
            string fileName = $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{SanitizeFileName(gameName)}.mp4";
            return new ClipMetadata
            {
                FileName = fileName,
                RelativePath = fileName,
                GameName = gameName ?? string.Empty,
                CreatedAtUtc = DateTime.UtcNow,
                Duration = duration,
                ResolutionWidth = _settings.ResolutionWidth,
                ResolutionHeight = _settings.ResolutionHeight,
                FrameRate = _settings.FrameRate,
                BitrateMbps = _settings.BitrateMbps,
                DetectionType = detectionType,
                DetectionReason = reason ?? string.Empty,
                HasAudio = _settings.RecordAudio,
                AudioChannels = _settings.RecordAudio ? _settings.AudioChannels : null,
                AudioSampleRate = _settings.RecordAudio ? _settings.AudioSampleRate : null,
                Title = gameName ?? "Clip"
            };
        }

        private static string SanitizeFileName(string? value)
        {
            string safe = string.IsNullOrWhiteSpace(value) ? "clip" : value;
            foreach (char invalid in Path.GetInvalidFileNameChars()) safe = safe.Replace(invalid, '-');
            return safe;
        }

        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(MockRecordingEngine));
        }

        private MomentsResult<T> ReportRecordingError<T>(string message, Exception exception, string errorCode)
        {
            _logger.Error(message, exception);
            State = RecordingState.Error;
            RecordingError?.Invoke(this, new RecordingErrorEventArgs
            {
                ErrorMessage = message,
                Exception = exception
            });

            return MomentsResult<T>.Fail($"{message} {exception.Message}", errorCode);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _ringBuffer.Dispose();
            _disposed = true;
        }
    }
    #endregion

    #region Highlight Detection
    public class HighlightContext
    {
        [JsonPropertyName("gameName")] public string GameName { get; set; } = string.Empty;
        [JsonPropertyName("frameNumber")] public int FrameNumber { get; set; }
        [JsonPropertyName("timestampMs")] public long TimestampMs { get; set; }
        [JsonPropertyName("resolutionWidth")] public int ResolutionWidth { get; set; }
        [JsonPropertyName("resolutionHeight")] public int ResolutionHeight { get; set; }
        [JsonPropertyName("audioRms")] public float? AudioRms { get; set; }
        [JsonPropertyName("gameEvent")] public string GameEvent { get; set; } = string.Empty;
    }

    public class HighlightResult
    {
        [JsonPropertyName("isHighlight")] public bool IsHighlight { get; set; }
        [JsonPropertyName("confidence")] public float Confidence { get; set; }
        [JsonPropertyName("reason")] public string Reason { get; set; } = string.Empty;
        [JsonPropertyName("detectionType")] public ClipDetectionType DetectionType { get; set; }
        [JsonPropertyName("detectedAtUtc")] public DateTime DetectedAtUtc { get; set; } = DateTime.UtcNow;
    }

    public interface IHighlightDetector
    {
        string Name { get; }
        Task InitializeAsync(string gameName, CancellationToken cancellationToken = default);
        ValueTask<HighlightResult> DetectAsync(ReadOnlyMemory<byte> videoFrame, ReadOnlyMemory<float> audioSamples, HighlightContext context, CancellationToken cancellationToken = default);
    }

    public class AudioPeakHighlightDetector : IHighlightDetector
    {
        private readonly float _threshold;

        public AudioPeakHighlightDetector(float threshold = 0.7f)
        {
            _threshold = Math.Clamp(threshold, 0.05f, 1f);
        }

        public string Name => "Audio Peak";

        public Task InitializeAsync(string gameName, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public ValueTask<HighlightResult> DetectAsync(ReadOnlyMemory<byte> videoFrame, ReadOnlyMemory<float> audioSamples, HighlightContext context, CancellationToken cancellationToken = default)
        {
            float rms = context.AudioRms ?? CalculateRms(audioSamples.Span);
            bool isHighlight = rms >= _threshold;
            return ValueTask.FromResult(new HighlightResult
            {
                IsHighlight = isHighlight,
                Confidence = Math.Clamp(rms * 100f, 0f, 100f),
                DetectionType = ClipDetectionType.AudioPeak,
                Reason = isHighlight ? $"Audio peak detected ({rms:P0})." : "Audio level below threshold."
            });
        }

        private static float CalculateRms(ReadOnlySpan<float> samples)
        {
            if (samples.Length == 0) return 0f;

            double sum = 0;
            for (int i = 0; i < samples.Length; i++) sum += samples[i] * samples[i];
            return (float)Math.Sqrt(sum / samples.Length);
        }
    }

    public class SceneChangeHighlightDetector : IHighlightDetector
    {
        private readonly float _threshold;
        private byte[] _lastFingerprint = Array.Empty<byte>();

        public SceneChangeHighlightDetector(float threshold = 0.18f)
        {
            _threshold = Math.Clamp(threshold, 0.01f, 1f);
        }

        public string Name => "Scene Change";

        public Task InitializeAsync(string gameName, CancellationToken cancellationToken = default)
        {
            _lastFingerprint = Array.Empty<byte>();
            return Task.CompletedTask;
        }

        public ValueTask<HighlightResult> DetectAsync(ReadOnlyMemory<byte> videoFrame, ReadOnlyMemory<float> audioSamples, HighlightContext context, CancellationToken cancellationToken = default)
        {
            byte[] fingerprint = CreateFingerprint(videoFrame.Span, 512);
            if (_lastFingerprint.Length == 0)
            {
                _lastFingerprint = fingerprint;
                return ValueTask.FromResult(new HighlightResult
                {
                    IsHighlight = false,
                    Confidence = 0f,
                    DetectionType = ClipDetectionType.SceneChange,
                    Reason = "Initial frame."
                });
            }

            float difference = CalculateDifference(_lastFingerprint, fingerprint);
            _lastFingerprint = fingerprint;

            bool isHighlight = difference >= _threshold;
            return ValueTask.FromResult(new HighlightResult
            {
                IsHighlight = isHighlight,
                Confidence = Math.Clamp(difference * 100f, 0f, 100f),
                DetectionType = ClipDetectionType.SceneChange,
                Reason = isHighlight ? $"Scene change detected ({difference:P0})." : "No significant scene change."
            });
        }

        private static byte[] CreateFingerprint(ReadOnlySpan<byte> frame, int targetSamples)
        {
            if (frame.Length == 0) return Array.Empty<byte>();

            int sampleCount = Math.Min(targetSamples, frame.Length);
            var fingerprint = new byte[sampleCount];
            float step = frame.Length / (float)sampleCount;

            for (int i = 0; i < sampleCount; i++)
            {
                fingerprint[i] = frame[(int)(i * step)];
            }

            return fingerprint;
        }

        private static float CalculateDifference(byte[] previous, byte[] current)
        {
            int count = Math.Min(previous.Length, current.Length);
            if (count == 0) return 0f;

            long total = 0;
            for (int i = 0; i < count; i++)
            {
                total += Math.Abs(previous[i] - current[i]);
            }

            return total / (255f * count);
        }
    }

    public class WeightedHighlightDetector : IHighlightDetector
    {
        private readonly List<(IHighlightDetector Detector, float Weight)> _detectors = new();

        public string Name => "Weighted Multi Detector";

        public void AddDetector(IHighlightDetector detector, float weight = 1f)
        {
            if (detector == null) throw new ArgumentNullException(nameof(detector));
            if (weight <= 0f) throw new ArgumentOutOfRangeException(nameof(weight), "Weight must be positive.");
            _detectors.Add((detector, weight));
        }

        public async Task InitializeAsync(string gameName, CancellationToken cancellationToken = default)
        {
            foreach (var entry in _detectors)
            {
                await entry.Detector.InitializeAsync(gameName, cancellationToken);
            }
        }

        public async ValueTask<HighlightResult> DetectAsync(ReadOnlyMemory<byte> videoFrame, ReadOnlyMemory<float> audioSamples, HighlightContext context, CancellationToken cancellationToken = default)
        {
            if (_detectors.Count == 0)
            {
                return new HighlightResult { IsHighlight = false, Confidence = 0f, Reason = "No detectors configured." };
            }

            float totalWeight = _detectors.Sum(d => d.Weight);
            float confidence = 0f;
            var reasons = new List<string>();
            
            ClipDetectionType strongestType = ClipDetectionType.Automatic;
            float strongestConfidence = 0f;
            bool hasHardThresholdHit = false;

            foreach (var entry in _detectors)
            {
                var result = await entry.Detector.DetectAsync(videoFrame, audioSamples, context, cancellationToken);
                confidence += result.Confidence * (entry.Weight / totalWeight);

                if (result.IsHighlight && !string.IsNullOrWhiteSpace(result.Reason))
                {
                    reasons.Add($"{entry.Detector.Name}: {result.Reason}");
                }

                if (result.Confidence > strongestConfidence)
                {
                    strongestConfidence = result.Confidence;
                    strongestType = result.DetectionType;
                }

                // If any detector is extremely sure (e.g. > 90%), we force a highlight
                if (result.Confidence >= 90f)
                {
                    hasHardThresholdHit = true;
                }
            }

            return new HighlightResult
            {
                IsHighlight = confidence >= 50f || hasHardThresholdHit,
                Confidence = Math.Clamp(confidence, 0f, 100f),
                DetectionType = strongestType,
                Reason = reasons.Count > 0 ? string.Join("; ", reasons) : "No detector crossed highlight threshold."
            };
        }
    }
    #endregion

    #region Editing And Export
    public class ClipEditRequest
    {
        [JsonPropertyName("sourceClipId")] public Guid SourceClipId { get; set; }
        [JsonPropertyName("start")] public TimeSpan Start { get; set; }
        [JsonPropertyName("end")] public TimeSpan End { get; set; }
        [JsonPropertyName("title")] public string Title { get; set; } = string.Empty;
        [JsonPropertyName("exportFormat")] public ClipExportFormat ExportFormat { get; set; } = ClipExportFormat.Mp4;
        [JsonPropertyName("cropForVertical")] public bool CropForVertical { get; set; }
        [JsonPropertyName("includeCaptions")] public bool IncludeCaptions { get; set; }
        [JsonPropertyName("metadata")] public Dictionary<string, string> Metadata { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public interface IClipExportService
    {
        Task<MomentsResult<ClipMetadata>> ExportAsync(ClipMetadata source, ClipEditRequest request, CancellationToken cancellationToken = default);
    }

    public class PlaceholderClipExportService : IClipExportService
    {
        public Task<MomentsResult<ClipMetadata>> ExportAsync(ClipMetadata source, ClipEditRequest request, CancellationToken cancellationToken = default)
        {
            if (source == null) return Task.FromResult(MomentsResult<ClipMetadata>.Fail("Source clip is required.", "SOURCE_REQUIRED"));
            if (request == null) return Task.FromResult(MomentsResult<ClipMetadata>.Fail("Edit request is required.", "REQUEST_REQUIRED"));
            if (request.End <= request.Start) return Task.FromResult(MomentsResult<ClipMetadata>.Fail("End must be after start.", "INVALID_RANGE"));

            var exported = new ClipMetadata
            {
                FileName = $"{Path.GetFileNameWithoutExtension(source.FileName)}-export.{request.ExportFormat.ToString().ToLowerInvariant()}",
                RelativePath = source.RelativePath,
                CreatedAtUtc = DateTime.UtcNow,
                Duration = request.End - request.Start,
                GameName = source.GameName,
                ProcessName = source.ProcessName,
                ResolutionWidth = request.CropForVertical ? 1080 : source.ResolutionWidth,
                ResolutionHeight = request.CropForVertical ? 1920 : source.ResolutionHeight,
                FrameRate = source.FrameRate,
                BitrateMbps = source.BitrateMbps,
                Title = string.IsNullOrWhiteSpace(request.Title) ? source.Title : request.Title,
                DetectionType = source.DetectionType,
                DetectionReason = "Exported from source clip.",
                HasAudio = source.HasAudio,
                AudioChannels = source.AudioChannels,
                AudioSampleRate = source.AudioSampleRate
            };

            return Task.FromResult(MomentsResult<ClipMetadata>.Ok(exported, "Clip export prepared."));
        }
    }
    #endregion

    #region Moments Core
    public class MomentsCore
    {
        private readonly IRecordingEngine _recordingEngine;
        private readonly IClipMetadataRepository _metadataRepository;
        private readonly IHighlightDetector _highlightDetector;
        private readonly StorageManager _storageManager;
        private readonly IClipExportService _exportService;
        private readonly IMomentsLogger _logger;
        private RecordingSettings _settings = new();

        public MomentsCore(
            IRecordingEngine recordingEngine,
            IClipMetadataRepository metadataRepository,
            IHighlightDetector highlightDetector,
            StorageManager storageManager,
            IClipExportService? exportService = null,
            IMomentsLogger? logger = null)
        {
            _recordingEngine = recordingEngine ?? throw new ArgumentNullException(nameof(recordingEngine));
            _metadataRepository = metadataRepository ?? throw new ArgumentNullException(nameof(metadataRepository));
            _highlightDetector = highlightDetector ?? throw new ArgumentNullException(nameof(highlightDetector));
            _storageManager = storageManager ?? throw new ArgumentNullException(nameof(storageManager));
            _exportService = exportService ?? new PlaceholderClipExportService();
            _logger = logger ?? new NullMomentsLogger();
        }

        public RecordingState RecordingState => _recordingEngine.State;

        public async Task<MomentsResult> InitializeAsync(RecordingSettings? settings, CancellationToken cancellationToken = default)
        {
            _settings = settings ?? new RecordingSettings();
            _settings.Normalize();
            await _highlightDetector.InitializeAsync(string.Empty, cancellationToken);
            return await _recordingEngine.InitializeAsync(_settings, cancellationToken);
        }

        public Task<MomentsResult> StartRecordingAsync(string? gameName = null, CancellationToken cancellationToken = default) => _recordingEngine.StartRecordingAsync(gameName, cancellationToken);

        public async Task<MomentsResult<ClipMetadata>> StopAndSaveRecordingAsync(CancellationToken cancellationToken = default)
        {
            var result = await _recordingEngine.StopRecordingAsync(cancellationToken);
            if (!result.Success) return result;

            await _metadataRepository.SaveAsync(result.Value, cancellationToken);
            return result;
        }

        public async Task<MomentsResult<ClipMetadata>> SaveInstantReplayAsync(string gameName, TimeSpan duration, ClipDetectionType detectionType = ClipDetectionType.HotKey, string reason = "Instant replay saved.", CancellationToken cancellationToken = default)
        {
            var result = await _recordingEngine.SaveReplayBufferAsync(gameName, duration, detectionType, reason, cancellationToken);
            if (!result.Success) return result;

            await _metadataRepository.SaveAsync(result.Value, cancellationToken);
            return result;
        }

        public async Task<MomentsResult<HighlightResult>> AnalyzeFrameAsync(ReadOnlyMemory<byte> videoFrame, ReadOnlyMemory<float> audioSamples, HighlightContext context, CancellationToken cancellationToken = default)
        {
            if (!_settings.EnableHighlightDetection)
            {
                return MomentsResult<HighlightResult>.Ok(new HighlightResult { IsHighlight = false, Reason = "Highlight detection disabled." });
            }

            var result = await _highlightDetector.DetectAsync(videoFrame, audioSamples, context, cancellationToken);
            return MomentsResult<HighlightResult>.Ok(result);
        }

        public async Task<MomentsResult<ClipMetadata>> SaveDetectedHighlightAsync(string gameName, HighlightResult highlight, CancellationToken cancellationToken = default)
        {
            if (highlight == null || !highlight.IsHighlight)
            {
                return MomentsResult<ClipMetadata>.Fail("No highlight to save.", "NO_HIGHLIGHT");
            }

            TimeSpan duration = TimeSpan.FromSeconds(_settings.PreRollSeconds + _settings.PostRollSeconds);
            var clipResult = await SaveInstantReplayAsync(gameName, duration, highlight.DetectionType, highlight.Reason, cancellationToken);
            if (clipResult.Success)
            {
                clipResult.Value.HighlightScore = highlight.Confidence;
                clipResult.Value.Markers.Add(new ClipMarker
                {
                    Timestamp = TimeSpan.FromSeconds(_settings.PreRollSeconds),
                    Label = highlight.DetectionType.ToString(),
                    Type = highlight.DetectionType,
                    Confidence = highlight.Confidence
                });
                await _metadataRepository.SaveAsync(clipResult.Value, cancellationToken);
            }

            return clipResult;
        }

        public Task<IReadOnlyList<ClipMetadata>> GetLibraryAsync(CancellationToken cancellationToken = default) => _metadataRepository.GetAllAsync(cancellationToken);

        public async Task<MomentsResult<ClipMetadata>> MarkFavoriteAsync(Guid clipId, bool favorite, CancellationToken cancellationToken = default)
        {
            var clip = await _metadataRepository.GetByIdAsync(clipId, cancellationToken);
            if (clip == null) return MomentsResult<ClipMetadata>.Fail("Clip not found.", "CLIP_NOT_FOUND");

            clip.IsFavorite = favorite;
            clip.IsDirty = true;
            await _metadataRepository.SaveAsync(clip, cancellationToken);
            return MomentsResult<ClipMetadata>.Ok(clip);
        }

        public async Task<MomentsResult<ClipMetadata>> ExportAsync(Guid clipId, ClipEditRequest request, CancellationToken cancellationToken = default)
        {
            var clip = await _metadataRepository.GetByIdAsync(clipId, cancellationToken);
            if (clip == null) return MomentsResult<ClipMetadata>.Fail("Clip not found.", "CLIP_NOT_FOUND");

            var exportResult = await _exportService.ExportAsync(clip, request, cancellationToken);
            if (exportResult.Success)
            {
                await _metadataRepository.SaveAsync(exportResult.Value, cancellationToken);
            }

            return exportResult;
        }

        public Task<StorageCleanupResult> CleanupStorageAsync(CancellationToken cancellationToken = default) => _storageManager.PerformCleanupAsync(cancellationToken);
    }

    public static class MomentsCoreFactory
    {
        public static MomentsCore CreateDefault(IRecordingEngine recordingEngine, RecordingSettings? settings = null, IMomentsLogger? logger = null)
        {
            if (recordingEngine == null) throw new ArgumentNullException(nameof(recordingEngine));
            return CreateCore(recordingEngine, settings, logger);
        }

        public static MomentsCore CreateMockDevelopmentDefault(RecordingSettings? settings = null, IMomentsLogger? logger = null)
        {
            var safeSettings = settings ?? new RecordingSettings();
            safeSettings.Normalize();
            var safeLogger = logger ?? new NullMomentsLogger();
            var ringBufferBytes = EstimateRingBufferBytes(safeSettings);
            var ringBuffer = new InMemoryRingBuffer(ringBufferBytes, TimeSpan.FromSeconds(safeSettings.RingBufferDurationSeconds));
            var recordingEngine = new MockRecordingEngine(ringBuffer, safeLogger);

            safeLogger.Warning("Moments is using MockRecordingEngine. It creates placeholder clip files only; inject a real IRecordingEngine for playable capture.");
            return CreateCore(recordingEngine, safeSettings, safeLogger);
        }

        private static MomentsCore CreateCore(IRecordingEngine recordingEngine, RecordingSettings? settings, IMomentsLogger? logger)
        {
            var safeSettings = settings ?? new RecordingSettings();
            safeSettings.Normalize();
            var safeLogger = logger ?? new NullMomentsLogger();
            Directory.CreateDirectory(safeSettings.StoragePath);

            var repository = new FileClipMetadataRepository(safeSettings.StoragePath, safeLogger);
            var storagePolicy = new StoragePolicy
            {
                MaxStorageMb = safeSettings.MaxStorageMb,
                RetentionDays = safeSettings.RetentionDays,
                DeleteNonFavoritesFirst = safeSettings.DeleteNonFavoritesFirst
            };
            var storageManager = new StorageManager(safeSettings.StoragePath, repository, storagePolicy, safeLogger);
            var detector = new WeightedHighlightDetector();
            detector.AddDetector(new AudioPeakHighlightDetector(), 0.4f);
            detector.AddDetector(new SceneChangeHighlightDetector(), 0.6f);

            return new MomentsCore(recordingEngine, repository, detector, storageManager, new PlaceholderClipExportService(), safeLogger);
        }

        private static long EstimateRingBufferBytes(RecordingSettings settings)
        {
            double bytesPerSecond = settings.BitrateMbps * 1024d * 1024d / 8d;
            double audioBytesPerSecond = settings.RecordAudio ? settings.AudioSampleRate * settings.AudioChannels * 2d : 0d;
            return (long)((bytesPerSecond + audioBytesPerSecond) * settings.RingBufferDurationSeconds);
        }
    }
    #endregion
}
