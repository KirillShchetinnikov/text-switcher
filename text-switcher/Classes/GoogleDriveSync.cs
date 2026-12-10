using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web;
using System.Web.Script.Serialization;

namespace Mahou {
	internal sealed class GoogleDriveSync {
		const string DriveFiles = "https://www.googleapis.com/drive/v3/files";
		const string TokenUrl = "https://oauth2.googleapis.com/token";
		const string Scope = "https://www.googleapis.com/auth/drive.appdata";
		const string CallbackPath = "/oauth2/callback";
		const int ResponseLimit = 1024 * 1024;
		readonly string fileName;
		readonly string sessionFile;
		readonly IWebProxy proxy;
		string accessToken;
		DateTime accessExpires;

		internal sealed class AuthorizationRequired : Exception {}

		internal sealed class Session {
			public string client_id { get; set; }
			public string client_secret { get; set; }
			public string refresh_token { get; set; }
			public string BaselineId { get; set; }
			public string BaselineHash { get; set; }
			public bool Automatic { get; set; }
		}

		sealed class ClientFile {
			public Session installed { get; set; }
		}

		sealed class OAuthResponse {
			public string access_token { get; set; }
			public string refresh_token { get; set; }
			public int expires_in { get; set; }
			public string error { get; set; }
		}

		internal sealed class Revision {
			public string id { get; set; }
			public string description { get; set; }
			public string modifiedTime { get; set; }
		}

		sealed class RevisionPage {
			public Revision[] files { get; set; }
			public string nextPageToken { get; set; }
			public bool incompleteSearch { get; set; }
		}

		internal readonly string DirectoryPath;
		internal Session Current { get; private set; }
		internal bool SessionInvalid { get; private set; }

		internal GoogleDriveSync(string configPath, bool development, IWebProxy proxy) {
			this.proxy = proxy;
			fileName = development ? "text-switcher-dev-settings-v1.json" : "text-switcher-settings-v1.json";
			DirectoryPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
				"TextSwitcher", "GoogleDrive", Hash(fileName + "|" + Path.GetFullPath(configPath).ToUpperInvariant()));
			sessionFile = Path.Combine(DirectoryPath, "session.dat");
			if (File.Exists(sessionFile)) {
				try {
					byte[] data = ProtectedData.Unprotect(File.ReadAllBytes(sessionFile), null, DataProtectionScope.CurrentUser);
					Current = Parse<Session>(Encoding.UTF8.GetString(data));
					SessionInvalid = Current == null || String.IsNullOrEmpty(Current.refresh_token) || String.IsNullOrEmpty(Current.client_id);
				} catch (CryptographicException) { SessionInvalid = true; }
				catch (ArgumentException) { SessionInvalid = true; }
				catch (InvalidOperationException) { SessionInvalid = true; }
				if (SessionInvalid) Current = null;
			}
		}

		internal static string Hash(string value) {
			using (var sha = SHA256.Create())
				return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "");
		}

		internal void Connect(string clientFile, CancellationToken cancellation) {
			var credentials = Current;
			if (clientFile != null) {
				if (new FileInfo(clientFile).Length > 16384) throw new InvalidDataException();
				var document = Parse<ClientFile>(File.ReadAllText(clientFile));
				credentials = document == null ? null : document.installed;
			}
			if (credentials == null || String.IsNullOrEmpty(credentials.client_id) ||
				!credentials.client_id.EndsWith(".apps.googleusercontent.com", StringComparison.Ordinal))
				throw new InvalidDataException();
			var candidate = new Session {
				client_id = credentials.client_id, client_secret = credentials.client_secret, Automatic = true
			};

			var state = RandomToken();
			var verifier = RandomToken();
			string challenge;
			using (var sha = SHA256.Create())
				challenge = Base64Url(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier)));
			var listener = new TcpListener(IPAddress.Loopback, 0);
			listener.ExclusiveAddressUse = true;
			string code;
			string redirect;
			listener.Start();
			try {
				redirect = "http://127.0.0.1:" + ((IPEndPoint)listener.LocalEndpoint).Port + CallbackPath;
				var url = "https://accounts.google.com/o/oauth2/v2/auth?" + EncodeForm(new Dictionary<string, string> {
					{ "client_id", candidate.client_id }, { "redirect_uri", redirect }, { "response_type", "code" },
					{ "scope", Scope }, { "access_type", "offline" }, { "prompt", "consent select_account" },
					{ "state", state }, { "code_challenge", challenge }, { "code_challenge_method", "S256" }
				});
				cancellation.ThrowIfCancellationRequested();
				using (Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })) {}
				using (cancellation.Register(listener.Stop)) {
					try { code = ReadAuthorizationCode(listener, state, cancellation); }
					catch { cancellation.ThrowIfCancellationRequested(); throw; }
				}
			} finally { listener.Stop(); }

			var token = RequestToken(candidate, new Dictionary<string, string> {
				{ "grant_type", "authorization_code" }, { "redirect_uri", redirect },
				{ "code", code }, { "code_verifier", verifier }
			});
			cancellation.ThrowIfCancellationRequested();
			if (String.IsNullOrEmpty(token.refresh_token)) throw new AuthorizationRequired();
			candidate.refresh_token = token.refresh_token;
			Save(candidate);
			RememberAccessToken(token);
		}

		static string ReadAuthorizationCode(TcpListener listener, string state, CancellationToken cancellation) {
			while (true) {
				cancellation.ThrowIfCancellationRequested();
				using (var client = listener.AcceptTcpClient())
				using (cancellation.Register(client.Close)) {
					client.ReceiveTimeout = client.SendTimeout = 1500;
					using (var stream = client.GetStream()) {
						string request;
						try { request = ReadHttpRequest(stream); }
						catch (IOException) { cancellation.ThrowIfCancellationRequested(); continue; }
						Uri callback;
						if (request == null || !request.StartsWith("GET " + CallbackPath + "?", StringComparison.Ordinal) ||
							!Uri.TryCreate("http://127.0.0.1" + request.Split(' ')[1], UriKind.Absolute, out callback))
							continue;
						var query = HttpUtility.ParseQueryString(callback.Query);
						if (query["state"] != state) continue;
						var code = query["code"];
						var body = String.IsNullOrEmpty(code) ? "Sign-in cancelled." : "Return to Text Switcher to finish signing in.";
						var reply = "HTTP/1.1 200 OK\r\nContent-Type: text/plain; charset=utf-8\r\nCache-Control: no-store\r\n" +
							"Connection: close\r\nContent-Length: " + body.Length + "\r\n\r\n" + body;
						try {
							var bytes = Encoding.ASCII.GetBytes(reply);
							stream.Write(bytes, 0, bytes.Length);
						} catch (IOException) { /* The browser may have closed the tab. */ }
						if (String.IsNullOrEmpty(code)) throw new AuthorizationRequired();
						return code;
					}
				}
			}
		}

		static string ReadHttpRequest(Stream stream) {
			var headers = new StringBuilder();
			int requestEnd = -1;
			for (int i = 0; i < 16384; i++) {
				int next = stream.ReadByte();
				if (next < 0) return null;
				headers.Append((char)next);
				if (next != '\n') continue;
				if (requestEnd < 0) requestEnd = i;
				if (i >= 3 && headers[i - 1] == '\r' && headers[i - 2] == '\n' && headers[i - 3] == '\r')
					return headers.ToString(0, requestEnd).TrimEnd('\r');
			}
			return null;
		}

		static string RandomToken() {
			var bytes = new byte[32];
			using (var generator = RandomNumberGenerator.Create()) generator.GetBytes(bytes);
			return Base64Url(bytes);
		}

		static string Base64Url(byte[] bytes) {
			return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
		}

		static string EncodeForm(Dictionary<string, string> values) {
			return String.Join("&", values.Select(pair => Uri.EscapeDataString(pair.Key) + "=" + Uri.EscapeDataString(pair.Value)));
		}

		OAuthResponse RequestToken(Session session, Dictionary<string, string> form) {
			form.Add("client_id", session.client_id);
			if (!String.IsNullOrEmpty(session.client_secret)) form.Add("client_secret", session.client_secret);
			var request = CreateRequest(TokenUrl, "POST");
			try {
				var token = Parse<OAuthResponse>(Send(request, "application/x-www-form-urlencoded", EncodeForm(form)));
				if (token == null || String.IsNullOrEmpty(token.access_token) || token.expires_in <= 0)
					throw new InvalidDataException();
				return token;
			} catch (WebException error) {
				using (var response = error.Response as HttpWebResponse) {
					if (response != null && (response.StatusCode == HttpStatusCode.BadRequest ||
						response.StatusCode == HttpStatusCode.Unauthorized)) {
						var token = Parse<OAuthResponse>(ReadResponse(response));
						if (token != null && (token.error == "invalid_grant" || token.error == "invalid_client"))
							throw new AuthorizationRequired();
					}
				}
				throw;
			}
		}

		void RememberAccessToken(OAuthResponse token) {
			accessToken = token.access_token;
			accessExpires = DateTime.UtcNow.AddSeconds(token.expires_in);
		}

		void RefreshAccessToken() {
			var token = RequestToken(Current, new Dictionary<string, string> {
				{ "grant_type", "refresh_token" }, { "refresh_token", Current.refresh_token }
			});
			if (!String.IsNullOrEmpty(token.refresh_token) && token.refresh_token != Current.refresh_token) {
				var updated = Parse<Session>(ToJson(Current));
				updated.refresh_token = token.refresh_token;
				Save(updated);
			}
			RememberAccessToken(token);
		}

		internal Revision[] ListRevisions() {
			var revisions = new Dictionary<string, Revision>(StringComparer.Ordinal);
			var url = DriveFiles + "?spaces=appDataFolder&pageSize=1000&fields=nextPageToken,incompleteSearch,files(id,description,modifiedTime)&q=" +
				Uri.EscapeDataString("name = '" + fileName + "'");
			string next = "";
			var visited = new HashSet<string>();
			do {
				if (!visited.Add(next)) throw new InvalidDataException();
				var page = Parse<RevisionPage>(CallDrive(url + (next == "" ? "" : "&pageToken=" + Uri.EscapeDataString(next))));
				if (page == null || page.files == null || page.incompleteSearch) throw new InvalidDataException();
				foreach (var revision in page.files) {
					if (revision == null || String.IsNullOrEmpty(revision.id)) throw new InvalidDataException();
					revisions[revision.id] = revision;
				}
				next = page.nextPageToken ?? "";
			} while (next.Length != 0);
			return revisions.Values.ToArray();
		}

		internal static Revision[] Heads(Revision[] revisions) {
			var parents = new HashSet<string>(revisions.SelectMany(Parents), StringComparer.Ordinal);
			var heads = revisions.Where(revision => !parents.Contains(revision.id))
				.OrderByDescending(revision => revision.modifiedTime, StringComparer.Ordinal)
				.ThenBy(revision => revision.id, StringComparer.Ordinal).ToArray();
			if (revisions.Length != 0 && heads.Length == 0) throw new InvalidDataException();
			return heads;
		}

		internal static bool DescendsFrom(Revision revision, string ancestor, Revision[] revisions) {
			var byId = revisions.ToDictionary(item => item.id, StringComparer.Ordinal);
			var seen = new HashSet<string>(StringComparer.Ordinal);
			var remaining = new Stack<string>();
			remaining.Push(revision.id);
			while (remaining.Count != 0) {
				var id = remaining.Pop();
				if (id == ancestor) return true;
				Revision item;
				if (!seen.Add(id) || !byId.TryGetValue(id, out item)) continue;
				foreach (var parent in Parents(item)) remaining.Push(parent);
			}
			return false;
		}

		static string[] Parents(Revision revision) {
			return (revision.description ?? "").Split(new[] {' '}, StringSplitOptions.RemoveEmptyEntries);
		}

		internal string Download(Revision revision) {
			return CallDrive(DriveFiles + "/" + Uri.EscapeDataString(revision.id) + "?alt=media");
		}

		internal string Publish(string snapshot, IEnumerable<Revision> parents) {
			var metadata = ToJson(new {
				name = fileName, parents = new[] { "appDataFolder" },
				description = String.Join(" ", parents.Select(parent => parent.id))
			});
			var boundary = Guid.NewGuid().ToString("N");
			var part = "--" + boundary + "\r\nContent-Type: application/json; charset=UTF-8\r\n\r\n";
			var body = part + metadata + "\r\n" + part + snapshot + "\r\n--" + boundary + "--\r\n";
			var result = Parse<Revision>(CallDrive("https://www.googleapis.com/upload/drive/v3/files?uploadType=multipart&fields=id",
				"POST", "multipart/related; boundary=" + boundary, body));
			if (result == null || String.IsNullOrEmpty(result.id)) throw new InvalidDataException();
			return result.id;
		}

		string CallDrive(string url, string method = "GET", string contentType = null, string body = null) {
			if (String.IsNullOrEmpty(accessToken) || accessExpires <= DateTime.UtcNow.AddSeconds(60)) RefreshAccessToken();
			try { return SendDriveRequest(url, method, contentType, body); }
			catch (WebException error) {
				using (var response = error.Response as HttpWebResponse) {
					if (response == null || response.StatusCode != HttpStatusCode.Unauthorized) throw;
				}
			}
			RefreshAccessToken();
			return SendDriveRequest(url, method, contentType, body);
		}

		string SendDriveRequest(string url, string method, string contentType, string body) {
			var request = CreateRequest(url, method);
			request.Headers[HttpRequestHeader.Authorization] = "Bearer " + accessToken;
			return Send(request, contentType, body);
		}

		HttpWebRequest CreateRequest(string url, string method) {
			var request = (HttpWebRequest)WebRequest.Create(url);
			request.Method = method;
			request.AllowAutoRedirect = false;
			request.Timeout = request.ReadWriteTimeout = 15000;
			if (proxy != null) request.Proxy = proxy;
			return request;
		}

		static string Send(HttpWebRequest request, string contentType, string body) {
			if (body != null) {
				var bytes = Encoding.UTF8.GetBytes(body);
				request.ContentType = contentType;
				request.ContentLength = bytes.Length;
				using (var stream = request.GetRequestStream()) stream.Write(bytes, 0, bytes.Length);
			}
			using (var response = (HttpWebResponse)request.GetResponse()) {
				if ((int)response.StatusCode >= 300) throw new InvalidDataException();
				return ReadResponse(response);
			}
		}

		static string ReadResponse(HttpWebResponse response) {
			using (var source = response.GetResponseStream())
			using (var buffer = new MemoryStream()) {
				var chunk = new byte[8192];
				int count;
				while ((count = source.Read(chunk, 0, chunk.Length)) != 0) {
					if (buffer.Length + count > ResponseLimit) throw new InvalidDataException();
					buffer.Write(chunk, 0, count);
				}
				return Encoding.UTF8.GetString(buffer.ToArray());
			}
		}

		internal void SetAutomatic(bool enabled) {
			var updated = Parse<Session>(ToJson(Current));
			updated.Automatic = enabled;
			Save(updated);
		}

		internal void SetBaseline(string id, string hash) {
			if (Current.BaselineId == id && Current.BaselineHash == hash) return;
			var updated = Parse<Session>(ToJson(Current));
			updated.BaselineId = id;
			updated.BaselineHash = hash;
			Save(updated);
		}

		void Save(Session session) {
			var data = ProtectedData.Protect(Encoding.UTF8.GetBytes(ToJson(session)), null, DataProtectionScope.CurrentUser);
			Directory.CreateDirectory(DirectoryPath);
			WriteAtomic(sessionFile, data);
			Current = session;
			SessionInvalid = false;
		}

		internal void Disconnect() {
			File.Delete(sessionFile);
			Current = null;
			accessToken = null;
			SessionInvalid = false;
		}

		internal static void WriteAtomic(string path, byte[] bytes) {
			var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
			try {
				File.WriteAllBytes(temporary, bytes);
				if (File.Exists(path)) File.Replace(temporary, path, null);
				else File.Move(temporary, path);
			} finally { File.Delete(temporary); }
		}

		internal static string ToJson(object value) {
			return new JavaScriptSerializer { MaxJsonLength = ResponseLimit }.Serialize(value);
		}

		internal static T Parse<T>(string value) {
			return new JavaScriptSerializer { MaxJsonLength = ResponseLimit }.Deserialize<T>(value);
		}
	}
}
