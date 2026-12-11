using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Queens.Data;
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
		private static bool _isSyncingDailyScores;
		private static bool _hasSyncedTodayScoresThisSession;
		private static Task<bool> _activeRefreshTask;
		private static Task<bool> _activeEnsureSignInTask;
		private const float AuthCooldownSeconds = 1.5f;
		private const float FriendLookupCooldownSeconds = 1f;

		[Serializable]
		private class AuthResponse
		{
			public string access_token;
			public string refresh_token;
			public AuthUser user;
		}

		[Serializable]
		private class RefreshTokenPayload
		{
			public string refresh_token;
		}

		[Serializable]
		private class AuthUser
		{
			public string id;
		}

		[Serializable]
		public class ProfileStatsSummary
		{
			public int totalPlayTimeSeconds;
			public int queensWins;
			public int patchesWins;
			public int wordleWins;
			public int middleWins;
			public int ladderWins;
			public int wheelWins;
			public int bestGeneralStreak;
			public int achievementsCount;
			public float queens6BestTime;
			public float queens7BestTime;
			public float patches6BestTime;
			public float patches7BestTime;
			public int wordlePlayed;
			public int middlePlayed;
			public int ladderPlayed;
			public int wheelPlayed;
			public int wordleBestStreak;
			public int middleBestStreak;
			public int ladderBestStreak;
			public int wheelBestStreak;
			public int wheelBestBonus;
			public int sudokuWins;
			public float sudokuBestTime;
			public int flowWins;
			public float flowBestTime;
		}

		[Serializable]
		private class BugReportPayload
		{
			public string player_id;
			public string nickname;
			public string message;
			public string app_version;
			public string device_model;
			public string platform;
		}

		[Serializable]
		private class PlayerUpsertPayload
		{
			public string id;
			public string nickname;
			public string friend_code;
			public int daily_streak;
			public int total_wins;
			public string showcase_badges;
			public string background_id;
			public string frame_id;
			public string title_id;
			public string banner_id;
			public string stats_json;
		}

		[Serializable]
		private class FriendProfileRpcPayload
		{
			public string target_player_id;
		}

		[Serializable]
		public class FriendProfileDto
		{
			public string id;
			public string nickname;
			public string friend_code;
			public int daily_streak;
			public int total_wins;
			public string showcase_badges;
			public string background_id;
			public string frame_id;
			public string title_id;
			public string stats_json;
			public PlayerLookupRow[] friends;
		}

		[Serializable]
		public class PlayerLookupRow
		{
			public string id;
			public string nickname;
			public string friend_code;
			public string banner_id;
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
			public string banner_id;
		}

		[Serializable]
		private class MyDailyScoreRow
		{
			public string mode_key;
			public bool won;
			public int score_value;
			public string score_summary;
			public bool used_hint;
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
		private class RemoveFriendRpcPayload
		{
			public string target_friend_id;
		}

		[Serializable]
		private class OtpVerifyPayload
		{
			public string email;
			public string token;
			public string type;
		}

		[Serializable]
		private class ResendOtpPayload
		{
			public string email;
			public string type;
		}

		[Serializable]
		private class RecoverPayload
		{
			public string email;
		}

		[Serializable]
		private class PasswordUpdatePayload
		{
			public string password;
		}

		[Serializable]
		private class ArrayWrapper<T>
		{
			public T[] items;
		}

		/// <summary>
		/// Oyuncunun sunucu oturumu yoksa anonim giriş yapar ve JWT token alır.
		/// </summary>
		public static Task<bool> EnsureSignedInAsync()
		{
			if (_activeEnsureSignInTask != null && !_activeEnsureSignInTask.IsCompleted)
				return _activeEnsureSignInTask;
			_activeEnsureSignInTask = EnsureSignedInInternalAsync();
			return _activeEnsureSignInTask;
		}

		private static async Task<bool> EnsureSignedInInternalAsync()
		{
			if (!OnlineConfig.IsConfigured) return false;
			var profile = OnlineProfileService.Data;

			if (!string.IsNullOrEmpty(profile.accessToken) && !string.IsNullOrEmpty(profile.playerId))
			{
				if (!profile.profileSynced)
					await UpsertMyProfileAsync();
				if (!_hasSyncedTodayScoresThisSession)
					await SyncTodayDailyScoresAsync();
				return !string.IsNullOrEmpty(profile.accessToken) && !string.IsNullOrEmpty(profile.playerId);
			}

			// Anonim giriş isteği: Supabase kullanıcı için yeni bir UUID ve access_token (JWT) üretir
			string url = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/auth/v1/signup";
			var (ok, body) = await SendRequestAsync("POST", url, "{}", useUserToken: false);
			if (!ok || string.IsNullOrEmpty(body)) return false;

			AuthResponse auth = TryFromJson<AuthResponse>(body);
			if (auth == null || string.IsNullOrEmpty(auth.access_token) || auth.user == null || string.IsNullOrEmpty(auth.user.id))
				return false;

			profile.playerId = auth.user.id;
			profile.accessToken = auth.access_token;
			if (!string.IsNullOrEmpty(auth.refresh_token))
				profile.refreshToken = auth.refresh_token;
			profile.profileSynced = false;
			OnlineProfileService.Save();

			bool upserted = await UpsertMyProfileAsync();
			await SyncTodayDailyScoresAsync();
			return upserted;
		}

		/// <summary>
		/// Anonim hesabı kalıcı e-posta + şifre hesabına yükseltir veya sıfırdan kayıt açar.
		/// Confirm email açıksa needsOtp=true döner ve 6 haneli kod doğrulaması istenir.
		/// </summary>
		public static async Task<(bool success, bool needsOtp, bool isUpgrade, string message)> RegisterOrUpgradeAccountAsync(string email, string password, bool isTurkish)
		{
			if (!OnlineConfig.IsConfigured)
				return (false, false, false, isTurkish ? "Sunucu yapılandırılmamış." : "Server not configured.");

			if (Time.realtimeSinceStartup - _lastAuthAttemptTime < AuthCooldownSeconds)
				return (false, false, false, isTurkish ? "Lütfen birkaç saniye bekleyip tekrar dene." : "Please wait a few seconds before trying again.");
			_lastAuthAttemptTime = Time.realtimeSinceStartup;

			string cleanEmail = (email ?? string.Empty).Trim();
			if (string.IsNullOrEmpty(cleanEmail) || !cleanEmail.Contains("@"))
				return (false, false, false, isTurkish ? "Geçerli bir e-posta gir." : "Enter a valid email.");
			if (string.IsNullOrEmpty(password) || password.Length < 6)
				return (false, false, false, isTurkish ? "Şifre en az 6 karakter olmalı." : "Password must be at least 6 characters.");

			var p = OnlineProfileService.Data;
			string payload = JsonUtility.ToJson(new EmailPasswordPayload { email = cleanEmail, password = password });

			// Eğer zaten anonim oturumumuz varsa PUT /auth/v1/user ile aynı hesaba e-posta bağlarız
			if (!string.IsNullOrEmpty(p.accessToken))
			{
				string upgradeUrl = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/auth/v1/user";
				var (ok, statusCode, body) = await SendRequestDetailedAsync("PUT", upgradeUrl, payload, useUserToken: true);
				if (ok)
				{
					// Confirm email açıksa sunucu new_email alanı döner ve email_change OTP bekler
					bool pendingConfirm = !string.IsNullOrEmpty(body) && body.Contains("new_email");
					if (pendingConfirm)
					{
						return (true, true, true, isTurkish
							? "E-postana doğrulama kodu gönderildi."
							: "A verification code was sent to your email.");
					}

					p.isRegistered = true;
					p.email = cleanEmail;
					OnlineProfileService.Save();
					await UpsertMyProfileAsync();
					return (true, false, true, isTurkish ? "Hesap bağlandı! Verilerin korundu." : "Account linked! Your progress is saved.");
				}

				// Eski/silinmiş kullanıcıya ait geçersiz JWT varsa yerel oturumu sıfırlayıp sıfırdan kayıt akışına düş
				if (statusCode == 401 || statusCode == 403 || statusCode == 404)
				{
					p.accessToken = string.Empty;
					p.refreshToken = string.Empty;
					p.playerId = string.Empty;
					p.isRegistered = false;
					p.email = string.Empty;
					p.profileSynced = false;
					OnlineProfileService.Save();
				}
				else
				{
					return (false, false, true, ExtractServerError(body, isTurkish ? "Kayıt/bağlama başarısız." : "Registration failed.", isTurkish));
				}
			}

			// Oturum yoksa sıfırdan e-posta + şifre ile kayıt ol
			string signupUrl = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/auth/v1/signup";
			var (sOk, sBody) = await SendRequestAsync("POST", signupUrl, payload, useUserToken: false);
			if (!sOk || string.IsNullOrEmpty(sBody))
				return (false, false, false, ExtractServerError(sBody, isTurkish ? "Kayıt başarısız." : "Sign up failed.", isTurkish));

			AuthResponse auth = TryFromJson<AuthResponse>(sBody);
			if (auth == null || string.IsNullOrEmpty(auth.access_token) || auth.user == null)
			{
				return (true, true, false, isTurkish
					? "E-postana doğrulama kodu gönderildi."
					: "A verification code was sent to your email.");
			}

			p.playerId = auth.user.id;
			p.accessToken = auth.access_token;
			if (!string.IsNullOrEmpty(auth.refresh_token))
				p.refreshToken = auth.refresh_token;
			p.isRegistered = true;
			p.email = cleanEmail;
			p.profileSynced = false;
			OnlineProfileService.Save();
			await UpsertMyProfileAsync();
			await SyncTodayDailyScoresAsync();
			return (true, false, false, isTurkish ? "Kayıt başarılı!" : "Registered!");
		}

		public static async Task<(bool success, string message)> VerifyEmailOtpAsync(string email, string code, bool isUpgrade, bool isTurkish)
		{
			if (!OnlineConfig.IsConfigured)
				return (false, isTurkish ? "Sunucu yapılandırılmamış." : "Server not configured.");

			string cleanEmail = (email ?? string.Empty).Trim();
			string cleanCode = (code ?? string.Empty).Trim();
			if (cleanCode.Length < 4)
				return (false, isTurkish ? "Doğrulama kodunu eksiksiz gir." : "Enter the verification code.");

			string url = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/auth/v1/verify";
			string payload = JsonUtility.ToJson(new OtpVerifyPayload
			{
				email = cleanEmail,
				token = cleanCode,
				type = isUpgrade ? "email_change" : "signup"
			});

			var (ok, body) = await SendRequestAsync("POST", url, payload, useUserToken: false);
			if (!ok || string.IsNullOrEmpty(body))
				return (false, ExtractServerError(body, isTurkish ? "Kod hatalı veya süresi dolmuş." : "Invalid or expired code.", isTurkish));

			AuthResponse auth = TryFromJson<AuthResponse>(body);
			var p = OnlineProfileService.Data;
			if (auth != null && !string.IsNullOrEmpty(auth.access_token))
			{
				p.accessToken = auth.access_token;
				if (!string.IsNullOrEmpty(auth.refresh_token))
					p.refreshToken = auth.refresh_token;
				if (auth.user != null && !string.IsNullOrEmpty(auth.user.id))
					p.playerId = auth.user.id;
			}
			p.isRegistered = true;
			p.email = cleanEmail;
			p.profileSynced = false;
			OnlineProfileService.Save();

			await FetchSocialStateAsync();
			await SyncTodayDailyScoresAsync();
			return (true, isTurkish ? "E-posta doğrulandı! Hesabın hazır." : "Email verified! Account ready.");
		}

		public static async Task<(bool success, string message)> ResendEmailOtpAsync(string email, bool isUpgrade, bool isTurkish)
		{
			if (!OnlineConfig.IsConfigured)
				return (false, isTurkish ? "Sunucu yapılandırılmamış." : "Server not configured.");
			if (Time.realtimeSinceStartup - _lastAuthAttemptTime < AuthCooldownSeconds)
				return (false, isTurkish ? "Lütfen birkaç saniye bekle." : "Please wait a moment.");
			_lastAuthAttemptTime = Time.realtimeSinceStartup;

			string url = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/auth/v1/resend";
			string payload = JsonUtility.ToJson(new ResendOtpPayload
			{
				email = (email ?? string.Empty).Trim(),
				type = isUpgrade ? "email_change" : "signup"
			});
			var (ok, body) = await SendRequestAsync("POST", url, payload, useUserToken: false);
			if (!ok)
				return (false, ExtractServerError(body, isTurkish ? "Kod gönderilemedi." : "Could not resend code.", isTurkish));
			return (true, isTurkish ? "Yeni doğrulama kodu gönderildi." : "New verification code sent.");
		}

		public static async Task<(bool success, string message)> SendPasswordRecoveryAsync(string email, bool isTurkish)
		{
			if (!OnlineConfig.IsConfigured)
				return (false, isTurkish ? "Sunucu yapılandırılmamış." : "Server not configured.");
			if (Time.realtimeSinceStartup - _lastAuthAttemptTime < AuthCooldownSeconds)
				return (false, isTurkish ? "Lütfen birkaç saniye bekle." : "Please wait a moment.");
			_lastAuthAttemptTime = Time.realtimeSinceStartup;

			string cleanEmail = (email ?? string.Empty).Trim();
			if (string.IsNullOrEmpty(cleanEmail) || !cleanEmail.Contains("@"))
				return (false, isTurkish ? "Geçerli bir e-posta gir." : "Enter a valid email.");

			string url = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/auth/v1/recover";
			string payload = JsonUtility.ToJson(new RecoverPayload { email = cleanEmail });
			var (ok, body) = await SendRequestAsync("POST", url, payload, useUserToken: false);
			if (!ok)
				return (false, ExtractServerError(body, isTurkish ? "Sıfırlama kodu gönderilemedi." : "Failed to send recovery code.", isTurkish));

			return (true, isTurkish ? "Şifre sıfırlama kodu e-postana gönderildi." : "Recovery code sent to your email.");
		}

		public static async Task<(bool success, string message)> CompletePasswordRecoveryAsync(string email, string code, string newPassword, bool isTurkish)
		{
			if (!OnlineConfig.IsConfigured)
				return (false, isTurkish ? "Sunucu yapılandırılmamış." : "Server not configured.");

			string cleanEmail = (email ?? string.Empty).Trim();
			string cleanCode = (code ?? string.Empty).Trim();
			if (cleanCode.Length < 4)
				return (false, isTurkish ? "Doğrulama kodunu gir." : "Enter the verification code.");
			if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6)
				return (false, isTurkish ? "Yeni şifre en az 6 karakter olmalı." : "New password must be at least 6 characters.");

			string verifyUrl = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/auth/v1/verify";
			string verifyPayload = JsonUtility.ToJson(new OtpVerifyPayload
			{
				email = cleanEmail,
				token = cleanCode,
				type = "recovery"
			});

			var (vOk, vBody) = await SendRequestAsync("POST", verifyUrl, verifyPayload, useUserToken: false);
			if (!vOk || string.IsNullOrEmpty(vBody))
				return (false, ExtractServerError(vBody, isTurkish ? "Kod hatalı veya süresi dolmuş." : "Invalid or expired code.", isTurkish));

			AuthResponse auth = TryFromJson<AuthResponse>(vBody);
			if (auth == null || string.IsNullOrEmpty(auth.access_token))
				return (false, isTurkish ? "Doğrulama yanıtı alınamadı." : "Verification failed.");

			var p = OnlineProfileService.Data;
			p.accessToken = auth.access_token;
			if (!string.IsNullOrEmpty(auth.refresh_token))
				p.refreshToken = auth.refresh_token;
			if (auth.user != null && !string.IsNullOrEmpty(auth.user.id))
				p.playerId = auth.user.id;
			p.isRegistered = true;
			p.email = cleanEmail;
			OnlineProfileService.Save();

			string updateUrl = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/auth/v1/user";
			string updatePayload = JsonUtility.ToJson(new PasswordUpdatePayload { password = newPassword });
			var (uOk, uBody) = await SendRequestAsync("PUT", updateUrl, updatePayload, useUserToken: true);
			if (!uOk)
				return (false, ExtractServerError(uBody, isTurkish ? "Şifre güncellenemedi." : "Could not update password.", isTurkish));

			await SyncProfileAndFriendsFromServerAsync();
			return (true, isTurkish ? "Şifren güncellendi ve giriş yapıldı!" : "Password updated and signed in!");
		}

		public static async Task<(bool success, string message)> DeleteMyAccountAsync(bool isTurkish)
		{
			if (!OnlineConfig.IsConfigured)
				return (false, isTurkish ? "Sunucu yapılandırılmamış." : "Server not configured.");

			string url = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/rest/v1/rpc/delete_my_account";
			var (ok, body) = await SendRequestAsync("POST", url, "{}", useUserToken: true);
			if (!ok)
				return (false, ExtractServerError(body, isTurkish ? "Hesap silinemedi." : "Could not delete account.", isTurkish));

			SignOutToGuest();
			return (true, isTurkish ? "Hesabın ve tüm sunucu verilerin silindi." : "Your account and server data were deleted.");
		}

		public static async Task<bool> RemoveFriendAsync(string friendId)
		{
			if (!OnlineConfig.IsConfigured || string.IsNullOrEmpty(friendId)) return false;
			string url = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/rest/v1/rpc/remove_friend";
			string payload = JsonUtility.ToJson(new RemoveFriendRpcPayload { target_friend_id = friendId });
			var (ok, _) = await SendRequestAsync("POST", url, payload, useUserToken: true);
			if (ok)
			{
				OnlineProfileService.Data.friends.RemoveAll(f => f.playerId == friendId);
				OnlineProfileService.Save();
			}
			return ok;
		}

		public static async Task SyncTodayDailyScoresAsync()
		{
			if (!OnlineConfig.IsConfigured || _isSyncingDailyScores) return;
			var p = OnlineProfileService.Data;
			if (string.IsNullOrEmpty(p.accessToken) || string.IsNullOrEmpty(p.playerId)) return;

			string todayKey = DailySaveService.GetTodayKey();
			var results = DailySaveService.Data.results;
			if (results == null) return;

			_isSyncingDailyScores = true;
			try
			{
				bool allSucceeded = true;
				for (int i = 0; i < results.Count; i++)
				{
					DailyPuzzleResult r = results[i];
					if (r != null && r.completed && (!r.synced || r.dateKey == todayKey) && !r.synced)
					{
						int scoreVal = DailySaveService.ComputeLeaderboardScore(r.modeKey, r.won, r.scoreSummary, r.detailLines);
						bool uploaded = await UpsertDailyScoreDirectAsync(r.dateKey, r.modeKey, r.won, scoreVal, r.scoreSummary, r.usedHint);
						if (uploaded)
							r.synced = true;
						else
							allSucceeded = false;
					}
				}
				DailySaveService.Save();
				_hasSyncedTodayScoresThisSession = allSucceeded;
			}
			finally
			{
				_isSyncingDailyScores = false;
			}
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

			AuthResponse auth = TryFromJson<AuthResponse>(body);
			if (auth == null || string.IsNullOrEmpty(auth.access_token) || auth.user == null)
				return (false, isTurkish ? "Giriş yanıtı okunamadı." : "Invalid login response.");

			var p = OnlineProfileService.Data;
			p.playerId = auth.user.id;
			p.accessToken = auth.access_token;
			if (!string.IsNullOrEmpty(auth.refresh_token))
				p.refreshToken = auth.refresh_token;
			p.isRegistered = true;
			p.email = cleanEmail;
			p.profileSynced = true;
			p.friends.Clear();
			IncomingRequests.Clear();
			OutgoingRequests.Clear();
			_hasSyncedTodayScoresThisSession = false;
			OnlineProfileService.Save();

			await FetchSocialStateAsync();
			await SyncTodayDailyScoresAsync();
			return (true, isTurkish ? "Giriş yapıldı!" : "Signed in!");
		}

		public static async Task SyncProfileAndFriendsFromServerAsync()
		{
			if (!OnlineConfig.IsConfigured) return;
			var p = OnlineProfileService.Data;
			if (string.IsNullOrEmpty(p.accessToken) || string.IsNullOrEmpty(p.playerId)) return;

			string pUrl = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/rest/v1/players?id=eq.{UnityWebRequest.EscapeURL(p.playerId)}&select=id,nickname,friend_code";
			var (ok, pStatus, body) = await SendRequestDetailedAsync("GET", pUrl, null, useUserToken: true);
			if (!ok && (pStatus == 401 || pStatus == 403))
			{
				// Sunucuda silinmiş veya yenileme anahtarı da geçersiz kalmış oturum: yerel oturumu temizle
				p.accessToken = string.Empty;
				p.refreshToken = string.Empty;
				p.playerId = string.Empty;
				p.isRegistered = false;
				p.email = string.Empty;
				p.profileSynced = false;
				p.friends.Clear();
				IncomingRequests.Clear();
				OutgoingRequests.Clear();
				_hasSyncedTodayScoresThisSession = false;
				OnlineProfileService.Save();
				return;
			}
			if (ok && !string.IsNullOrEmpty(body))
			{
				PlayerLookupRow[] rows = ParseJsonArray<PlayerLookupRow>(body);
				if (rows != null && rows.Length > 0)
				{
					if (!string.IsNullOrEmpty(rows[0].nickname))
						p.nickname = rows[0].nickname;
					if (!string.IsNullOrEmpty(rows[0].friend_code))
						p.friendCode = rows[0].friend_code;
				}
				else
				{
					await UpsertMyProfileAsync();
				}
			}

			string fUrl = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/rest/v1/friendships?player_id=eq.{UnityWebRequest.EscapeURL(p.playerId)}&select=friend_id,players:friend_id(id,nickname,friend_code,banner_id)";
			var (fOk, fBody) = await SendRequestAsync("GET", fUrl, null, useUserToken: true);
			if (fOk && !string.IsNullOrEmpty(fBody))
			{
				FriendshipRowDto[] fRows = ParseJsonArray<FriendshipRowDto>(fBody);
				if (fRows != null)
				{
					p.friends.Clear();
					for (int i = 0; i < fRows.Length; i++)
					{
						if (fRows[i].players != null && !string.IsNullOrEmpty(fRows[i].players.id))
						{
							p.friends.Add(new FriendEntry
							{
								playerId = fRows[i].players.id,
								nickname = !string.IsNullOrEmpty(fRows[i].players.nickname) ? fRows[i].players.nickname : "Oyuncu",
								friendCode = fRows[i].players.friend_code ?? string.Empty,
								bannerId = fRows[i].players.banner_id ?? "default"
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
			p.refreshToken = string.Empty;
			p.playerId = Guid.NewGuid().ToString("N");
			p.nickname = "Oyuncu";
			p.friendCode = $"OYUNCU#{UnityEngine.Random.Range(1000, 9999)}";
			p.isRegistered = false;
			p.email = string.Empty;
			p.profileSynced = false;
			p.friends.Clear();
			IncomingRequests.Clear();
			OutgoingRequests.Clear();
			_hasSyncedTodayScoresThisSession = false;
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
			string badgesStr = StatsSaveService.Data.showcaseBadges != null
				? string.Join(",", StatsSaveService.Data.showcaseBadges)
				: string.Empty;
			int genStreak = DailySaveService.GetGeneralDailyStreak();
			int totalWins = StatsSaveService.GetTotalWins();
			var sd = StatsSaveService.Data;
			string bgId = !string.IsNullOrEmpty(sd.selectedProfileBackgroundId)
				? sd.selectedProfileBackgroundId
				: Queens.UI.ThemeManager.CurrentBackground.Id;
			string frameId = string.IsNullOrEmpty(sd.selectedFrameId) ? "default" : sd.selectedFrameId;
			string titleId = string.IsNullOrEmpty(sd.selectedTitleId) ? "none" : sd.selectedTitleId;
			string bannerId = string.IsNullOrEmpty(sd.selectedBannerId) ? "default" : sd.selectedBannerId;
			string statsJson = JsonUtility.ToJson(new ProfileStatsSummary
			{
				totalPlayTimeSeconds = Mathf.RoundToInt(sd.totalPlayTimeSeconds),
				queensWins = sd.queens6Solved + sd.queens7Solved,
				patchesWins = sd.patches6Solved + sd.patches7Solved,
				wordleWins = sd.wordleWon,
				middleWins = sd.middleWon,
				ladderWins = sd.ladderWon,
				wheelWins = sd.wheelWon,
				bestGeneralStreak = DailySaveService.GetBestGeneralDailyStreak(),
				achievementsCount = sd.unlockedAchievements != null ? sd.unlockedAchievements.Count : 0,
				queens6BestTime = sd.queens6BestTime,
				queens7BestTime = sd.queens7BestTime,
				patches6BestTime = sd.patches6BestTime,
				patches7BestTime = sd.patches7BestTime,
				wordlePlayed = sd.wordlePlayed,
				middlePlayed = sd.middlePlayed,
				ladderPlayed = sd.ladderPlayed,
				wheelPlayed = sd.wheelPlayed,
				wordleBestStreak = sd.wordleBestStreak,
				middleBestStreak = sd.middleBestStreak,
				ladderBestStreak = sd.ladderBestStreak,
				wheelBestStreak = sd.wheelBestStreak,
				wheelBestBonus = sd.wheelBestBonus,
				sudokuWins = sd.sudokuEasySolved + sd.sudokuMediumSolved + sd.sudokuHardSolved,
				sudokuBestTime = sd.sudokuBestTime,
				flowWins = sd.flowEasySolved + sd.flowMediumSolved + sd.flowHardSolved,
				flowBestTime = sd.flowBestTime
			});

			string json = JsonUtility.ToJson(new PlayerUpsertPayload
			{
				id = p.playerId,
				nickname = p.nickname,
				friend_code = p.friendCode,
				daily_streak = genStreak,
				total_wins = totalWins,
				showcase_badges = badgesStr,
				background_id = bgId,
				frame_id = frameId,
				title_id = titleId,
				banner_id = bannerId,
				stats_json = statsJson
			});

			var (ok, statusCode, _) = await SendRequestDetailedAsync("POST", url, json, useUserToken: true, extraPrefer: "resolution=merge-duplicates");
			if (!ok && statusCode == 409)
			{
				// friend_code çakışırsa otomatik yeni 4 haneli kod üretip tekrar dene
				string prefix = p.friendCode != null && p.friendCode.Contains("#") ? p.friendCode.Split('#')[0] : "OYUNCU";
				p.friendCode = $"{prefix}#{UnityEngine.Random.Range(1000, 10000)}";
				json = JsonUtility.ToJson(new PlayerUpsertPayload
				{
					id = p.playerId,
					nickname = p.nickname,
					friend_code = p.friendCode,
					daily_streak = genStreak,
					total_wins = totalWins,
					showcase_badges = badgesStr,
					background_id = bgId,
					frame_id = frameId,
					title_id = titleId,
					banner_id = bannerId,
					stats_json = statsJson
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

		public static async Task<FriendProfileDto> FetchFriendProfileAsync(string friendPlayerId)
		{
			if (!OnlineConfig.IsConfigured || string.IsNullOrEmpty(friendPlayerId)) return null;
			if (!await EnsureSignedInAsync()) return null;

			string url = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/rest/v1/rpc/get_friend_profile";
			string payload = JsonUtility.ToJson(new FriendProfileRpcPayload { target_player_id = friendPlayerId });
			var (ok, _, body) = await SendRequestDetailedAsync("POST", url, payload, useUserToken: true);
			if (!ok || string.IsNullOrEmpty(body)) return null;
			return TryFromJson<FriendProfileDto>(body);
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

			string code = (rawCode ?? string.Empty).Trim().ToUpperInvariant();
			if (string.IsNullOrEmpty(code) || !code.Contains("#"))
				return (false, isTurkish ? "Geçerli bir kod gir (Örn: EREN#4821)." : "Enter a valid code (e.g. EREN#4821).");

			string myCode = (OnlineProfileService.Data.friendCode ?? string.Empty).ToUpperInvariant();
			if (!string.IsNullOrEmpty(myCode) && code == myCode)
				return (false, isTurkish ? "Kendine istek gönderemezsin." : "You cannot add yourself.");

			if (OnlineProfileService.Data.friends.Count >= 50)
				return (false, isTurkish ? "Maksimum arkadaş sınırına (50) ulaştın." : "Friend limit (50) reached.");

			if (Time.realtimeSinceStartup - _lastFriendLookupTime < FriendLookupCooldownSeconds)
				return (false, isTurkish ? "Çok hızlı işlem yaptın, 1 saniye bekle." : "Please wait 1 second.");
			_lastFriendLookupTime = Time.realtimeSinceStartup;

			if (!await EnsureSignedInAsync())
				return (false, isTurkish ? "Sunucuya bağlanılamadı." : "Could not connect to server.");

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
			if (string.IsNullOrEmpty(OnlineProfileService.Data.playerId))
			{
				if (!await EnsureSignedInAsync()) return;
			}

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
						if (rows[i].sender == null || string.IsNullOrEmpty(rows[i].sender.id)) continue;
						IncomingRequests.Add(new FriendRequestEntry
						{
							id = rows[i].id,
							otherPlayerId = rows[i].sender.id,
							otherNickname = !string.IsNullOrEmpty(rows[i].sender.nickname) ? rows[i].sender.nickname : "Oyuncu",
							otherFriendCode = rows[i].sender.friend_code ?? string.Empty,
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
						if (rows[i].receiver == null || string.IsNullOrEmpty(rows[i].receiver.id)) continue;
						OutgoingRequests.Add(new FriendRequestEntry
						{
							id = rows[i].id,
							otherPlayerId = rows[i].receiver.id,
							otherNickname = !string.IsNullOrEmpty(rows[i].receiver.nickname) ? rows[i].receiver.nickname : "Oyuncu",
							otherFriendCode = rows[i].receiver.friend_code ?? string.Empty,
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
			return await UpsertDailyScoreDirectAsync(dateKey, modeKey, won, scoreValue, scoreSummary, usedHint);
		}

		private static async Task<bool> UpsertDailyScoreDirectAsync(
			string dateKey,
			string modeKey,
			bool won,
			int scoreValue,
			string scoreSummary,
			bool usedHint)
		{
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

			string url = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/rest/v1/daily_scores?date_key=eq.{UnityWebRequest.EscapeURL(dateKey)}&mode_key=eq.{UnityWebRequest.EscapeURL(modeKey)}&select=player_id,won,score_value,score_summary,used_hint,players(nickname,friend_code,banner_id)&limit=100";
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
					nickname = (r.players != null && !string.IsNullOrEmpty(r.players.nickname)) ? r.players.nickname : "Oyuncu",
					friendCode = r.players != null ? (r.players.friend_code ?? string.Empty) : string.Empty,
					dateKey = dateKey,
					modeKey = modeKey,
					won = r.won,
					scoreValue = r.score_value,
					scoreSummary = r.score_summary,
					usedHint = r.used_hint,
					isMe = r.player_id == myId,
					bannerId = r.players != null ? (r.players.banner_id ?? "default") : "default"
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

		/// <summary>
		/// Aynı hesapla başka bir cihazdan bugün tamamlanan günlük bulmacaları yerelde işaretler.
		/// </summary>
		public static async Task<bool> SyncMyTodayDailyScoresAsync()
		{
			if (!OnlineConfig.IsConfigured) return false;
			if (!await EnsureSignedInAsync()) return false;

			string myId = OnlineProfileService.Data.playerId;
			if (string.IsNullOrEmpty(myId)) return false;

			string todayKey = DailySaveService.GetTodayKey();
			string url = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/rest/v1/daily_scores?player_id=eq.{UnityWebRequest.EscapeURL(myId)}&date_key=eq.{UnityWebRequest.EscapeURL(todayKey)}&select=mode_key,won,score_value,score_summary,used_hint";
			var (ok, body) = await SendRequestAsync("GET", url, null, useUserToken: true);
			if (!ok || string.IsNullOrEmpty(body)) return false;

			MyDailyScoreRow[] rows = ParseJsonArray<MyDailyScoreRow>(body);
			if (rows == null || rows.Length == 0) return false;

			bool changed = false;
			for (int i = 0; i < rows.Length; i++)
			{
				MyDailyScoreRow r = rows[i];
				if (string.IsNullOrEmpty(r.mode_key)) continue;
				DailyPuzzleResult existing = DailySaveService.GetResult(todayKey, r.mode_key);
				if (existing == null || !existing.completed)
				{
					DailySaveService.MarkCompletedFromCloud(todayKey, r.mode_key, r.won, r.score_summary ?? string.Empty, r.used_hint);
					changed = true;
				}
			}
			return changed;
		}

		public static async Task<(bool success, string message)> SubmitBugReportAsync(string rawMessage, bool isTurkish)
		{
			string msg = (rawMessage ?? string.Empty).Trim();
			if (msg.Length < 8)
				return (false, isTurkish ? "Lütfen hatayı en az 8 karakter ile açıkla." : "Please describe the bug in at least 8 characters.");
			if (msg.Length > 400)
				msg = msg.Substring(0, 400);

			var sd = StatsSaveService.Data;
			double nowSec = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
			if (sd.dailyBugReportDate != today)
			{
				sd.dailyBugReportDate = today;
				sd.dailyBugReportCount = 0;
			}

			if (sd.dailyBugReportCount >= 20)
				return (false, isTurkish ? "Günlük hata bildirim sınırına (20) ulaştın. Yarın tekrar deneyebilirsin." : "Daily bug report limit (20) reached. Try again tomorrow.");

			if (sd.hourlyBugReportWindowStartUtc <= 0 || (nowSec - sd.hourlyBugReportWindowStartUtc) >= 3600.0)
			{
				sd.hourlyBugReportWindowStartUtc = nowSec;
				sd.hourlyBugReportCount = 0;
			}

			if (sd.hourlyBugReportCount >= 10)
			{
				int waitMins = Mathf.Max(1, Mathf.CeilToInt((float)(3600.0 - (nowSec - sd.hourlyBugReportWindowStartUtc)) / 60f));
				return (false, isTurkish ? $"Saatlik bildirim sınırına (10) ulaştın. {waitMins} dakika sonra tekrar dene." : $"Hourly limit (10) reached. Try again in {waitMins} minute(s).");
			}

			if (!OnlineConfig.IsConfigured)
				return (false, isTurkish ? "Sunucu bağlantısı yapılandırılmamış." : "Server not configured.");

			if (!await EnsureSignedInAsync())
				return (false, isTurkish ? "Sunucuya bağlanılamadı." : "Could not connect to server.");

			string url = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/rest/v1/bug_reports";
			string payload = JsonUtility.ToJson(new BugReportPayload
			{
				player_id = OnlineProfileService.Data.playerId,
				nickname = OnlineProfileService.Data.nickname,
				message = msg,
				app_version = Application.version,
				device_model = SystemInfo.deviceModel,
				platform = Application.platform.ToString()
			});

			var (ok, statusCode, _) = await SendRequestDetailedAsync("POST", url, payload, useUserToken: true);
			if (!ok)
			{
				if (statusCode == 429)
					return (false, isTurkish ? "Çok fazla bildirim gönderildi, biraz bekle." : "Too many reports, please wait.");
				return (false, isTurkish ? "Hata bildirimi gönderilemedi. İnternetini kontrol et." : "Failed to send bug report.");
			}

			sd.lastBugReportUtcSeconds = nowSec;
			sd.hourlyBugReportCount++;
			sd.dailyBugReportCount++;
			StatsSaveService.Save();
			return (true, isTurkish ? "Hata bildirimin alındı. Teşekkürler!" : "Bug report submitted. Thank you!");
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

		public static Task<bool> RefreshSessionAsync()
		{
			if (_activeRefreshTask != null && !_activeRefreshTask.IsCompleted)
				return _activeRefreshTask;
			_activeRefreshTask = RefreshSessionInternalAsync();
			return _activeRefreshTask;
		}

		private static async Task<bool> RefreshSessionInternalAsync()
		{
			if (!OnlineConfig.IsConfigured) return false;
			var p = OnlineProfileService.Data;
			if (string.IsNullOrEmpty(p.refreshToken)) return false;

			string url = $"{OnlineConfig.SupabaseUrl.TrimEnd('/')}/auth/v1/token?grant_type=refresh_token";
			string payload = JsonUtility.ToJson(new RefreshTokenPayload { refresh_token = p.refreshToken });
			var (ok, statusCode, body) = await SendRequestDetailedAsync("POST", url, payload, useUserToken: false, extraPrefer: null, allowRefreshRetry: false);
			if (ok && !string.IsNullOrEmpty(body))
			{
				AuthResponse auth = TryFromJson<AuthResponse>(body);
				if (auth != null && !string.IsNullOrEmpty(auth.access_token))
				{
					p.accessToken = auth.access_token;
					if (!string.IsNullOrEmpty(auth.refresh_token))
						p.refreshToken = auth.refresh_token;
					if (auth.user != null && !string.IsNullOrEmpty(auth.user.id))
						p.playerId = auth.user.id;
					OnlineProfileService.Save();
					return true;
				}
			}

			if (statusCode == 400 || statusCode == 401 || statusCode == 403)
			{
				p.accessToken = string.Empty;
				p.refreshToken = string.Empty;
				p.playerId = string.Empty;
				p.isRegistered = false;
				p.email = string.Empty;
				p.profileSynced = false;
				p.friends.Clear();
				IncomingRequests.Clear();
				OutgoingRequests.Clear();
				_hasSyncedTodayScoresThisSession = false;
				OnlineProfileService.Save();
			}
			return false;
		}

		private static async Task<(bool ok, long statusCode, string body)> SendRequestDetailedAsync(
			string method,
			string url,
			string jsonBody,
			bool useUserToken,
			string extraPrefer = null,
			bool allowRefreshRetry = true)
		{
			long statusCode;
			string responseBody;
			bool success;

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

				success = req.result == UnityWebRequest.Result.Success;
				statusCode = req.responseCode;
				responseBody = req.downloadHandler != null ? req.downloadHandler.text : string.Empty;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
				if (!success)
					Debug.LogWarning($"Supabase {method} {url} failed ({req.responseCode}): {req.error} | {responseBody}");
#endif
			}

			if (!success && statusCode == 401 && useUserToken && allowRefreshRetry && !string.IsNullOrEmpty(OnlineProfileService.Data.refreshToken))
			{
				if (await RefreshSessionAsync())
					return await SendRequestDetailedAsync(method, url, jsonBody, useUserToken, extraPrefer, allowRefreshRetry: false);
			}

			return (success, statusCode, responseBody);
		}

		private static T TryFromJson<T>(string json) where T : class
		{
			if (string.IsNullOrEmpty(json)) return null;
			try
			{
				return JsonUtility.FromJson<T>(json);
			}
			catch
			{
				return null;
			}
		}

		private static T[] ParseJsonArray<T>(string jsonArray)
		{
			if (string.IsNullOrEmpty(jsonArray)) return null;
			try
			{
				// Unity'nin JsonUtility sınıfı kök dizideki JSON dizisini ([...]) doğrudan okuyamadığı için nesneye sarıyoruz
				string wrapped = $"{{\"items\":{jsonArray}}}";
				ArrayWrapper<T> wrapper = JsonUtility.FromJson<ArrayWrapper<T>>(wrapped);
				return wrapper != null ? wrapper.items : null;
			}
			catch
			{
				return null;
			}
		}
	}
}
