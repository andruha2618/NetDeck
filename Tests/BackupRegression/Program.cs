using RiftManager.Core;
int count = 0;
void Check(bool valid) { if (!valid) throw new Exception("Backup metadata regression"); count++; }
string directory = Path.Combine(Path.GetTempPath(), "netdeck-backup-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(directory);
try
{
    string path = Path.Combine(directory, "Manifest.plist");
    foreach (bool encrypted in new[] { true, false })
    {
        File.WriteAllText(path, $"<plist><dict><key>IsEncrypted</key><{encrypted.ToString().ToLowerInvariant()}/></dict></plist>");
        Check(BackupManifest.IsEncrypted(path) == encrypted);
    }
    File.WriteAllText(path, "<plist><dict><key>SnapshotState</key><string>finished</string></dict></plist>");
    Check(BackupManifest.IsEncrypted(path) == null); Check(BackupManifest.SnapshotState(path) == "finished");
    foreach (string value in new[] { "true", " true\n", "1" }) Check(BackupManifest.ParseDeviceEncryptionState(value) == true);
    foreach (string value in new[] { "false", "FALSE", "0" }) Check(BackupManifest.ParseDeviceEncryptionState(value) == false);
    foreach (string value in new[] { "", "ERROR: no device", "unknown" }) Check(BackupManifest.ParseDeviceEncryptionState(value) == null);
    File.WriteAllText(path, "<plist><dict><key>IsEncrypted</key><string>false</string></dict></plist>"); Check(BackupManifest.IsEncrypted(path) == null);
    Console.WriteLine($"Passed {count} backup metadata checks.");
}
finally { Directory.Delete(directory, true); }
