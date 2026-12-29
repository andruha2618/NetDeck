namespace RiftManager.Core;

public sealed record MediaImportProgress(string Stage, long Completed, long Total, int ItemsCompleted, int ItemsTotal);
