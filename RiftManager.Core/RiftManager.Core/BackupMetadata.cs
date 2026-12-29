using System;

namespace RiftManager.Core;

public sealed record BackupMetadata(string DisplayName, string DeviceName, string IosVersion, string Udid, DateTimeOffset CreatedAt, long? SizeBytes = null, bool? Encrypted = null);
