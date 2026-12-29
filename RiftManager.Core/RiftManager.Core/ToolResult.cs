namespace RiftManager.Core;

public sealed record ToolResult(int ExitCode, string Output)
{
	public bool Success => ExitCode == 0;
}
