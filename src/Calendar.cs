using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Diagnostics;

namespace DeskCalendar {
    public sealed class Config {
        public string Mode = "api", Secret = "", OAuth = "", Monitor = "", Corner = "Top right";
        public string CalendarId = "primary";
        public int Width = 390, Count = 4, RefreshMinutes = 60, OffsetX = 0, OffsetY = 0;
        public bool Embed = true;
    }
    internal static class Store {
        public static readonly string Root = AppDomain.CurrentDomain.BaseDirectory;
        static JavaScriptSerializer Json { get { return new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 }; } }
        public static string Protect(string text) { return String.IsNullOrEmpty(text) ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(text), null, DataProtectionScope.CurrentUser)); }
        public static string Unprotect(string text) { return String.IsNullOrEmpty(text) ? "" : Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(text), null, DataProtectionScope.CurrentUser)); }
        public static Config Load() { try { return Json.Deserialize<Config>(File.ReadAllText(Path.Combine(Root,"settings.json"))) ?? new Config(); } catch { return new Config(); } }
        public static void Save(Config c) { Directory.CreateDirectory(Root); File.WriteAllText(Path.Combine(Root,"settings.json"), Json.Serialize(c), Encoding.UTF8); }
        // A cache belongs to one calendar and one OAuth authorization only.
        static string CachePath { get { return Path.Combine(Root,"api-cache-v108.dat"); } }
        static string CacheKey(Config c) {
            using(var sha=SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes((c.CalendarId??"")+"\n"+(c.OAuth??""))));
        }
        public static void SaveCache(Config c, List<CalendarEvent> events) {
            try {
                var rows = events.Select(e => new Dictionary<string,object>{{"title",e.Title},{"location",e.Location},{"start",e.Start.ToString("o")},{"end",e.End.ToString("o")},{"allDay",e.AllDay},{"colorId",e.ColorId},{"accent",e.AccentHex}}).ToList();
                File.WriteAllText(CachePath,Protect(Serialize(new Dictionary<string,object>{{"source",CacheKey(c)},{"items",rows}})));
            } catch { }
        }
        static Dictionary<string,object> ReadCache(Config c) {
            var data=Parse(Unprotect(File.ReadAllText(CachePath)));
            if((string)data["source"]!=CacheKey(c))throw new InvalidOperationException("Cache belongs to another calendar or authorization.");
            return data;
        }
        public static List<CalendarEvent> LoadCache(Config c) {
            try {
                var data=ReadCache(c);
                return ((System.Collections.IEnumerable)data["items"]).Cast<Dictionary<string,object>>().Select(x=>new CalendarEvent {Title=(string)x["title"],Location=(string)x["location"],Start=DateTimeOffset.Parse((string)x["start"],CultureInfo.InvariantCulture),End=DateTimeOffset.Parse((string)x["end"],CultureInfo.InvariantCulture),AllDay=(bool)x["allDay"],ColorId=(string)x["colorId"],AccentHex=(string)x["accent"]}).ToList();
            } catch { return new List<CalendarEvent>(); }
        }
        public static DateTime? CacheTime(Config c){try{ReadCache(c);return File.GetLastWriteTime(CachePath);}catch{return null;}}
        public static void ClearCache() { try { File.Delete(CachePath); } catch {} }
        public static Dictionary<string,object> Parse(string s) { return Json.Deserialize<Dictionary<string,object>>(s); }
        public static string Serialize(object o) { return Json.Serialize(o); }
    }
    internal static class CalendarSource {
        public static List<CalendarEvent> Fetch(Config c, out string warning) {
            warning="";
            if(String.IsNullOrEmpty(c.OAuth)) throw new InvalidOperationException("Sign in to Google Calendar in Settings first.");
            return GoogleApi.Fetch(c,out warning);
        }
    }
    internal static class Net {
        public static string Get(string url,string token) { return Request(url,null,token); }
        public static string Post(string url,Dictionary<string,string> data) {return Request(url,String.Join("&",data.Select(p=>Uri.EscapeDataString(p.Key)+"="+Uri.EscapeDataString(p.Value))),null);}
        static string Request(string url,string body,string token) {
            var r=(HttpWebRequest)WebRequest.Create(url); r.Timeout=20000; r.ReadWriteTimeout=20000; r.UserAgent="NotionDeskCalendar/1.1.0"; r.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate; r.AllowAutoRedirect=false;
            if(token!=null) r.Headers[HttpRequestHeader.Authorization]="Bearer "+token;
            if(body!=null){r.Method="POST";r.ContentType="application/x-www-form-urlencoded";byte[] b=Encoding.UTF8.GetBytes(body);r.ContentLength=b.Length;using(var s=r.GetRequestStream())s.Write(b,0,b.Length);}
            try { using(var response=(HttpWebResponse)r.GetResponse()) using(var stream=response.GetResponseStream()) using(var reader=new StreamReader(stream,Encoding.UTF8)) {char[] buf=new char[8192];var result=new StringBuilder();int n;while((n=reader.Read(buf,0,buf.Length))>0){result.Append(buf,0,n);if(result.Length>16*1024*1024)throw new InvalidOperationException("Calendar response too large.");}return result.ToString();} }
            catch(WebException ex){if(ex.Response!=null){using(var resp=(HttpWebResponse)ex.Response){throw new InvalidOperationException("Calendar service returned HTTP "+(int)resp.StatusCode+". Check the connection or sign in again.");}}throw new InvalidOperationException("Calendar network request failed. Check your connection.");}
        }
    }
    internal static class GoogleApi {
        const string TokenUrl="https://oauth2.googleapis.com/token";
        static string Get(Dictionary<string,object> d,string key) { object v;return d.TryGetValue(key,out v)&&v!=null?Convert.ToString(v,CultureInfo.InvariantCulture):""; }
        static string Random() { byte[] b=new byte[32];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(b);return B64(b); }
        static string B64(byte[] b) {return Convert.ToBase64String(b).TrimEnd('=').Replace('+','-').Replace('/','_');}
        public static string Authorize(string jsonPath, string calendarId) {
            var root=Store.Parse(File.ReadAllText(jsonPath)); object raw;
            if(!root.TryGetValue("installed",out raw))throw new InvalidOperationException("Choose a Google OAuth Desktop app client JSON file.");
            var client=(Dictionary<string,object>)raw;string id=Get(client,"client_id"),secret=Get(client,"client_secret");if(id.Length==0)throw new InvalidOperationException("Client ID is missing.");
            var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();
            try {
                string redirect="http://127.0.0.1:"+((IPEndPoint)listener.LocalEndpoint).Port+"/";
                string state=Random(),verifier=Random(),challenge;using(var sha=SHA256.Create())challenge=B64(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier)));
                var q=new Dictionary<string,string>{{"client_id",id},{"redirect_uri",redirect},{"response_type","code"},{"scope","https://www.googleapis.com/auth/calendar.events.readonly https://www.googleapis.com/auth/calendar.calendarlist.readonly"},{"access_type","offline"},{"prompt","consent"},{"state",state},{"code_challenge",challenge},{"code_challenge_method","S256"}};
                Process.Start("https://accounts.google.com/o/oauth2/v2/auth?"+String.Join("&",q.Select(x=>Uri.EscapeDataString(x.Key)+"="+Uri.EscapeDataString(x.Value))));
                DateTime until=DateTime.UtcNow.AddMinutes(3);string code="";
                while(DateTime.UtcNow<until && code.Length==0){if(!listener.Pending()){Thread.Sleep(200);continue;}using(var tcp=listener.AcceptTcpClient()){tcp.ReceiveTimeout=3000;tcp.SendTimeout=3000;using(var stream=tcp.GetStream()){var reader=new StreamReader(stream,Encoding.ASCII);string line=reader.ReadLine(); if(String.IsNullOrEmpty(line))continue;string[] parts=line.Split(' ');if(parts.Length<2||!parts[1].StartsWith("/"))continue;var query=System.Web.HttpUtility.ParseQueryString(new Uri("http://localhost"+parts[1]).Query);bool ok=query["state"]==state&&!String.IsNullOrEmpty(query["code"]);string msg=ok?"Authorization received. Return to Notion Desk Calendar.":"No valid authorization received.";byte[] html=Encoding.UTF8.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: text/plain; charset=utf-8\r\nContent-Length: "+Encoding.UTF8.GetByteCount(msg)+"\r\nConnection: close\r\n\r\n"+msg);stream.Write(html,0,html.Length);if(ok)code=query["code"];else if(query["state"]==state&&!String.IsNullOrEmpty(query["error"]))throw new InvalidOperationException("Google sign-in was declined.");}}}
                if(code.Length==0)throw new InvalidOperationException("Google sign-in timed out.");
                var token=Store.Parse(Net.Post(TokenUrl,new Dictionary<string,string>{{"client_id",id},{"client_secret",secret},{"code",code},{"code_verifier",verifier},{"redirect_uri",redirect},{"grant_type","authorization_code"}}));
                string refresh=Get(token,"refresh_token");if(refresh.Length==0)throw new InvalidOperationException("Google did not provide an offline refresh token.");
                string credentials=Store.Protect(Store.Serialize(new Dictionary<string,object>{{"client_id",id},{"client_secret",secret},{"refresh_token",refresh}}));
                // Validate access to the exact calendar before accepting the new credentials.
                string access=Get(token,"access_token");
                if(access.Length==0)throw new InvalidOperationException("Google did not return an access token.");
                ValidateCalendar(access,calendarId);
                return credentials;
            } finally {listener.Stop();}
        }
        static string AccessToken(Config c) {
            var cred=Store.Parse(Store.Unprotect(c.OAuth));
            string access=Get(Store.Parse(Net.Post(TokenUrl,new Dictionary<string,string>{{"client_id",Get(cred,"client_id")},{"client_secret",Get(cred,"client_secret")},{"refresh_token",Get(cred,"refresh_token")},{"grant_type","refresh_token"}})),"access_token");
            if(access.Length==0)throw new InvalidOperationException("Google access token unavailable. Sign in again.");
            return access;
        }
        static string BuildUrl(string calendarId, DateTimeOffset now, string page, int maxResults) {
            if(String.IsNullOrWhiteSpace(calendarId))throw new InvalidOperationException("Calendar ID is missing.");
            return "https://www.googleapis.com/calendar/v3/calendars/"+Uri.EscapeDataString(calendarId.Trim())+"/events?singleEvents=true&showDeleted=false&showHiddenInvitations=false&orderBy=startTime&maxResults="+maxResults.ToString(CultureInfo.InvariantCulture)+"&timeMin="+Uri.EscapeDataString(now.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'",CultureInfo.InvariantCulture))+"&timeMax="+Uri.EscapeDataString(now.AddDays(180).ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'",CultureInfo.InvariantCulture))+(page.Length>0?"&pageToken="+Uri.EscapeDataString(page):"");
        }
        static void ValidateCalendar(string access,string calendarId) {
            Store.Parse(Net.Get(BuildUrl(calendarId,DateTimeOffset.Now,"",1),access));
        }
        public static void Validate(Config c) { ValidateCalendar(AccessToken(c),c.CalendarId); }
        static bool IsDeclined(Dictionary<string,object> ev) {
            object raw;
            if(!ev.TryGetValue("attendees",out raw)||raw==null)return false;
            foreach(object item in (System.Collections.IEnumerable)raw){
                var attendee=item as Dictionary<string,object>;object self;
                if(attendee!=null && attendee.TryGetValue("self",out self) && self is bool && (bool)self && Get(attendee,"responseStatus")=="declined")return true;
            }
            return false;
        }
        static List<CalendarEvent> ParsePage(Dictionary<string,object> data) {
            var result=new List<CalendarEvent>();object raw;
            if(data.TryGetValue("items",out raw)&&raw!=null)foreach(object obj in (System.Collections.IEnumerable)raw){
                var ev=(Dictionary<string,object>)obj;
                if(Get(ev,"status")=="cancelled"||IsDeclined(ev))continue;
                object startRaw,endRaw;
                if(!ev.TryGetValue("start",out startRaw)||!ev.TryGetValue("end",out endRaw))continue;
                var st=(Dictionary<string,object>)startRaw;var en=(Dictionary<string,object>)endRaw;
                bool all=Get(st,"date").Length>0;
                DateTimeOffset start=all?new DateTimeOffset(DateTime.ParseExact(Get(st,"date"),"yyyy-MM-dd",CultureInfo.InvariantCulture)):DateTimeOffset.Parse(Get(st,"dateTime"),CultureInfo.InvariantCulture);
                DateTimeOffset end=all?new DateTimeOffset(DateTime.ParseExact(Get(en,"date"),"yyyy-MM-dd",CultureInfo.InvariantCulture)):DateTimeOffset.Parse(Get(en,"dateTime"),CultureInfo.InvariantCulture);
                result.Add(new CalendarEvent{Title=Get(ev,"summary"),Location=Get(ev,"location"),Start=start,End=end,AllDay=all,ColorId=Get(ev,"colorId")});
            }
            return result;
        }
        public static List<CalendarEvent> Fetch(Config c, out string warning) {
            warning="";
            string access=AccessToken(c);
            var result=new List<CalendarEvent>();string page="";int pages=0;DateTimeOffset now=DateTimeOffset.Now;
            do {
                var data=Store.Parse(Net.Get(BuildUrl(c.CalendarId,now,page,250),access));
                result.AddRange(ParsePage(data));page=Get(data,"nextPageToken");pages++;
            }while(page.Length>0&&pages<20);
            if(page.Length>0)throw new InvalidOperationException("Too many events in the calendar window.");
            // Color metadata is optional. Old event-only grants can still read events.
            // Never infer colors from titles or invent event attributes.
            var palette=new Dictionary<string,string>();string defaultColor="";
            try {
                var metadata=Store.Parse(Net.Get("https://www.googleapis.com/calendar/v3/users/me/calendarList/"+Uri.EscapeDataString(c.CalendarId.Trim()),access));
                defaultColor=Get(metadata,"backgroundColor");
                if(result.Any(item=>item.ColorId.Length>0)) {
                    var colors=Store.Parse(Net.Get("https://www.googleapis.com/calendar/v3/colors",access));
                    palette=ReadPalette(colors);
                }
            } catch(InvalidOperationException) {
                warning="Colors unavailable; sign in again if needed.";
            }
            ApplyColors(result,palette,defaultColor);
            return result.OrderBy(x=>x.Start).ToList();
        }
        static Dictionary<string,string> ReadPalette(Dictionary<string,object> colors) {
            var palette=new Dictionary<string,string>();object raw;
            if(colors.TryGetValue("event",out raw)) {
                var entries=raw as Dictionary<string,object>;
                if(entries!=null)foreach(var entry in entries) {
                    var value=entry.Value as Dictionary<string,object>;
                    if(value!=null)palette[entry.Key]=Get(value,"background");
                }
            }
            return palette;
        }
        static void ApplyColors(List<CalendarEvent> events,Dictionary<string,string> palette,string fallback) {
            foreach(var item in events) {
                string hex;
                item.AccentHex=item.ColorId.Length>0?(palette.TryGetValue(item.ColorId,out hex)?hex:""):fallback;
            }
        }
        public static void SelfTest() {
            // Offline fixture: Google has already expanded recurrence; cancelled and declined instances are omitted.
            const string json="{\"items\":[{\"summary\":\"Sample event A\",\"location\":\"Room X\",\"colorId\":\"3\",\"status\":\"confirmed\",\"start\":{\"dateTime\":\"2030-07-12T09:10:00+05:30\"},\"end\":{\"dateTime\":\"2030-07-12T10:20:00+05:30\"}},{\"summary\":\"Cancelled fixture\",\"status\":\"cancelled\"},{\"summary\":\"Declined fixture\",\"attendees\":[{\"self\":true,\"responseStatus\":\"declined\"}]},{\"summary\":\"Sample event B\",\"start\":{\"date\":\"2030-07-13\"},\"end\":{\"date\":\"2030-07-14\"}}],\"nextPageToken\":\"next\"}";
            var data=Store.Parse(json);var items=ParsePage(data);
            if(items.Count!=2||items[0].Title!="Sample event A"||items[0].Location!="Room X"||items[0].Start.Offset!=TimeSpan.FromMinutes(330)||items[0].ColorId!="3"||!items[1].AllDay||items[1].Location!=""||Get(data,"nextPageToken")!="next")throw new InvalidOperationException("Google API JSON parser self-test failed.");
            var colors=ReadPalette(Store.Parse("{\"event\":{\"3\":{\"background\":\"#123456\"}}}"));
            ApplyColors(items,colors,"#abcdef");
            if(items[0].AccentHex!="#123456"||items[1].AccentHex!="#abcdef")throw new InvalidOperationException("API color mapping test failed.");
            ApplyColors(items,new Dictionary<string,string>(),"");
            if(items.Any(item=>item.AccentHex!=""))throw new InvalidOperationException("Missing color fallback test failed.");
            string url=BuildUrl("sample@example.invalid",new DateTimeOffset(2030,7,1,0,0,0,TimeSpan.Zero),"abc+def",250);
            if(!url.Contains("sample%40example.invalid")||!url.Contains("singleEvents=true")||!url.Contains("showDeleted=false")||!url.Contains("pageToken=abc%2Bdef"))throw new InvalidOperationException("Google API query self-test failed.");
        }
    }
}
