using System;
using System.IO;
using System.Linq;
using System.Text;
using RiftManager.Core;

string directory = Path.Combine(Path.GetTempPath(), "rift-history-test-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(directory);
int passed = 0;
void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
    passed++;
}
try
{
    var library = new PurchaseLibrary(Path.Combine(directory, "Library"));
    var bank = new StoreApp(123, "Банк, исторический", "ru.test.bank", "", KnownOwned: true);
    var first = library.Merge("account-a", new[] { bank });
    Check(first.Count == 1 && first[0].KnownOwned, "Current Apple record must retain ownership.");
    var refresh = library.Merge("account-a", Array.Empty<StoreApp>());
    Check(refresh.Count == 1 && !refresh[0].KnownOwned, "Missing record must remain non-authoritative metadata.");
    Check(library.Merge("account-b", Array.Empty<StoreApp>()).Count == 0, "Account isolation failed.");
    string file = Path.Combine(directory, "test.csv");
    PurchaseLibrary.ExportCsv(file, first);
    var csv = PurchaseLibrary.ReadCsv(file);
    Check(csv.Count == 1 && csv[0].Name == bank.Name && csv[0].BundleId == bank.BundleId, "CSV round trip failed.");
    Check(!csv[0].KnownOwned, "Import must not create ownership.");
    File.WriteAllText(file, "App ID;Bundle ID;Name\n124;ru.test.app;\"Название; с кавычками\"".Replace("\n", "\n"), Encoding.Unicode);
    Check(PurchaseLibrary.ReadCsv(file).Single().Name == "Название; с кавычками", "UTF-16 CSV failed.");
    File.WriteAllText(file, "App ID\tBundle ID\tName\n125\tru.test.tab\tТест".Replace("\t","\t").Replace("\n","\n"));
    Check(PurchaseLibrary.ReadCsv(file).Single().AdamId == 125, "Tab CSV failed.");
    File.WriteAllText(file, "App ID,Bundle ID,Name\n126,ru.a,A\n126,ru.b,B".Replace("\n","\n"));
    bool rejected = false;
    try { PurchaseLibrary.ReadCsv(file); } catch (IOException) { rejected = true; }
    Check(rejected, "Conflicting identifiers must be rejected.");
    PurchaseLibrary.ExportCsv(file, new[] { bank with { Name = "=formula()" } });
    Check(File.ReadAllText(file).Contains("'=formula()"), "CSV formula protection failed.");
    Check(library.Merge("account-a", new[] { bank }).Single().KnownOwned, "Refresh must restore confirmed ownership.");
    Check(InstallProgress.ReadPercent("Install 42.5%") == 42.5, "Text installation percentage failed.");
    Check(InstallProgress.ReadPercent("{\"PercentComplete\":73}") == 73, "JSON percentage failed.");
    Check(InstallProgress.ReadPercent("{\"percent\":\"30\"}") == null, "String percentages must not crash.");
    Check(InstallProgress.ReadPercent("HTTP 200; waiting") == null, "Progress must never be fabricated.");
    Check(InstallProgress.ReadPercent("120%") == null, "Out of range percentage accepted.");
    Console.WriteLine($"Passed {passed} purchase library regression checks.");
}
finally { Directory.Delete(directory, recursive:true); }
