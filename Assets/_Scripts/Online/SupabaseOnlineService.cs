using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Queens.Online
{
	/// <summary>
	/// Unity ile Supabase REST API arasında HTTP (GET / POST) haberleşmesini yönetir.
	/// Harici ağır SDK kurmadan Unity'nin kendi UnityWebRequest sınıfını kullanır.
	/// </summary>
	public static class SupabaseOnlineService
	{
		private static float _lastAuthAttemptTime = -100f;
		private static float _lastFriendLookupTime = -100f;
		private const float AuthCooldownSeconds = 1.5f;
		private const float FriendLookupCooldownSeconds = 1f;

		[Serializable]
		private class AuthResponse
		{
			public string access_token;
			public AuthUser user;
		}

		[Serializable]
		private class AuthUser
		{
			public string id;
		}

		[Serializable]
		private class PlayerUpsertPayload
		{
			public string id;
			public string nickname;
			public string friend_code;
		}

		[Serializable]
		private class PlayerLookupRow
		{
			public string id;
			public string nickname;
			public string friend_code;
		}

		[Serializable]
		private class FriendshipInsertPayload
		{
			public string player_id;
			public string friend_id;
		}

		[Serializable]
		private class ScoreUpsertPayload
		{
			public string player_id;
			public string date_key;
			public string mode_key;
			public bool won;
			public int score_value;
			public string score_summary;
			public bool used_hint;
		}

		[Serializable]
		private class ScoreRowDto
		{
			public string player_id;
			public bool won;
			public int score_value;
			public string score_summary;
			public bool used_hint;
			public PlayerNestedDto players;
		}

		[Serializable]
		private class PlayerNestedDto
		{
			public string nickname;
			public string friend_code;
		}

		[Serializable]
		private class EmailPasswordPayload
		{
			public string email;
			public string password;
		}

		[Serializable]
		private class ErrorResponseDto
		{
			public string msg;
			public string error_description;
			public string message;
		}

		[Serializable]
		private class FriendshipRowDto
		{
			public string friend_id;
			public PlayerLookupRow players;
		}

		[Serializable]
		private class FriendRequestInsertPayload
		{
			public string sender_id;
			public string receiver_id;
			public string status;
		}

		[Serializable]
		private class FriendRequestRowDto
		{
			public long id;
			public string sender_id;
			public string receiver_id;
			public string status;
			public PlayerLookupRow sender;
			public PlayerLookupRow receiver;
		}

		[Serializable]
		private class AcceptRequestRpcPayload
		{
			public long req_id;
		}

		[Serializable]
		private class ArrayWrapper<T>
		{
			public T[] items;
		}

		/// <summary>
		/// Oyuncunun sunucu oturumu yoksa anonim giriş yapar ve JWT token alır.
		/// </summary>
		public static async Task<bool> EnsureSignedInAsync()
		{
			if (!OnlineConfig.IsConfigured) return false;
			var profile = OnlineProfileService.Data;

			if (!string.IsNullOrEmpty(profile.accessToken) && !string.IsNullOrEmpty(profile.playerId))
			{
				if (!profile.profileSynced)
					await UpsertMyProfileAsync();
				return true;
			}

			// Anonim giriş isteği: Supabase kullanıcı için yeni bir UUID ve access_token (JWT) üretir
			string url = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/auth/v1/signup";
			var (ok, body) = await SendRequestAsync("POST", url, "{}", useUserToken: false);
			if (!ok || string.IsNullOrEmpty(body)) return false;

			AuthResponse auth = JsonUtility.FromJson<AuthResponse>(body);
			if (auth == null || string.IsNullOrEmpty(auth.access_token) || auth.user == null || string.IsNullOrEmpty(auth.user.id))
				return false;

			profile.playerId = auth.user.id;
			profile.accessToken = auth.access_token;
			profile.profileSynced = false;
			OnlineProfileService.Save();

			return await UpsertMyProfileAsync();
		}

		/// <summary>
		/// Anonim hesabı aynı playerId üzerinde kalıcı e-posta + şifre hesabına yükseltir (skorlar ve arkadaşlar korunur).
		/// </summary>
		public static async Task<(bool success, string message)> RegisterOrUpgradeAccountAsync(string email, string password, bool isTurkish)
		{
			if (!OnlineConfig.IsConfigured)
				return (false, isTurkish ? "Sunucu yapılandırılmamış." : "Server not configured.");

			if (Time.realtimeSinceStartup - _lastAuthAttemptTime < AuthCooldownSeconds)
				return (false, isTurkish ? "Lütfen birkaç saniye bekleyip tekrar dene." : "Please wait a few seconds before trying again.");
			_lastAuthAttemptTime = Time.realtimeSinceStartup;

			string cleanEmail = (email ?? string.Empty).Trim();
			if (string.IsNullOrEmpty(cleanEmail) || !cleanEmail.Contains("@"))
				return (false, isTurkish ? "Geçerli bir e-posta gir." : "Enter a valid email.");
			if (string.IsNullOrEmpty(password) || password.Length < 6)
				return (false, isTurkish ? "Şifre en az 6 karakter olmalı." : "Password must be at least 6 characters.");

			var p = OnlineProfileService.Data;
			string payload = JsonUtility.ToJson(new EmailPasswordPayload { email = cleanEmail, password = password });

			// Eğer zaten anonim oturumumuz varsa PUT /auth/v1/user ile aynı hesaba e-posta bağlarız
			if (!string.IsNullOrEmpty(p.accessToken))
			{
				string upgradeUrl = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/auth/v1/user";
				var (ok, body) = await SendRequestAsync("PUT", upgradeUrl, payload, useUserToken: true);
				if (ok)
				{
					p.isRegistered = true;
					p.email = cleanEmail;
					OnlineProfileService.Save();
					await UpsertMyProfileAsync();
					return (true, isTurkish ? "Hesap bağlandı! Verilerin korundu." : "Account linked! Your progress is saved.");
				}
				return (false, ExtractServerError(body, isTurkish ? "Kayıt/bağlama başarısız." : "Registration failed.", isTurkish));
			}

			// Oturum yoksa sıfırdan e-posta + şifre ile kayıt ol
			string signupUrl = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/auth/v1/signup";
			var (sOk, sBody) = await SendRequestAsync("POST", signupUrl, payload, useUserToken: false);
			if (!sOk || string.IsNullOrEmpty(sBody))
				return (false, ExtractServerError(sBody, isTurkish ? "Kayıt başarısız." : "Sign up failed.", isTurkish));

			AuthResponse auth = JsonUtility.FromJson<AuthResponse>(sBody);
			if (auth == null || string.IsNullOrEmpty(auth.access_token) || auth.user == null)
				return (true, isTurkish ? "Doğrulama e-postası gönderildi." : "Verification email sent.");

			p.playerId = auth.user.id;
			p.accessToken = auth.access_token;
			p.isRegistered = true;
			p.email = cleanEmail;
			p.profileSynced = false;
			OnlineProfileService.Save();
			await UpsertMyProfileAsync();
			return (true, isTurkish ? "Kayıt başarılı!" : "Registered!");
		}

		/// <summary>
		/// Mevcut bir e-posta + şifre hesabına giriş yapar ve sunucudaki profil + arkadaş listesini çeker.
		/// </summary>
		public static async Task<(bool success, string message)> SignInWithEmailAsync(string email, string password, bool isTurkish)
		{
			if (!OnlineConfig.IsConfigured)
				return (false, isTurkish ? "Sunucu yapılandırılmamış." : "Server not configured.");

			if (Time.realtimeSinceStartup - _lastAuthAttemptTime < AuthCooldownSeconds)
				return (false, isTurkish ? "Lütfen birkaç saniye bekleyip tekrar dene." : "Please wait a few seconds before trying again.");
			_lastAuthAttemptTime = Time.realtimeSinceStartup;

			string cleanEmail = (email ?? string.Empty).Trim();
			if (string.IsNullOrEmpty(cleanEmail) || string.IsNullOrEmpty(password))
				return (false, isTurkish ? "E-posta ve şifre gir." : "Enter email and password.");

			string url = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/auth/v1/token?grant_type=password";
			string payload = JsonUtility.ToJson(new EmailPasswordPayload { email = cleanEmail, password = password });
			var (ok, body) = await SendRequestAsync("POST", url, payload, useUserToken: false);
			if (!ok || string.IsNullOrEmpty(body))
				return (false, ExtractServerError(body, isTurkish ? "E-posta veya şifre hatalı." : "Invalid email or password.", isTurkish));

			AuthResponse auth = JsonUtility.FromJson<AuthResponse>(body);
			if (auth == null || string.IsNullOrEmpty(auth.access_token) || auth.user == null)
				return (false, isTurkish ? "Giriş yanıtı okunamadı." : "Invalid login response.");

			var p = OnlineProfileService.Data;
			p.playerId = auth.user.id;
			p.accessToken = auth.access_token;
			p.isRegistered = true;
			p.email = cleanEmail;
			p.profileSynced = true;
			OnlineProfileService.Save();

			await SyncProfileAndFriendsFromServerAsync();
			return (true, isTurkish ? "Giriş yapıldı!" : "Signed in!");
		}

		public static async Task SyncProfileAndFriendsFromServerAsync()
		{
			if (!OnlineConfig.IsConfigured) return;
			var p = OnlineProfileService.Data;
			if (string.IsNullOrEmpty(p.accessToken) || string.IsNullOrEmpty(p.playerId)) return;

			string pUrl = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/rest/v1/players?id=eq.{UnityWebRequest.EscapeURL(p.playerId)}&select=id,nickname,friend_code";
			var (ok, body) = await SendRequestAsync("GET", pUrl, null, useUserToken: true);
			if (ok && !string.IsNullOrEmpty(body))
			{
				PlayerLookupRow[] rows = ParseJsonArray<PlayerLookupRow>(body);
				if (rows != null && rows.Length > 0)
				{
					p.nickname = rows[0].nickname;
					p.friendCode = rows[0].friend_code;
				}
				else
				{
					await UpsertMyProfileAsync();
				}
			}

			string fUrl = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/rest/v1/friendships?player_id=eq.{UnityWebRequest.EscapeURL(p.playerId)}&select=friend_id,players:friend_id(id,nickname,friend_code)";
			var (fOk, fBody) = await SendRequestAsync("GET", fUrl, null, useUserToken: true);
			if (fOk && !string.IsNullOrEmpty(fBody))
			{
				FriendshipRowDto[] fRows = ParseJsonArray<FriendshipRowDto>(fBody);
				if (fRows != null)
				{
					p.friends.Clear();
					for (int i = 0; i < fRows.Length; i++)
					{
						if (fRows[i].players != null)
						{
							p.friends.Add(new FriendEntry
							{
								playerId = fRows[i].players.id,
								nickname = fRows[i].players.nickname,
								friendCode = fRows[i].players.friend_code
							});
						}
					}
				}
			}

			OnlineProfileService.Save();
		}

		public static void SignOutToGuest()
		{
			var p = OnlineProfileService.Data;
			p.accessToken = string.Empty;
			p.playerId = Guid.NewGuid().ToString("N");
			p.nickname = "Oyuncu";
			p.friendCode = $"OYUNCU#{UnityEngine.Random.Range(1000, 9999)}";
			p.isRegistered = false;
			p.email = string.Empty;
			p.profileSynced = false;
			p.friends.Clear();
			IncomingRequests.Clear();
			OutgoingRequests.Clear();
			OnlineProfileService.Save();
		}

		private static string ExtractServerError(string body, string fallback, bool isTurkish)
		{
			string raw = string.Empty;
			if (!string.IsNullOrEmpty(body))
			{
				try
				{
					ErrorResponseDto err = JsonUtility.FromJson<ErrorResponseDto>(body);
					if (err != null)
					{
						if (!string.IsNullOrEmpty(err.msg)) raw = err.msg;
						else if (!string.IsNullOrEmpty(err.error_description)) raw = err.error_description;
						else if (!string.IsNullOrEmpty(err.message)) raw = err.message;
					}
				}
				catch { }
			}

			if (string.IsNullOrEmpty(raw)) return fallback;
			string low = raw.ToLowerInvariant();
			if (low.Contains("rate limit"))
				return isTurkish ? "Çok fazla deneme yapıldı. Lütfen biraz bekle." : "Too many attempts. Please wait a moment.";
			if (low.Contains("already registered") || low.Contains("already been registered"))
				return isTurkish ? "Bu e-posta zaten kayıtlı. Giriş Yap'ı dene." : "Email already registered. Try Sign In.";
			if (low.Contains("invalid login"))
				return isTurkish ? "E-posta veya şifre hatalı." : "Invalid email or password.";
			if (low.Contains("email not confirmed"))
				return isTurkish ? "E-posta henüz doğrulanmamış." : "Email not confirmed yet.";
			if (low.Contains("password"))
				return isTurkish ? "Şifre geçersiz veya çok kısa (en az 6 karakter)." : "Invalid or too short password (min 6 chars).";

			return isTurkish ? fallback : raw;
		}

		/// <summary>
		/// Oyuncunun adını ve arkadaş kodunu "players" tablosuna yazar (varsa günceller = Upsert).
		/// </summary>
		public static async Task<bool> UpsertMyProfileAsync()
		{
			if (!OnlineConfig.IsConfigured) return false;
			var p = OnlineProfileService.Data;
			if (string.IsNullOrEmpty(p.accessToken)) return false;

			string url = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/rest/v1/players?on_conflict=id";
			string json = JsonUtility.ToJson(new PlayerUpsertPayload
			{
				id = p.playerId,
				nickname = p.nickname,
				friend_code = p.friendCode
			});

			var (ok, statusCode, _) = await SendRequestDetailedAsync("POST", url, json, useUserToken: true, extraPrefer: "resolution=merge-duplicates");
			if (!ok && statusCode == 409)
			{
				// friend_code çakışırsa otomatik yeni 4 haneli kod üretip tekrar dene
				string prefix = p.friendCode != null && p.friendCode.Contains("#") ? p.friendCode.Split('#')[0] : "OYUNCU";
				p.friendCode = $"{prefix}#{UnityEngine.Random.Range(1000, 9999)}";
				json = JsonUtility.ToJson(new PlayerUpsertPayload
				{
					id = p.playerId,
					nickname = p.nickname,
					friend_code = p.friendCode
				});
				(ok, _, _) = await SendRequestDetailedAsync("POST", url, json, useUserToken: true, extraPrefer: "resolution=merge-duplicates");
			}

			if (ok)
			{
				p.profileSynced = true;
				OnlineProfileService.Save();
			}
			return ok;
		}

		public static readonly List<FriendRequestEntry> IncomingRequests = new List<FriendRequestEntry>();
		public static readonly List<FriendRequestEntry> OutgoingRequests = new List<FriendRequestEntry>();

		/// <summary>
		/// Verilen arkadaş koduna sahip oyuncuya arkadaşlık isteği gönderir (kabul edilene kadar arkadaş sayılmaz).
		/// </summary>
		public static async Task<(bool success, string message)> SendFriendRequestByCodeAsync(string rawCode, bool isTurkish)
		{
			if (!OnlineConfig.IsConfigured)
				return (false, isTurkish ? "Sunucu URL'i henüz girilmedi." : "Server URL not configured.");

			if (Time.realtimeSinceStartup - _lastFriendLookupTime < FriendLookupCooldownSeconds)
				return (false, isTurkish ? "Çok hızlı işlem yaptın, 1 saniye bekle." : "Please wait 1 second.");
			_lastFriendLookupTime = Time.realtimeSinceStartup;

			if (!await EnsureSignedInAsync())
				return (false, isTurkish ? "Sunucuya bağlanılamadı." : "Could not connect to server.");

			string code = (rawCode ?? string.Empty).Trim().ToUpperInvariant();
			if (string.IsNullOrEmpty(code) || !code.Contains("#"))
				return (false, isTurkish ? "Geçerli bir kod gir (Örn: EREN#4821)." : "Enter a valid code (e.g. EREN#4821).");

			if (code == OnlineProfileService.Data.friendCode.ToUpperInvariant())
				return (false, isTurkish ? "Kendine istek gönderemezsin." : "You cannot add yourself.");

			string escaped = UnityWebRequest.EscapeURL(code);
			string findUrl = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/rest/v1/players?friend_code=eq.{escaped}&select=id,nickname,friend_code";
			var (ok, body) = await SendRequestAsync("GET", findUrl, null, useUserToken: true);
			if (!ok || string.IsNullOrEmpty(body))
				return (false, isTurkish ? "Arama sırasında hata oluştu." : "Lookup failed.");

			PlayerLookupRow[] found = ParseJsonArray<PlayerLookupRow>(body);
			if (found == null || found.Length == 0)
				return (false, isTurkish ? "Bu koda sahip oyuncu bulunamadı." : "No player found with that code.");

			PlayerLookupRow target = found[0];
			if (OnlineProfileService.Data.friends.Exists(f => f.playerId == target.id))
				return (false, isTurkish ? $"{target.nickname} zaten arkadaşın." : $"{target.nickname} is already your friend.");

			string reqUrl = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/rest/v1/friend_requests";
			string payload = JsonUtility.ToJson(new FriendRequestInsertPayload
			{
				sender_id = OnlineProfileService.Data.playerId,
				receiver_id = target.id,
				status = "pending"
			});

			var (insOk, statusCode, _) = await SendRequestDetailedAsync("POST", reqUrl, payload, useUserToken: true);
			if (!insOk)
			{
				if (statusCode == 409)
					return (false, isTurkish ? "Bu kişiye zaten bekleyen bir istek var." : "A request is already pending.");
				return (false, isTurkish ? "İstek gönderilemedi." : "Failed to send request.");
			}

			await FetchSocialStateAsync();
			return (true, isTurkish ? $"{target.nickname} adlı oyuncuya istek gönderildi!" : $"Request sent to {target.nickname}!");
		}

		public static async Task FetchSocialStateAsync()
		{
			if (!OnlineConfig.IsConfigured) return;
			if (!await EnsureSignedInAsync()) return;

			await SyncProfileAndFriendsFromServerAsync();

			string myId = UnityWebRequest.EscapeURL(OnlineProfileService.Data.playerId);
			string inUrl = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/rest/v1/friend_requests?receiver_id=eq.{myId}&status=eq.pending&select=id,sender_id,receiver_id,status,sender:sender_id(id,nickname,friend_code)";
			var (inOk, inBody) = await SendRequestAsync("GET", inUrl, null, useUserToken: true);
			IncomingRequests.Clear();
			if (inOk && !string.IsNullOrEmpty(inBody))
			{
				FriendRequestRowDto[] rows = ParseJsonArray<FriendRequestRowDto>(inBody);
				if (rows != null)
				{
					for (int i = 0; i < rows.Length; i++)
					{
						if (rows[i].sender == null) continue;
						IncomingRequests.Add(new FriendRequestEntry
						{
							id = rows[i].id,
							otherPlayerId = rows[i].sender.id,
							otherNickname = rows[i].sender.nickname,
							otherFriendCode = rows[i].sender.friend_code,
							isIncoming = true
						});
					}
				}
			}

			string outUrl = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/rest/v1/friend_requests?sender_id=eq.{myId}&status=eq.pending&select=id,sender_id,receiver_id,status,receiver:receiver_id(id,nickname,friend_code)";
			var (outOk, outBody) = await SendRequestAsync("GET", outUrl, null, useUserToken: true);
			OutgoingRequests.Clear();
			if (outOk && !string.IsNullOrEmpty(outBody))
			{
				FriendRequestRowDto[] rows = ParseJsonArray<FriendRequestRowDto>(outBody);
				if (rows != null)
				{
					for (int i = 0; i < rows.Length; i++)
					{
						if (rows[i].receiver == null) continue;
						OutgoingRequests.Add(new FriendRequestEntry
						{
							id = rows[i].id,
							otherPlayerId = rows[i].receiver.id,
							otherNickname = rows[i].receiver.nickname,
							otherFriendCode = rows[i].receiver.friend_code,
							isIncoming = false
						});
					}
				}
			}
		}

		public static async Task<(bool success, string message)> AcceptFriendRequestAsync(long requestId, bool isTurkish)
		{
			if (!OnlineConfig.IsConfigured) return (false, isTurkish ? "Sunucu yok." : "No server.");
			string url = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/rest/v1/rpc/accept_friend_request";
			string payload = JsonUtility.ToJson(new AcceptRequestRpcPayload { req_id = requestId });
			var (ok, _) = await SendRequestAsync("POST", url, payload, useUserToken: true);
			if (!ok)
				return (false, isTurkish ? "İstek kabul edilemedi." : "Could not accept request.");

			await FetchSocialStateAsync();
			return (true, isTurkish ? "Arkadaş eklendi!" : "Friend added!");
		}

		public static async Task<bool> RejectOrCancelFriendRequestAsync(long requestId)
		{
			if (!OnlineConfig.IsConfigured) return false;
			string url = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/rest/v1/friend_requests?id=eq.{requestId}";
			var (ok, _) = await SendRequestAsync("DELETE", url, null, useUserToken: true);
			if (ok)
				await FetchSocialStateAsync();
			return ok;
		}

		/// <summary>
		/// Günlük bulmaca bittiğinde skoru sunucudaki daily_scores tablosuna gönderir.
		/// </summary>
		public static async Task<bool> SubmitDailyScoreAsync(
			string dateKey,
			string modeKey,
			bool won,
			int scoreValue,
			string scoreSummary,
			bool usedHint)
		{
			if (!OnlineConfig.IsConfigured) return false;
			if (!await EnsureSignedInAsync()) return false;

			string url = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/rest/v1/daily_scores?on_conflict=player_id,date_key,mode_key";
			string payload = JsonUtility.ToJson(new ScoreUpsertPayload
			{
				player_id = OnlineProfileService.Data.playerId,
				date_key = dateKey,
				mode_key = modeKey,
				won = won,
				score_value = Mathf.Max(0, scoreValue),
				score_summary = scoreSummary ?? string.Empty,
				used_hint = usedHint
			});

			var (ok, _) = await SendRequestAsync("POST", url, payload, useUserToken: true, extraPrefer: "resolution=merge-duplicates");
			return ok;
		}

		/// <summary>
		/// Seçili gün ve mod için kendi + arkadaşlarının skorlarını çeker ve sıralar.
		/// </summary>
		public static async Task<List<DailyLeaderboardEntry>> FetchDailyLeaderboardAsync(string dateKey, string modeKey)
		{
			var result = new List<DailyLeaderboardEntry>();
			if (!OnlineConfig.IsConfigured) return result;
			if (!await EnsureSignedInAsync()) return result;

			string url = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/rest/v1/daily_scores?date_key=eq.{UnityWebRequest.EscapeURL(dateKey)}&mode_key=eq.{UnityWebRequest.EscapeURL(modeKey)}&select=player_id,won,score_value,score_summary,used_hint,players(nickname,friend_code)";
			var (ok, body) = await SendRequestAsync("GET", url, null, useUserToken: true);
			if (!ok || string.IsNullOrEmpty(body)) return result;

			ScoreRowDto[] rows = ParseJsonArray<ScoreRowDto>(body);
			if (rows == null) return result;

			string myId = OnlineProfileService.Data.playerId;
			for (int i = 0; i < rows.Length; i++)
			{
				ScoreRowDto r = rows[i];
				result.Add(new DailyLeaderboardEntry
				{
					playerId = r.player_id,
					nickname = r.players != null ? r.players.nickname : "Oyuncu",
					friendCode = r.players != null ? r.players.friend_code : string.Empty,
					dateKey = dateKey,
					modeKey = modeKey,
					won = r.won,
					scoreValue = r.score_value,
					scoreSummary = r.score_summary,
					usedHint = r.used_hint,
					isMe = r.player_id == myId
				});
			}

			// Sıralama: Önce kazananlar, sonra ipucu kullanmayanlar, sonra en küçük scoreValue (en hızlı / en az tahmin)
			result.Sort((a, b) =>
			{
				int winCmp = b.won.CompareTo(a.won);
				if (winCmp != 0) return winCmp;
				int hintCmp = a.usedHint.CompareTo(b.usedHint);
				if (hintCmp != 0) return hintCmp;
				return a.scoreValue.CompareTo(b.scoreValue);
			});

			return result;
		}

		private static async Task<(bool ok, string body)> SendRequestAsync(
			string method,
			string url,
			string jsonBody,
			bool useUserToken,
			string extraPrefer = null)
		{
			var (ok, _, body) = await SendRequestDetailedAsync(method, url, jsonBody, useUserToken, extraPrefer);
			return (ok, body);
		}

		private static async Task<(bool ok, long statusCode, string body)> SendRequestDetailedAsync(
			string method,
			string url,
			string jsonBody,
			bool useUserToken,
			string extraPrefer = null)
		{
			using (UnityWebRequest req = new UnityWebRequest(url, method))
			{
				if (!string.IsNullOrEmpty(jsonBody))
				{
					byte[] raw = Encoding.UTF8.GetBytes(jsonBody);
					req.uploadHandler = new UploadHandlerRaw(raw);
				}
				req.downloadHandler = new DownloadHandlerBuffer();
				req.timeout = 10;

				// apikey: Supabase kapı kartı (her istekte zorunlu)
				req.SetRequestHeader("apikey", OnlineConfig.SupabaseAnonKey);
				req.SetRequestHeader("Content-Type", "application/json");

				// Authorization: Oyuncunun kendi oturum kartı (JWT). RLS kuralları auth.uid()'yi buradan okur!
				if (useUserToken && !string.IsNullOrEmpty(OnlineProfileService.Data.accessToken))
					req.SetRequestHeader("Authorization", $"Bearer {OnlineProfileService.Data.accessToken}");

				if (!string.IsNullOrEmpty(extraPrefer))
					req.SetRequestHeader("Prefer", extraPrefer);

				UnityWebRequestAsyncOperation op = req.SendWebRequest();
				while (!op.isDone)
					await Task.Yield();

				if (req.result == UnityWebRequest.Result.Success)
					return (true, req.responseCode, req.downloadHandler.text);

				Debug.LogWarning($"Supabase {method} {url} failed ({req.responseCode}): {req.error} | {req.downloadHandler?.text}");
				return (false, req.responseCode, req.downloadHandler?.text);
			}
		}

		private static T[] ParseJsonArray<T>(string jsonArray)
		{
			// Unity'nin JsonUtility sınıfı kök dizideki JSON dizisini ([...]) doğrudan okuyamadığı için nesneye sarıyoruz
			string wrapped = $"{{\"items\":{jsonArray}}}";
			ArrayWrapper<T> wrapper = JsonUtility.FromJson<ArrayWrapper<T>>(wrapped);
			return wrapper != null ? wrapper.items : null;
		}
	}
}
