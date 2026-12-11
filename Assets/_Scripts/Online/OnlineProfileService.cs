using System;
using System.IO;
using System.Text;
using UnityEngine;
using Queens.Wordle.Model;

namespace Queens.Online
{
	/// <summary>
	/// Oyuncunun çevrimiçi profilini, benzersiz arkadaş kodunu ve arkadaş listesini
	/// yerel diskte saklar (Adım 1). Adım 3'te bu veriler Supabase ile senkronize edilecek.
	/// </summary>
	public static class OnlineProfileService
	{
		private static readonly string SavePath = Path.Combine(Application.persistentDataPath, "online_profile.json");
		private static PlayerProfileData _data;

		public static PlayerProfileData Data
		{
			get
			{
				if (_data == null) Load();
				return _data;
			}
		}

		public static void Load()
		{
			try
			{
				if (File.Exists(SavePath))
				{
					string json = File.ReadAllText(SavePath, Encoding.UTF8);
					_data = JsonUtility.FromJson<PlayerProfileData>(json);
				}
			}
			catch
			{
				_data = null;
			}

			if (_data == null)
				_data = new PlayerProfileData();

			bool changed = false;
			if (string.IsNullOrEmpty(_data.playerId))
			{
				_data.playerId = Guid.NewGuid().ToString("N");
				changed = true;
			}
			if (string.IsNullOrEmpty(_data.nickname))
			{
				_data.nickname = "Oyuncu";
				changed = true;
			}
			if (string.IsNullOrEmpty(_data.friendCode))
			{
				_data.friendCode = GenerateFriendCode(_data.nickname);
				changed = true;
			}
			if (_data.friends == null)
			{
				_data.friends = new System.Collections.Generic.List<FriendEntry>();
				changed = true;
			}

			if (changed) Save();
		}

		public static void Save()
		{
			try
			{
				string json = JsonUtility.ToJson(_data, true);
				File.WriteAllText(SavePath, json, Encoding.UTF8);
			}
			catch (Exception e)
			{
				Debug.LogWarning($"OnlineProfileService Save error: {e.Message}");
			}
		}

		/// <summary>
		/// Takma adı hem TR hem EN uygunsuz kelime filtresinden geçirerek günceller.
		/// </summary>
		public static bool TryUpdateNickname(string rawName, out string errorMsg, bool isTurkish)
		{
			string trimmed = (rawName ?? string.Empty).Trim();
			if (trimmed.Length < 2 || trimmed.Length > 14)
			{
				errorMsg = isTurkish ? "İsim 2–14 karakter olmalı." : "Name must be 2–14 characters.";
				return false;
			}

			if (!WordContentFilter.IsAppropriateForPuzzle(trimmed, WordleLanguage.TR) ||
			    !WordContentFilter.IsAppropriateForPuzzle(trimmed, WordleLanguage.EN))
			{
				errorMsg = isTurkish ? "Bu isim uygun değil." : "This name is not allowed.";
				return false;
			}

			Data.nickname = trimmed;
			// Arkadaş kodunun ön ekini de yeni isimle güncelle, son 4 haneli sayıyı koru
			string suffix = ExtractCodeSuffix(Data.friendCode);
			Data.friendCode = $"{SanitizePrefix(trimmed)}#{suffix}";
			Data.profileSynced = false;
			Save();
			errorMsg = string.Empty;
			return true;
		}

		private static string GenerateFriendCode(string nickname)
		{
			int num = UnityEngine.Random.Range(1000, 10000);
			return $"{SanitizePrefix(nickname)}#{num}";
		}

		private static string ExtractCodeSuffix(string code)
		{
			if (!string.IsNullOrEmpty(code))
			{
				int idx = code.IndexOf('#');
				if (idx >= 0 && idx + 1 < code.Length)
					return code.Substring(idx + 1);
			}
			return UnityEngine.Random.Range(1000, 10000).ToString();
		}

		private static string SanitizePrefix(string raw)
		{
			StringBuilder sb = new StringBuilder();
			string upper = WordleCulture.ToUpper(raw ?? "OYUNCU", WordleLanguage.TR);
			for (int i = 0; i < upper.Length && sb.Length < 6; i++)
			{
				char ch = upper[i];
				if ((ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9'))
					sb.Append(ch);
				else if (ch == 'Ç') sb.Append('C');
				else if (ch == 'Ğ') sb.Append('G');
				else if (ch == 'İ') sb.Append('I');
				else if (ch == 'Ö') sb.Append('O');
				else if (ch == 'Ş') sb.Append('S');
				else if (ch == 'Ü') sb.Append('U');
			}
			return sb.Length > 0 ? sb.ToString() : "OYUNCU";
		}
	}
}
