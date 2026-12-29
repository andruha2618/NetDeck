using System.Buffers.Binary;
using System.IO.Compression;
using System.Reflection;
using System.Text.Json;
using System.Xml.Linq;
using RiftManager.Core;
using RiftManager.App;

int passed=0;
void Check(bool value,string name){if(!value)throw new Exception(name);passed++;}
using(var json=JsonDocument.Parse("""{"artworkUrl100":"https://is1-ssl.mzstatic.com/a/100x100bb.jpg","artworkUrl512":"https://is1-ssl.mzstatic.com/a/512x512bb.jpg"}"""))
 Check(ImageQuality.ArtworkUrl(json.RootElement)!.Contains("512x512"),"Low-resolution artwork preferred.");
Check(ImageQuality.LargerArtworkUrl("https://is1-ssl.mzstatic.com/a/100x100bb.jpg?cache=public")=="https://is1-ssl.mzstatic.com/a/512x512bb.jpg?cache=public","Apple image upgrade lost path or query.");
foreach(string url in new[]{"https://other.invalid/100x100bb.jpg","http://is1-ssl.mzstatic.com/a/100x100bb.jpg","https://is1-ssl.mzstatic.com.evil.invalid/a/100x100bb.jpg","https://is1-ssl.mzstatic.com/a/1024x1024bb.jpg"})
 Check(ImageQuality.LargerArtworkUrl(url)==url,"Non-Apple or already large artwork was rewritten.");
foreach(double dpi in new[]{1,1.25,1.5,2,3,4}){
 Check(ImageQuality.DecodePixels(142,dpi,4000)==(int)Math.Ceiling(142*dpi),"DPI thumbnail density is wrong.");
 Check(ImageQuality.DecodePixels(142,dpi,24)==24,"Small source was artificially enlarged.");
}
foreach(var size in new[]{(4000,2000),(2000,4000),(1800,1800),(32,16)}){
 var crop=ImageQuality.FillCrop(size.Item1,size.Item2,142,124);
 Check(crop.X>=0 && crop.Y>=0 && crop.X+crop.Width<=size.Item1 && crop.Y+crop.Height<=size.Item2,"Crop escaped the source.");
 Check(Math.Abs((double)crop.Width/crop.Height-142.0/124)<2.0/Math.Min(crop.Width,crop.Height),"Thumbnail fill ratio is wrong.");
}
byte[] Png(int width,int height){var data=new byte[32];new byte[]{137,80,78,71,13,10,26,10}.CopyTo(data,0);"IHDR"u8.CopyTo(data.AsSpan(12));BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(16), (uint)width);BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(20),(uint)height);return data;}
Check(ImageQuality.PixelSize(Png(180,180))==(180,180),"PNG header dimensions lost.");
Check(ImageQuality.PixelSize(new byte[]{0xff,0xd8,0xff,0xc0,0,8,8,2,0,2,0,1})==(512,512),"JPEG artwork dimensions lost.");
foreach(var bytes in new[]{Array.Empty<byte>(),new byte[]{0xff,0xd8,0xff},Png(0,0)})Check(ImageQuality.PixelSize(bytes)==(0,0),"Invalid dimensions accepted.");
var readIcon=typeof(IpaPackageReader).GetMethod("ReadIcon",BindingFlags.NonPublic|BindingFlags.Static)!;
foreach(bool artwork in new[]{false,true}){
 using var memory=new MemoryStream();
 var small=Png(40,40);var large=Png(180,180);var expected=artwork?Png(512,512):large;
 using(var zip=new ZipArchive(memory,ZipArchiveMode.Create,true)){
  foreach(var pair in new[]{("Payload/Test.app/AppIcon20x20@2x.png",small),("Payload/Test.app/AppIcon60x60@3x.png",large)})using(var stream=zip.CreateEntry(pair.Item1).Open())stream.Write(pair.Item2);
  if(artwork)using(var stream=zip.CreateEntry("iTunesArtwork").Open())stream.Write(expected);
 }
 memory.Position=0;
 using var archive=new ZipArchive(memory,ZipArchiveMode.Read);
 var fields=new Dictionary<string,XElement>{{"CFBundleIcons",XElement.Parse("<dict><key>CFBundlePrimaryIcon</key><dict><key>CFBundleIconFiles</key><array><string>AppIcon</string></array></dict></dict>")}};
 var bytes=(byte[]?)readIcon.Invoke(null,new object[]{archive,"Payload/Test.app/",fields});
 Check(bytes is not null && bytes.SequenceEqual(expected),"IPA chose the first small icon instead of the largest available image.");
}
using(var handler=new CatalogHandler())using(var client=new HttpClient(handler)){
 var found=await StoreArtworkCatalog.LookupAsync(client,new long[]{12,34},"DE",default);
 Check(handler.Queries.SequenceEqual(new[]{"de:12,34","us:34"}),"Artwork lookup ignored account region or fetched resolved IDs again.");
 Check(found.Count==2 && found[12].Contains("512x512") && found[34].Contains("512x512"),"High-resolution cross-region artwork missing.");
}
Console.WriteLine($"Passed {passed} image-quality checks.");
sealed class CatalogHandler:HttpMessageHandler{
 public List<string> Queries{get;}=new();
 protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct){
  if(request.Headers.Authorization!=null || request.Headers.Contains("Cookie"))throw new Exception("Credentials sent to public artwork service.");
  var query=request.RequestUri!.Query.TrimStart('?').Split('&').Select(p=>p.Split('=',2)).ToDictionary(p=>p[0],p=>Uri.UnescapeDataString(p[1]));
  Queries.Add(query["country"]+":"+query["id"]);long id=query["country"]=="de"?12:34;
  string json=JsonSerializer.Serialize(new{results=new[]{new{trackId=id,artworkUrl100=$"https://is1-ssl.mzstatic.com/{id}/100x100bb.jpg",artworkUrl512=$"https://is1-ssl.mzstatic.com/{id}/512x512bb.jpg"}}});
  return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK){Content=new StringContent(json)});
 }
}
