using System;
using System.Collections.Generic;
using System.IO;
using Queens.Online;
using UnityEngine;

namespace Queens.Data
{
	[Serializable]
	public class DailyPuzzleResult
	{
		public string dateKey;     // "yyyy-MM-dd"
		public string modeKey;     // "queens_6", "queens_7", "wordle_tr", "wordle_en", "middle_tr", "middle_en"
		public bool completed;
		public bool won;
		public bool usedHint;
		public bool usedCheck;
		public string targetWord;
		public string scoreSummary;
		public List<string> detailLines = new List<string>();
		public int boardSize;
		public int[] boardRegions;
		public int[] boardStates;
	}

	[Serializable]
	public class DailySaveData
	{
		public List<DailyPuzzleResult> results = new List<DailyPuzzleResult>();
	}

	/// <summary>
	/// Günlük bulmacaların deterministik tarih seed'lerini ve tamamlanma sonuçlarını diske kaydeder.
	/// İleride takvim görünümü için geçmiş gün kayıtlarını da saklar.
	/// </summary>
	public static class DailySaveService
	{
		private static readonly string SavePath = Path.Combine(Application.persistentDataPath, "daily_puzzles.json");
		private static DailySaveData _data;

		public static DailySaveData Data
		{
			get
			{
				if (_data == null) Load();
				return _data;
			}
		}

		public static string GetTodayKey()
		{
			return DateTime.Now.ToString("yyyy-MM-dd");
		}

		/// <summary>
		/// .NET string.GetHashCode() süreçler arası rastgele olduğu için kararlı FNV-1a 32-bit hash üretir.
		/// </summary>
		public static int GetDeterministicSeed(string dateKey, string modeKey)
		{
			string combined = $"{dateKey}_{modeKey}";
			unchecked
			{
				uint hash = 2166136261u;
				for (int i = 0; i < combined.Length; i++)
				{
					hash ^= combined[i];
					hash *= 16777619u;
				}
				return (int)(hash & 0x7FFFFFFFu);
			}
		}

		public static void Load()
		{
			try
			{
				if (File.Exists(SavePath))
				{
					string json = File.ReadAllText(SavePath);
					_data = JsonUtility.FromJson<DailySaveData>(json);
				}
			}
			catch (Exception ex)
			{
				Debug.LogWarning($"[DailySaveService] Okuma hatası: {ex.Message}");
			}

			if (_data == null) _data = new DailySaveData();
			if (_data.results == null) _data.results = new List<DailyPuzzleResult>();
		}

		public static void Save()
		{
			try
			{
				string json = JsonUtility.ToJson(Data, true);
				File.WriteAllText(SavePath, json);
			}
			catch (Exception ex)
			{
				Debug.LogWarning($"[DailySaveService] Yazma hatası: {ex.Message}");
			}
		}

		public static DailyPuzzleResult GetResult(string dateKey, string modeKey)
		{
			var list = Data.results;
			for (int i = 0; i < list.Count; i++)
			{
				if (list[i].dateKey == dateKey && list[i].modeKey == modeKey)
					return list[i];
			}
			return null;
		}

		public static void SaveResult(
			string dateKey,
			string modeKey,
			bool won,
			string targetWord,
			string scoreSummary,
			List<string> details = null,
			bool usedHint = false,
			bool usedCheck = false,
			int boardSize = 0,
			int[] boardRegions = null,
			int[] boardStates = null)
		{
			DailyPuzzleResult existing = GetResult(dateKey, modeKey);
			if (existing == null)
			{
				existing = new DailyPuzzleResult { dateKey = dateKey, modeKey = modeKey };
				Data.results.Add(existing);
			}

			existing.completed = true;
			existing.won = won;
			existing.usedHint = usedHint;
			existing.usedCheck = usedCheck;
			existing.targetWord = targetWord ?? string.Empty;
			existing.scoreSummary = scoreSummary ?? string.Empty;
			existing.detailLines = details != null ? new List<string>(details) : new List<string>();
			existing.boardSize = boardSize;
			existing.boardRegions = boardRegions != null ? (int[])boardRegions.Clone() : null;
			existing.boardStates = boardStates != null ? (int[])boardStates.Clone() : null;
			Save();

			if (OnlineConfig.IsConfigured && Application.isPlaying)
			{
				int scoreVal = ComputeLeaderboardScore(modeKey, won, existing.scoreSummary, existing.detailLines);
				_ = SupabaseOnlineService.SubmitDailyScoreAsync(dateKey, modeKey, won, scoreVal, existing.scoreSummary, usedHint);
			}
		}

		private static int ComputeLeaderboardScore(string modeKey, bool won, string scoreSummary, List<string> details)
		{
			if (!won) return 999999;

			// Süre bazlı modlar (MM:SS formatı aranır -> saniyeye çevrilir)
			if (!string.IsNullOrEmpty(scoreSummary))
			{
				int colonIdx = scoreSummary.IndexOf(':');
				if (colonIdx >= 2 && colonIdx + 2 < scoreSummary.Length)
				{
					string mmStr = scoreSummary.Substring(colonIdx - 2, 2);
					string ssStr = scoreSummary.Substring(colonIdx + 1, 2);
					if (int.TryParse(mmStr, out int mm) && int.TryParse(ssStr, out int ss))
						return mm * 60 + ss;
				}
			}

			// Tahmin/adım bazlı modlar (Wordle, MiddleWord, WordLadder)
			if (details != null && details.Count > 0)
				return details.Count;

			return 1;
		}

		public static string BuildShareText(string dateKey, string modeTitle, bool won, string scoreSummary, bool usedHint, bool isTurkish, bool usedCheck = false)
		{
			string displayDate = dateKey;
			if (DateTime.TryParseExact(dateKey, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime dt))
				displayDate = dt.ToString("dd.MM.yyyy");
			else if (string.IsNullOrEmpty(displayDate))
				displayDate = DateTime.Now.ToString("dd.MM.yyyy");

			string status = won
				? (isTurkish ? "Çözüldü!" : "Solved!")
				: (isTurkish ? "Tamamlanamadı" : "Not Solved");
			string hintText = usedHint
				? (isTurkish ? "İpucu kullanıldı" : "Hint used")
				: (isTurkish ? "İpucusuz" : "No hints");
			string checkText = usedCheck
				? (isTurkish ? " | Kontrol kullanıldı" : " | Check used")
				: string.Empty;
			string summaryPart = !string.IsNullOrEmpty(scoreSummary) ? $" | {scoreSummary}" : string.Empty;

			return $"Puzzle Hub — {displayDate}\n{modeTitle}\n{status}{summaryPart} | {hintText}{checkText}";
		}
	}
}
