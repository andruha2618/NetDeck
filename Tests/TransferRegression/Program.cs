using System.IO.Compression;
using RiftManager.Core;
int passed = 0;
void Check(bool valid, string message) { if (!valid) throw new Exception(message); passed++; }
void Reject(Action action, string message) { try { action(); } catch (Exception e) when (e is InvalidDataException or OperationCanceledException) { passed++; return; } throw new Exception(message); }
string directory = Path.Combine(Path.GetTempPath(), "netdeck-ipa-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(directory);
string Package(string name, bool duplicate = false, bool unsafePath = false, bool binary = true)
{
    string path = Path.Combine(directory, name + ".ipa");
    using var file = File.Create(path); using var zip = new ZipArchive(file, ZipArchiveMode.Create);
    void Entry(string name, byte[] bytes) { using var output = zip.CreateEntry(name, CompressionLevel.NoCompression).Open(); output.Write(bytes); }
    byte[] plist = System.Text.Encoding.UTF8.GetBytes("<?xml version=\"1.0\"?><plist><dict><key>CFBundleIdentifier</key><string>com.test.fixture</string><key>CFBundleExecutable</key><string>Fixture</string><key>MinimumOSVersion</key><string>16.0</string><key>CFBundleShortVersionString</key><string>1.2</string></dict></plist>");
    Entry("Payload/Fixture.app/Info.plist", plist);
    if (binary) Entry("Payload/Fixture.app/Fixture", new byte[] { 0xcf, 0xfa, 0xed, 0xfe, 1, 2, 3, 4 });
    if (duplicate) Entry("Payload/Other.app/Info.plist", plist);
    if (unsafePath) Entry("../outside", new byte[] {1});
    return path;
}
try
{
    string good = Package("valid");
    Check(IpaValidator.Validate(good, "17.0", "com.test.fixture").Version == "1.2", "Valid IPA was rejected");
    Check(IpaValidator.Validate(good, "16.0.0").MinimumOS == "16.0", "Equivalent iOS versions rejected");
    Reject(() => IpaValidator.Validate(good, "15.0"), "Old iOS was accepted");
    Reject(() => IpaValidator.Validate(good, expectedBundleId: "com.wrong.app"), "Wrong app accepted");
    Reject(() => IpaValidator.Validate(Package("multiple", duplicate: true)), "Multiple main app bundles accepted");
    Reject(() => IpaValidator.Validate(Package("unsafe", unsafePath: true)), "Unsafe paths accepted");
    Reject(() => IpaValidator.Validate(Package("missing", binary: false)), "Missing executable accepted");
    using var cancel = new CancellationTokenSource(); cancel.Cancel();
    Reject(() => IpaValidator.Validate(good, cancellationToken: cancel.Token), "Cancellation ignored");
    string corrupt = Package("corrupt"); var bytes = File.ReadAllBytes(corrupt);
    var marker = new byte[] { 0xcf, 0xfa, 0xed, 0xfe, 1, 2, 3, 4 };
    int offset = bytes.AsSpan().IndexOf(marker); Check(offset >= 0, "Fixture binary missing"); bytes[offset + 7] = 9; File.WriteAllBytes(corrupt, bytes);
    Reject(() => IpaValidator.Validate(corrupt), "Corrupt entry CRC accepted");
    var control = new DownloadControl();
    try { await control.SetPausedAsync(true); throw new Exception("Unstarted pause accepted"); } catch (InvalidOperationException) { passed++; }
    int calls = 0; control.Bind((paused, ct) => { ct.ThrowIfCancellationRequested(); calls++; return Task.CompletedTask; });
    await control.SetPausedAsync(true); Check(control.IsPaused && calls == 1, "Pause not acknowledged");
    await control.SetPausedAsync(false); Check(!control.IsPaused && calls == 2, "Resume not acknowledged");
    control.Bind((paused, ct) => throw new IOException("Transport failed"));
    try { await control.SetPausedAsync(true); throw new Exception("Failed pause accepted"); } catch (IOException) { Check(!control.IsPaused, "Failed pause changed state"); }
    control.Bind(null); Check(!control.IsReady, "Finished job retained transport");
    Console.WriteLine($"Passed {passed} IPA integrity and download control checks.");
}
finally { Directory.Delete(directory, true); }
