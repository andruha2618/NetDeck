using System.Text.Json;
using RiftManager.Core;

const string signedIn = """{"ok":true,"state":{"State":"signed-in","Account":{"email":"fixture@example.invalid","dsid":"12345"}}} """;
const string signedOut = """{"ok":true,"state":{"State":"signed-out"}}""";
const string waiting = """{"ok":false,"state":{"State":"waiting-for-code"},"error":{"code":"two-factor-required","stage":"2fa"}}""";
int passed = 0;
void Check(bool value,string title){if(!value)throw new Exception(title);passed++;}
async Task Throws<T>(Func<Task> action,string title) where T:Exception {try{await action();}catch(T){passed++;return;}throw new Exception(title);}
Task<string?> NoCode() => throw new Exception("Unexpected code prompt");

using(var t=new Fake("""{"ok":true,"country":"US","state":{"State":"signed-in","Account":{"email":"fixture@example.invalid","dsid":"12345"}}}""")){
 using var s=new NetDeckAccountSession(t);
 Check(await s.GetCountryAsync(default)=="us","Artwork catalog ignored the signed-in account country.");
}
using(var t=new Fake(signedIn)){
 using var s=new NetDeckAccountSession(t);
 await Throws<IOException>(async()=>{await s.GetCountryAsync(default);},"Missing country silently selected a region for artwork.");
}

foreach(var stage in new[]{"download-manifest-cross-region","download-cross-region-license"}){
 string directory=Path.Combine(Path.GetTempPath(),"netdeck-cross-region-"+Guid.NewGuid().ToString("N"));
 using var t=new Fake("""{"ok":true,"job":"queued"}""",JsonSerializer.Serialize(new{ok=false,job="failed",message="Служебная проверка прежней покупки: "+stage,error=new{code=stage.EndsWith("license")?"unavailable":"invalid-response",stage,httpStatus=stage.EndsWith("license")?200:403}}));
 using var s=new NetDeckAccountSession(t);
 try{
  try{await s.DownloadAsync(new StoreApp(12,"Historical","com.test.historical","",KnownOwned:true),directory,false,null,default);throw new Exception("Refused download reported success.");}
  catch(IOException error){Check(error.Message.Contains(stage) && error.Message.Contains("Служебная проверка прежней покупки"),"Cross-region error was lost at Windows boundary.");}
  Check(t.Actions.SequenceEqual(new[]{"download","status","cancel","forget"}),"Cross-region refusal retried, signed out or attempted a purchase.");
 }finally{if(Directory.Exists(directory))Directory.Delete(directory,true);}
}

using(var t=new Fake("""{"ok":false,"message":"Диагностика: start-request/tls. Вход не подтверждён.","error":{"code":"network-failure","stage":"auth-machine-compat-initial-provision"}}""")){
 using var s=new NetDeckAccountSession(t);
 try{await s.LoginAsync("fixture@example.invalid","synthetic-password",NoCode,null,default);throw new Exception("Provisioning failure accepted.");}
 catch(IOException ex){Check(ex.Message.Contains("start-request/tls") && ex.Message.Contains("network-failure/auth-machine-compat-initial-provision"),"Detailed provisioning diagnostic was lost before logging.");}
 Check(t.Actions.SequenceEqual(new[]{"signin","cancel-auth"}),"Provisioning failure must cancel auth without automatic retry.");
}

using(var t=new Fake(signedIn,signedIn)){
 using var s=new NetDeckAccountSession(t);
 await s.LoginAsync("fixture@example.invalid","synthetic-password",NoCode,null,default);
 Check(t.Actions.SequenceEqual(new[]{"signin","state"}),"Successful login must verify state.");
 Check(t.Requests[0].GetProperty("password").GetString()=="synthetic-password","Password did not reach the private transport.");
}
using(var t=new Fake(waiting,signedIn,signedIn)){
 using var s=new NetDeckAccountSession(t);int prompts=0;
 await s.LoginAsync("fixture@example.invalid","synthetic-password",()=>{prompts++;return Task.FromResult<string?>("123 456");},null,default);
 Check(prompts==1,"2FA callback count.");
 Check(t.Actions.SequenceEqual(new[]{"signin","verify","state"}),"2FA operation order.");
 Check(t.Requests[1].GetProperty("code").GetString()=="123456","2FA normalization.");
 Check(!t.Requests[1].TryGetProperty("password",out _),"2FA must not retransmit password through UI transport.");
}
using(var t=new Fake("""{"ok":false,"error":{"code":"invalid-credentials","stage":"auth"}}""")){
 using var s=new NetDeckAccountSession(t);
 await Throws<IOException>(()=>s.LoginAsync("fixture@example.invalid","wrong",NoCode,null,default),"Invalid password accepted.");
 Check(t.Actions.SequenceEqual(new[]{"signin","cancel-auth"}),"Failed login challenge cleanup.");
}
using(var t=new Fake("""{"ok":false,"error":{"code":"invalid-response","stage":"auth","httpStatus":201}}""")){
 using var s=new NetDeckAccountSession(t);
 await Throws<IOException>(()=>s.LoginAsync("fixture@example.invalid","synthetic-password",NoCode,null,default),"HTTP 201 must not invent 2FA.");
}
foreach(var response in new[]{signedOut,"""{"ok":true,"state":{"State":"signed-in","Account":{"email":"fixture@example.invalid"}}}"""}){
 using var t=new Fake(response);using var s=new NetDeckAccountSession(t);
 await Throws<IOException>(()=>s.LoginAsync("fixture@example.invalid","synthetic-password",NoCode,null,default),"Unconfirmed account accepted.");
}
using(var t=new Fake(waiting)){
 using var s=new NetDeckAccountSession(t);
 await Throws<ArgumentException>(()=>s.LoginAsync("fixture@example.invalid","synthetic-password",()=>Task.FromResult<string?>("１２３４５６"),null,default),"Non-ASCII 2FA accepted.");
 Check(!t.Actions.Contains("verify"),"Invalid code was sent.");
}
using(var t=new Fake(waiting)){
 using var s=new NetDeckAccountSession(t);
 await Throws<OperationCanceledException>(()=>s.LoginAsync("fixture@example.invalid","synthetic-password",()=>Task.FromResult<string?>(null),null,default),"Closed code prompt did not cancel.");
 Check(t.Actions.Last()=="cancel-auth","Closed code prompt left a challenge.");
}
using(var t=new Fake(waiting)){
 using var s=new NetDeckAccountSession(t);using var cancel=new CancellationTokenSource();
 await Throws<OperationCanceledException>(()=>s.LoginAsync("fixture@example.invalid","synthetic-password",()=>{cancel.Cancel();return new TaskCompletionSource<string?>().Task;},null,cancel.Token),"Code dialog cancellation hangs.");
}
using(var t=new Fake(signedOut)){
 using var s=new NetDeckAccountSession(t);
 Check(await s.GetAccountAsync(default)==null,"Fresh process restored old credentials.");
 await s.LogoutAsync(default);
 Check(t.Actions.SequenceEqual(new[]{"state","logout"}),"Wrong account lifecycle actions.");
}
using(var t=new Fake("""{"ok":true}""")){
 using var s=new NetDeckAccountSession(t);
 Check((await s.GetPurchasesAsync(default,null)).Count==0,"Empty native history rejected.");
 await Throws<ArgumentException>(()=>s.ListVersionsAsync(0,default),"Invalid version request accepted.");
 await Throws<InvalidOperationException>(()=>s.DownloadAsync(new StoreApp(1,"Paid","com.test","Developer",Price:1m),"unused",true,null,default),"Paid acquisition attempted.");
 Check(t.Actions.Count==1,"Rejected actions reached backend.");
}
using(var t=new Fake("""{"ok":true,"apps":[{"id":"12","name":"Fixture","bundleId":"com.test.fixture","ownership":"apple-history"},{"id":"12","name":"Duplicate"}]}""")){
 using var s=new NetDeckAccountSession(t);int callbacks=0;
 var apps=await s.GetPurchasesAsync(default,(_,_)=>{callbacks++;return Task.CompletedTask;});
 Check(apps.Count==1 && apps[0].KnownOwned,"Confirmed purchase merge failed.");
 Check(callbacks==1,"History callback count.");
}
using(var stream=new MemoryStream(System.Text.Encoding.UTF8.GetBytes("one\ntwo\n")))
using(var reader=new StreamReader(stream)){
 Check(await NetDeckAuthClient.ReadReplyAsync(reader,default)=="one","First frame parse.");
 Check(await NetDeckAuthClient.ReadReplyAsync(reader,default)=="two","Buffered frame lost.");
 await Throws<IOException>(async()=>{await NetDeckAuthClient.ReadReplyAsync(reader,default);},"EOF accepted as a response.");
}
string downloadDirectory=Path.Combine(Path.GetTempPath(),"netdeck-auth-test-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(downloadDirectory);
try{
 var app=new StoreApp(12,"Fixture","com.test.fixture","");
 using(var t=new Fake("""{"ok":true,"job":"queued"}""","""{"ok":true,"job":"completed","progress":{"Received":3,"Total":3}}""")){
  t.OnRequest=q=>{if(q.GetProperty("action").GetString()=="download")File.WriteAllBytes(q.GetProperty("destination").GetString()!,new byte[]{1,2,3});};
  using var s=new NetDeckAccountSession(t);
  string path=await s.DownloadAsync(app,downloadDirectory,false,null,default);
  Check(File.ReadAllBytes(path).SequenceEqual(new byte[]{1,2,3}),"Confirmed download was not published.");
  Check(t.Actions.SequenceEqual(new[]{"download","status","forget"}),"Completed job was not released.");
  Check(t.Requests[0].GetProperty("allowFreeLicense").ValueKind==JsonValueKind.False,"Download silently acquired a license.");
 }
 using(var t=new Fake("""{"ok":true,"job":"queued"}""","""{"ok":false,"job":"failed","error":{"code":"integrity-failure","stage":"download"}}""")){
  using var s=new NetDeckAccountSession(t);
  await Throws<IOException>(()=>s.DownloadAsync(app,downloadDirectory,false,null,default),"Failed download reported success.");
  Check(File.ReadAllBytes(Path.Combine(downloadDirectory,"Fixture-12.ipa")).SequenceEqual(new byte[]{1,2,3}),"Failed download replaced existing IPA.");
  Check(t.Actions.TakeLast(2).SequenceEqual(new[]{"cancel","forget"}),"Failed job cleanup was not requested.");
 }
 using(var t=new Fake()){
  using var cancel=new CancellationTokenSource();
  t.OnRequest=q=>{if(q.GetProperty("action").GetString()=="download"){cancel.Cancel();throw new OperationCanceledException(cancel.Token);}};
  using var s=new NetDeckAccountSession(t);
  await Throws<OperationCanceledException>(()=>s.DownloadAsync(app,downloadDirectory,false,null,cancel.Token),"Canceled acknowledgement reported success.");
  Check(t.Actions.SequenceEqual(new[]{"download","cancel","forget"}),"Canceled acknowledgement left an untracked job.");
 }
 Check(Directory.GetFiles(downloadDirectory).Length==1,"Partial IPA was retained.");
}finally{Directory.Delete(downloadDirectory,true);}
using(var t=new Fake("""{"ok":true,"job":"queued"}""", """{"ok":true,"job":"running","progress":{"received":1,"total":3,"stage":"downloading"}}""", """{"ok":true,"job":"paused","progress":{"received":1,"total":3,"stage":"downloading"}}""", """{"ok":true,"job":"completed","progress":{"received":3,"total":3,"stage":"completed"}}""")){
 string directory=Path.Combine(Path.GetTempPath(),"netdeck-control-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(directory);
 try{
  var control=new DownloadControl();int tick=0;
  t.OnRequest=q=>{if(q.GetProperty("action").GetString()=="download")File.WriteAllBytes(q.GetProperty("destination").GetString()!,new byte[]{1,2,3});};
  using var session=new NetDeckAccountSession(t);
  await session.DownloadAsync(new StoreApp(77,"Control fixture","com.test.control",""),directory,false,(received,speed,total)=>{
   if(tick++==0){Check(control.IsReady,"Control not bound to active job.");Check(control.Stage=="downloading","Native stage not decoded.");control.SetPausedAsync(true).GetAwaiter().GetResult();Check(control.IsPaused,"Pause not acknowledged.");}
   else if(tick==2){Check(control.IsPaused,"Paused status not decoded.");control.SetPausedAsync(false).GetAwaiter().GetResult();Check(!control.IsPaused,"Resume not acknowledged.");}
  },default,control);
  Check(!control.IsReady,"Completed job retained command handle.");
  Check(t.Actions.SequenceEqual(new[]{"download","status","pause","status","resume","status","forget"}),"Pause/resume targeted an incorrect lifecycle.");
 }finally{Directory.Delete(directory,true);}
}
Console.WriteLine($"Passed {passed} authentication boundary checks.");

sealed class Fake(params string[] replies):INetDeckAuthTransport{
 private readonly Queue<string> _replies=new(replies);
 public List<string> Actions {get;}=new();
 public List<JsonElement> Requests {get;}=new();
 public Action<JsonElement>? OnRequest {get;set;}
 public Task<JsonDocument> CallAsync(object request,CancellationToken ct){
  ct.ThrowIfCancellationRequested();
  var data=JsonSerializer.SerializeToElement(request);string action=data.GetProperty("action").GetString()!;
  Actions.Add(action);Requests.Add(data);
  OnRequest?.Invoke(data);
  string reply=action is "cancel-auth" or "logout" or "cancel" or "forget" or "pause" or "resume" ? "{\"ok\":true}" : _replies.Dequeue();
  return Task.FromResult(JsonDocument.Parse(reply));
 }
 public void Dispose(){}
}
