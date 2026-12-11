using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Queens.Data
{
	[Serializable]
	public class WordleModeStats
	{
		public string modeKey; // Örn: "TR_5", "TR_6", "TR_7", "EN_5", "EN_6", "EN_7"
		public int played = 0;
		public int won = 0;
		public int currentStreak = 0;
		public int bestStreak = 0;
		public int[] guessDistribution = new int[6];
	}

	[Serializable]
	public class MiddleWordModeStats
	{
		public string modeKey; // Örn: "TR", "EN"
		public int played = 0;
		public int won = 0;
		public int currentStreak = 0;
		public int bestStreak = 0;
		public int[] guessDistribution = new int[10];
	}

	[Serializable]
	public class PlayerStatsData
	{
		// Genel İstatistikler
		public float totalPlayTimeSeconds = 0f;

		// Queens İstatistikleri
		public int queens6Solved = 0;
		public float queens6BestTime = 0f;
		public int queens7Solved = 0;
		public float queens7BestTime = 0f;
		public int queensOtherSolved = 0;

		// Patches İstatistikleri
		public int patches6Solved = 0;
		public float patches6BestTime = 0f;
		public int patches7Solved = 0;
		public float patches7BestTime = 0f;
		public int patchesOtherSolved = 0;

		// Sudoku İstatistikleri
		public int sudokuEasySolved = 0;
		public int sudokuMediumSolved = 0;
		public int sudokuHardSolved = 0;
		public float sudokuBestTime = 0f;

		// Flow İstatistikleri
		public int flowEasySolved = 0;
		public int flowMediumSolved = 0;
		public int flowHardSolved = 0;
		public float flowBestTime = 0f;

		// Wordle Genel İstatistikleri
		public int wordlePlayed = 0;
		public int wordleWon = 0;
		public int wordleCurrentStreak = 0;
		public int wordleBestStreak = 0;
		public int[] wordleGuessDistribution = new int[6];
		public List<string> solvedWords = new List<string>();

		// Wordle Mod Bazlı İstatistikler (TR 5/6/7, EN 5/6/7)
		public List<WordleModeStats> wordleModes = new List<WordleModeStats>();

		// Middle Word Genel ve Mod Bazlı İstatistikler
		public int middlePlayed = 0;
		public int middleWon = 0;
		public int middleCurrentStreak = 0;
		public int middleBestStreak = 0;
		public int[] middleGuessDistribution = new int[10];
		public List<MiddleWordModeStats> middleModes = new List<MiddleWordModeStats>();

		// Kelime Merdiveni İstatistikleri
		public int ladderPlayed = 0;
		public int ladderWon = 0;
		public int ladderCurrentStreak = 0;
		public int ladderBestStreak = 0;
		public int ladderTotalSteps = 0;

		// Kelime Çarkı (Word of Wonders) İstatistikleri
		public int wheelPlayed = 0;
		public int wheelWon = 0;
		public int wheelCurrentStreak = 0;
		public int wheelBestStreak = 0;
		public int wheelWordsFound = 0;
		public int wheelBonusWords = 0;
		public int wheelBestBonus = 0;
		public List<string> recentBonusWords = new List<string>();
		public List<string> recentWheelRoots = new List<string>();

		// Ayarlar
		public bool autoCrossEnabled = false;
		public bool vibrationEnabled = true;
		public bool soundEnabled = true;
		public float soundVolume = 0.75f;
		public string selectedThemeId = "espresso";
		public string selectedBackgroundId = "bg_meadow";
		public string selectedProfileBackgroundId = "";
		public string selectedQueensPaletteId = "classic";
		public string selectedPatchesPaletteId = "vivid";
		public int targetFps = 60;
		public string appLanguage = "tr";
		public bool notificationsEnabled = true;
		public bool zenModeEnabled = false;
		public List<string> seenHowToGames = new List<string>();
		public List<string> unlockedAchievements = new List<string>();
		public List<string> showcaseBadges = new List<string>();
		public string selectedFrameId = "default";
		public string selectedTitleId = "none";
		public string selectedBannerId = "default";
		public double lastBugReportUtcSeconds = 0;
		public int hourlyBugReportCount = 0;
		public double hourlyBugReportWindowStartUtc = 0;
		public int dailyBugReportCount = 0;
		public string dailyBugReportDate = "";
	}

	public readonly struct AchievementDef
	{
		public readonly string id;
		public readonly string trTitle;
		public readonly string enTitle;
		public readonly string trDesc;
		public readonly string enDesc;
		public readonly string tag;

		public AchievementDef(string id, string trTitle, string enTitle, string trDesc, string enDesc, string tag)
		{
			this.id = id;
			this.trTitle = trTitle;
			this.enTitle = enTitle;
			this.trDesc = trDesc;
			this.enDesc = enDesc;
			this.tag = tag;
		}
	}

	/// <summary>
	/// Oyuncu istatistiklerini ve ayarlarını JSON formatında diske (Application.persistentDataPath) kaydeder.
	/// </summary>
	public static class StatsSaveService
	{
		private static readonly string SavePath = Path.Combine(Application.persistentDataPath, "player_stats.json");
		private static PlayerStatsData _data;

		public static PlayerStatsData Data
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
					string json = File.ReadAllText(SavePath);
					_data = JsonUtility.FromJson<PlayerStatsData>(json);
				}
			}
			catch (Exception ex)
			{
				Debug.LogWarning($"[StatsSaveService] Kayıt okunamadı: {ex.Message}");
			}

			if (_data == null)
				_data = new PlayerStatsData();

			if (_data.wordleGuessDistribution == null || _data.wordleGuessDistribution.Length != 6)
				_data.wordleGuessDistribution = new int[6];

			if (_data.solvedWords == null)
				_data.solvedWords = new List<string>();

			if (_data.wordleModes == null)
				_data.wordleModes = new List<WordleModeStats>();

			if (_data.middleGuessDistribution == null || _data.middleGuessDistribution.Length != 10)
				_data.middleGuessDistribution = new int[10];

			if (_data.middleModes == null)
				_data.middleModes = new List<MiddleWordModeStats>();

			if (_data.recentBonusWords == null)
				_data.recentBonusWords = new List<string>();

			if (_data.recentWheelRoots == null)
				_data.recentWheelRoots = new List<string>();

			if (_data.seenHowToGames == null)
				_data.seenHowToGames = new List<string>();

			if (_data.unlockedAchievements == null)
				_data.unlockedAchievements = new List<string>();

			if (_data.showcaseBadges == null)
				_data.showcaseBadges = new List<string>();

			if (_data.targetFps != 30 && _data.targetFps != 60 && _data.targetFps != 120)
				_data.targetFps = 60;

			if (_data.appLanguage != "tr" && _data.appLanguage != "en")
				_data.appLanguage = "tr";
		}

		private static bool _isEvaluatingAchievements;

		public static readonly AchievementDef[] AllAchievements =
		{
			new AchievementDef("first_win", "İlk Adım", "First Step", "İlk bulmacanı çöz.", "Solve your first puzzle.", "1+"),
			new AchievementDef("puzzle_10", "Bulmaca Sever", "Puzzle Lover", "Toplam 10 bulmaca çöz.", "Solve 10 puzzles total.", "10"),
			new AchievementDef("puzzle_50", "Bulmaca Ustası", "Puzzle Master", "Toplam 50 bulmaca çöz.", "Solve 50 puzzles total.", "50"),
			new AchievementDef("puzzle_100", "Efsane Çözücü", "Legend Solver", "Toplam 100 bulmaca çöz.", "Solve 100 puzzles total.", "100"),
			new AchievementDef("puzzle_250", "Bulmaca Dehası", "Puzzle Myth", "Toplam 250 bulmaca çöz.", "Solve 250 puzzles total.", "250"),
			new AchievementDef("puzzle_500", "Büyük Usta", "Grandmaster", "Toplam 500 bulmaca çöz.", "Solve 500 puzzles total.", "500"),
			new AchievementDef("streak_3", "3 Günlük Seri", "3-Day Streak", "Genel günlük seride 3 güne ulaş.", "Reach a 3-day general streak.", "3G"),
			new AchievementDef("streak_7", "Haftalık Azim", "7-Day Streak", "Genel günlük seride 7 güne ulaş.", "Reach a 7-day general streak.", "7G"),
			new AchievementDef("streak_14", "2 Haftalık İstikrar", "14-Day Streak", "Genel günlük seride 14 güne ulaş.", "Reach a 14-day general streak.", "14G"),
			new AchievementDef("streak_30", "Ayın Yıldızı", "30-Day Streak", "Genel günlük seride 30 güne ulaş.", "Reach a 30-day general streak.", "30G"),
			new AchievementDef("streak_60", "Demir İrade", "60-Day Streak", "Genel günlük seride 60 güne ulaş.", "Reach a 60-day general streak.", "60G"),
			new AchievementDef("streak_100", "Yüz Günlük Efsane", "100-Day Legend", "Genel günlük seride 100 güne ulaş.", "Reach a 100-day general streak.", "100G"),
			new AchievementDef("queens_10", "Vezir Ustası", "Queen Master", "10 Queens bulmacası çöz.", "Solve 10 Queens puzzles.", "Q10"),
			new AchievementDef("queens_25", "Kraliçe Hükümdarı", "Queen Sovereign", "25 Queens bulmacası çöz.", "Solve 25 Queens puzzles.", "Q25"),
			new AchievementDef("queens_50", "Queens Efsanesi", "Queens Legend", "50 Queens bulmacası çöz.", "Solve 50 Queens puzzles.", "Q50"),
			new AchievementDef("queens_100", "Kraliyet Tacı", "Royal Crown", "100 Queens bulmacası çöz.", "Solve 100 Queens puzzles.", "Q100"),
			new AchievementDef("patches_10", "Parsel Mimarı", "Patch Architect", "10 Patches bulmacası çöz.", "Solve 10 Patches puzzles.", "P10"),
			new AchievementDef("patches_25", "Alan Ustası", "Territory Master", "25 Patches bulmacası çöz.", "Solve 25 Patches puzzles.", "P25"),
			new AchievementDef("patches_50", "Patches Efsanesi", "Patches Legend", "50 Patches bulmacası çöz.", "Solve 50 Patches puzzles.", "P50"),
			new AchievementDef("patches_100", "Parsel İmparatoru", "Patch Emperor", "100 Patches bulmacası çöz.", "Solve 100 Patches puzzles.", "P100"),
			new AchievementDef("wordle_10", "Kelime Kaşifi", "Word Explorer", "10 Wordle oyunu kazan.", "Win 10 Wordle games.", "WD10"),
			new AchievementDef("wordle_50", "Wordle Ustası", "Wordle Master", "50 Wordle oyunu kazan.", "Win 50 Wordle games.", "WD50"),
			new AchievementDef("middle_10", "Aralık Avcısı", "Range Hunter", "10 Middle Word oyunu kazan.", "Win 10 Middle Word games.", "MW10"),
			new AchievementDef("middle_25", "Sözcük Dedektifi", "Word Detective", "25 Middle Word oyunu kazan.", "Win 25 Middle Word games.", "MW25"),
			new AchievementDef("ladder_10", "Basamak Ustası", "Step Master", "10 Kelime Merdiveni kazan.", "Win 10 Word Ladder games.", "WL10"),
			new AchievementDef("ladder_25", "Merdiven Şampiyonu", "Ladder Champion", "25 Kelime Merdiveni kazan.", "Win 25 Word Ladder games.", "WL25"),
			new AchievementDef("wheel_10", "Çark Ustası", "Wheel Master", "10 Kelime Çarkı kazan.", "Win 10 Word Wheel games.", "WW10"),
			new AchievementDef("wheel_25", "Çark Efsanesi", "Wheel Legend", "25 Kelime Çarkı kazan.", "Win 25 Word Wheel games.", "WW25"),
			new AchievementDef("word_master", "Kelime Avcısı", "Word Hunter", "20 kelime oyunu kazan.", "Win 20 word games.", "W20"),
			new AchievementDef("wheel_bonus_25", "Bonus Avcısı", "Bonus Hunter", "Çarkta 25 bonus kelime bul.", "Find 25 bonus words in Wheel.", "B25"),
			new AchievementDef("wheel_bonus_100", "Kelime Hazinesi", "Lexicon Master", "Çarkta 100 bonus kelime bul.", "Find 100 bonus words in Wheel.", "B100"),
			new AchievementDef("sudoku_10", "Sayı Ustası", "Number Master", "10 Sudoku bulmacası çöz.", "Solve 10 Sudoku puzzles.", "S10"),
			new AchievementDef("sudoku_50", "Sudoku Efsanesi", "Sudoku Legend", "50 Sudoku bulmacası çöz.", "Solve 50 Sudoku puzzles.", "S50"),
			new AchievementDef("flow_10", "Akış Ustası", "Flow Master", "10 Flow bulmacası çöz.", "Solve 10 Flow puzzles.", "F10"),
			new AchievementDef("flow_50", "Akış Efsanesi", "Flow Legend", "50 Flow bulmacası çöz.", "Solve 50 Flow puzzles.", "F50"),
			new AchievementDef("all_rounder", "Çok Yönlü", "All-Rounder", "Tüm 8 oyunun her birinde kazan.", "Win at least once in all 8 games.", "ALL")
		};

		public static int GetTotalWins()
		{
			var d = Data;
			return d.queens6Solved + d.queens7Solved + d.queensOtherSolved +
				   d.patches6Solved + d.patches7Solved + d.patchesOtherSolved +
				   d.sudokuEasySolved + d.sudokuMediumSolved + d.sudokuHardSolved +
				   d.flowEasySolved + d.flowMediumSolved + d.flowHardSolved +
				   d.wordleWon + d.middleWon + d.ladderWon + d.wheelWon;
		}

		public static void RecordSudokuWin(int difficulty, float seconds)
		{
			var d = Data;
			if (difficulty == 0) d.sudokuEasySolved++;
			else if (difficulty == 2) d.sudokuHardSolved++;
			else d.sudokuMediumSolved++;
			if (seconds > 0f && (d.sudokuBestTime <= 0f || seconds < d.sudokuBestTime))
				d.sudokuBestTime = seconds;
			Save();
			OnProfileSyncNeeded?.Invoke();
		}

		public static void RecordFlowWin(int difficulty, float seconds)
		{
			var d = Data;
			if (difficulty == 0) d.flowEasySolved++;
			else if (difficulty == 2) d.flowHardSolved++;
			else d.flowMediumSolved++;
			if (seconds > 0f && (d.flowBestTime <= 0f || seconds < d.flowBestTime))
				d.flowBestTime = seconds;
			Save();
			OnProfileSyncNeeded?.Invoke();
		}

		public static event Action<List<string>> OnAchievementsUnlocked;
		public static event Action OnProfileSyncNeeded;

		public readonly struct CosmeticDef
		{
			public readonly string id;
			public readonly string trName;
			public readonly string enName;
			public readonly string trReq;
			public readonly string enReq;
			public readonly Color color;

			public CosmeticDef(string id, string trName, string enName, string trReq, string enReq, Color color)
			{
				this.id = id;
				this.trName = trName;
				this.enName = enName;
				this.trReq = trReq;
				this.enReq = enReq;
				this.color = color;
			}
		}

		public static readonly CosmeticDef[] AllFrames =
		{
			new CosmeticDef("default", "Klasik", "Classic", "Varsayılan", "Default", new Color(0.45f, 0.58f, 0.85f, 0.85f)),
			new CosmeticDef("bronze", "Bronz Çerçeve", "Bronze Frame", "10 bulmaca çöz", "Solve 10 puzzles", new Color(0.82f, 0.52f, 0.28f, 1f)),
			new CosmeticDef("emerald", "Zümrüt Çerçeve", "Emerald Frame", "Tüm 6 oyunda kazan", "Win all 6 games", new Color(0.24f, 0.84f, 0.54f, 1f)),
			new CosmeticDef("silver", "Gümüş Çerçeve", "Silver Frame", "50 bulmaca çöz", "Solve 50 puzzles", new Color(0.82f, 0.88f, 0.96f, 1f)),
			new CosmeticDef("violet", "Mor Yıldız", "Violet Star", "30 günlük seri", "30-day streak", new Color(0.76f, 0.44f, 0.98f, 1f)),
			new CosmeticDef("gold", "Altın Taç", "Golden Crown", "100 bulmaca çöz", "Solve 100 puzzles", new Color(1.00f, 0.80f, 0.24f, 1f))
		};

		public static readonly CosmeticDef[] AllTitles =
		{
			new CosmeticDef("none", "Unvan Yok", "No Title", "Varsayılan", "Default", new Color(0.65f, 0.70f, 0.80f, 1f)),
			new CosmeticDef("solver", "Bulmaca Sever", "Puzzle Solver", "10 bulmaca çöz", "Solve 10 puzzles", new Color(0.45f, 0.82f, 0.98f, 1f)),
			new CosmeticDef("streak", "İstikrarlı", "Streak Keeper", "7 günlük seri", "7-day streak", new Color(0.98f, 0.56f, 0.24f, 1f)),
			new CosmeticDef("queen", "Vezir Ustası", "Queen Master", "25 Queens çöz", "Solve 25 Queens", new Color(0.98f, 0.78f, 0.26f, 1f)),
			new CosmeticDef("wordsmith", "Kelime Büyücüsü", "Wordsmith", "20 kelime oyunu kazan", "Win 20 word games", new Color(0.38f, 0.86f, 0.54f, 1f)),
			new CosmeticDef("legend", "Efsane", "Legend", "100 bulmaca çöz", "Solve 100 puzzles", new Color(1.00f, 0.84f, 0.28f, 1f)),
			new CosmeticDef("architect", "Mimar", "Architect", "25 Patches çöz", "Solve 25 Patches", new Color(0.28f, 0.82f, 0.72f, 1f)),
			new CosmeticDef("detective", "Dedektif", "Detective", "25 Middle Word kazan", "Win 25 Middle Word", new Color(0.38f, 0.72f, 0.98f, 1f)),
			new CosmeticDef("climber", "Tırmanıcı", "Climber", "25 Merdiven kazan", "Win 25 Word Ladder", new Color(0.56f, 0.86f, 0.38f, 1f)),
			new CosmeticDef("spinner", "Çark Ustası", "Wheel Master", "25 Kelime Çarkı kazan", "Win 25 Word Wheel", new Color(0.38f, 0.86f, 0.94f, 1f)),
			new CosmeticDef("scholar", "Kelime Bilgini", "Word Scholar", "100 bonus kelime bul", "Find 100 bonus words", new Color(0.96f, 0.62f, 0.84f, 1f)),
			new CosmeticDef("grandmaster", "Büyük Usta", "Grandmaster", "500 bulmaca çöz", "Solve 500 puzzles", new Color(1.00f, 0.56f, 0.92f, 1f))
		};

		public readonly struct BannerDef
		{
			public readonly string id;
			public readonly string trName;
			public readonly string enName;
			public readonly string trReq;
			public readonly string enReq;
			public readonly Color bgColor;
			public readonly Color borderColor;

			public BannerDef(string id, string trName, string enName, string trReq, string enReq, Color bgColor, Color borderColor)
			{
				this.id = id;
				this.trName = trName;
				this.enName = enName;
				this.trReq = trReq;
				this.enReq = enReq;
				this.bgColor = bgColor;
				this.borderColor = borderColor;
			}
		}

		public static readonly BannerDef[] AllBanners =
		{
			new BannerDef("default", "Klasik Satır", "Classic Row", "Varsayılan", "Default", new Color(0.14f, 0.16f, 0.28f, 0.95f), new Color(0.42f, 0.54f, 0.82f, 0.90f)),
			new BannerDef("aurora", "Kuzey Işıkları", "Aurora", "İlk bulmacanı çöz", "Solve 1st puzzle", new Color(0.08f, 0.26f, 0.28f, 0.96f), new Color(0.24f, 0.86f, 0.78f, 1f)),
			new BannerDef("crimson", "Yakut Alevi", "Crimson Flame", "10 bulmaca çöz", "Solve 10 puzzles", new Color(0.28f, 0.10f, 0.15f, 0.96f), new Color(0.95f, 0.40f, 0.36f, 1f)),
			new BannerDef("royal", "Kraliyet Moru", "Royal Violet", "3 günlük seri", "3-day streak", new Color(0.18f, 0.11f, 0.32f, 0.96f), new Color(0.76f, 0.46f, 0.98f, 1f)),
			new BannerDef("sunset", "Altın Gün Batımı", "Golden Sunset", "10 Queens çöz", "Solve 10 Queens", new Color(0.28f, 0.18f, 0.09f, 0.96f), new Color(0.98f, 0.64f, 0.24f, 1f)),
			new BannerDef("cosmic", "Kozmik Altın", "Cosmic Gold", "50 bulmaca çöz", "Solve 50 puzzles", new Color(0.10f, 0.10f, 0.16f, 0.98f), new Color(1.00f, 0.82f, 0.26f, 1f)),
			new BannerDef("sakura", "Kiraz Çiçeği", "Sakura", "7 günlük seri", "7-day streak", new Color(0.26f, 0.11f, 0.22f, 0.96f), new Color(0.98f, 0.58f, 0.78f, 1f)),
			new BannerDef("glacier", "Buzul", "Glacier", "25 Patches çöz", "Solve 25 Patches", new Color(0.08f, 0.20f, 0.30f, 0.96f), new Color(0.46f, 0.86f, 1.00f, 1f)),
			new BannerDef("emerald_grid", "Zümrüt Matris", "Emerald Matrix", "Tüm 6 oyunda kazan", "Win all 6 games", new Color(0.06f, 0.22f, 0.15f, 0.96f), new Color(0.26f, 0.90f, 0.56f, 1f)),
			new BannerDef("neon_pulse", "Gece Nabzı", "Night Pulse", "50 Wordle kazan", "Win 50 Wordle", new Color(0.08f, 0.09f, 0.22f, 0.98f), new Color(0.24f, 0.92f, 0.96f, 1f)),
			new BannerDef("obsidian", "Obsidyen", "Obsidian", "250 bulmaca çöz", "Solve 250 puzzles", new Color(0.11f, 0.12f, 0.15f, 0.98f), new Color(0.78f, 0.82f, 0.90f, 1f)),
			new BannerDef("astral", "Yıldız Tacı", "Astral Crown", "500 bulmaca çöz", "Solve 500 puzzles", new Color(0.13f, 0.08f, 0.26f, 0.98f), new Color(1.00f, 0.84f, 0.32f, 1f)),
			new BannerDef("volcano", "Volkanik Lav", "Volcanic Lava", "25 Queens çöz", "Solve 25 Queens", new Color(0.18f, 0.06f, 0.05f, 0.98f), new Color(1.00f, 0.44f, 0.18f, 1f)),
			new BannerDef("cyber_wave", "Siber Dalga", "Cyber Wave", "10 Wordle kazan", "Win 10 Wordle", new Color(0.14f, 0.06f, 0.24f, 0.98f), new Color(0.94f, 0.32f, 0.92f, 1f)),
			new BannerDef("forest_mist", "Orman Sisi", "Forest Mist", "10 Patches çöz", "Solve 10 Patches", new Color(0.06f, 0.15f, 0.13f, 0.98f), new Color(0.54f, 0.88f, 0.68f, 1f)),
			new BannerDef("lightning", "Fırtına Şimşeği", "Storm Bolt", "14 günlük seri", "14-day streak", new Color(0.07f, 0.10f, 0.22f, 0.98f), new Color(0.46f, 0.82f, 1.00f, 1f)),
			new BannerDef("phoenix", "Anka Kanadı", "Phoenix Wing", "30 günlük seri", "30-day streak", new Color(0.24f, 0.08f, 0.08f, 0.98f), new Color(1.00f, 0.72f, 0.26f, 1f)),
			new BannerDef("diamond", "Elmas Kesim", "Diamond Cut", "50 Queens çöz", "Solve 50 Queens", new Color(0.08f, 0.16f, 0.28f, 0.98f), new Color(0.68f, 0.94f, 1.00f, 1f))
		};

		public static bool IsBannerUnlocked(string bannerId)
		{
			var u = Data.unlockedAchievements;
			switch (bannerId)
			{
				case "default": return true;
				case "aurora": return u != null && u.Contains("first_win");
				case "crimson": return u != null && u.Contains("puzzle_10");
				case "royal": return u != null && u.Contains("streak_3");
				case "sunset": return u != null && u.Contains("queens_10");
				case "cosmic": return u != null && u.Contains("puzzle_50");
				case "sakura": return u != null && u.Contains("streak_7");
				case "glacier": return u != null && u.Contains("patches_25");
				case "emerald_grid": return u != null && u.Contains("all_rounder");
				case "neon_pulse": return u != null && u.Contains("wordle_50");
				case "obsidian": return u != null && u.Contains("puzzle_250");
				case "astral": return u != null && u.Contains("puzzle_500");
				case "volcano": return u != null && u.Contains("queens_25");
				case "cyber_wave": return u != null && u.Contains("wordle_10");
				case "forest_mist": return u != null && u.Contains("patches_10");
				case "lightning": return u != null && u.Contains("streak_14");
				case "phoenix": return u != null && u.Contains("streak_30");
				case "diamond": return u != null && u.Contains("queens_50");
				default: return false;
			}
		}

		public static bool TryGetBannerColors(string bannerId, out Color bg, out Color border)
		{
			if (!string.IsNullOrEmpty(bannerId) && bannerId != "default")
			{
				for (int i = 0; i < AllBanners.Length; i++)
				{
					if (AllBanners[i].id == bannerId)
					{
						bg = AllBanners[i].bgColor;
						border = AllBanners[i].borderColor;
						return true;
					}
				}
			}
			bg = default;
			border = default;
			return false;
		}

		public static bool IsFrameUnlocked(string frameId)
		{
			var u = Data.unlockedAchievements;
			switch (frameId)
			{
				case "default": return true;
				case "bronze": return u != null && u.Contains("puzzle_10");
				case "emerald": return u != null && u.Contains("all_rounder");
				case "silver": return u != null && u.Contains("puzzle_50");
				case "violet": return u != null && u.Contains("streak_30");
				case "gold": return u != null && u.Contains("puzzle_100");
				default: return false;
			}
		}

		public static bool IsTitleUnlocked(string titleId)
		{
			var u = Data.unlockedAchievements;
			switch (titleId)
			{
				case "none": return true;
				case "solver": return u != null && u.Contains("puzzle_10");
				case "streak": return u != null && u.Contains("streak_7");
				case "queen": return u != null && u.Contains("queens_25");
				case "wordsmith": return u != null && u.Contains("word_master");
				case "legend": return u != null && u.Contains("puzzle_100");
				case "architect": return u != null && u.Contains("patches_25");
				case "detective": return u != null && u.Contains("middle_25");
				case "climber": return u != null && u.Contains("ladder_25");
				case "spinner": return u != null && u.Contains("wheel_25");
				case "scholar": return u != null && u.Contains("wheel_bonus_100");
				case "grandmaster": return u != null && u.Contains("puzzle_500");
				default: return false;
			}
		}

		public static Color GetFrameColor(string frameId)
		{
			for (int i = 0; i < AllFrames.Length; i++)
				if (AllFrames[i].id == frameId) return AllFrames[i].color;
			return AllFrames[0].color;
		}

		public static string GetTitleDisplay(string titleId, bool isTurkish)
		{
			if (string.IsNullOrEmpty(titleId) || titleId == "none") return string.Empty;
			for (int i = 0; i < AllTitles.Length; i++)
				if (AllTitles[i].id == titleId) return isTurkish ? AllTitles[i].trName : AllTitles[i].enName;
			return string.Empty;
		}

		public static void UnlockAllCosmeticsForTesting()
		{
			var d = Data;
			if (d.unlockedAchievements == null) d.unlockedAchievements = new List<string>();
			foreach (var ach in AllAchievements)
			{
				if (!d.unlockedAchievements.Contains(ach.id))
					d.unlockedAchievements.Add(ach.id);
			}
			Save();
		}

		public static void EvaluateAchievements()
		{
			if (_isEvaluatingAchievements) return;
			_isEvaluatingAchievements = true;
			try
			{
				var d = Data;
				if (d.unlockedAchievements == null) d.unlockedAchievements = new List<string>();
				if (d.showcaseBadges == null) d.showcaseBadges = new List<string>();

				int totalWins = GetTotalWins();
				int bestGenStreak = DailySaveService.GetBestGeneralDailyStreak();
				int queensWins = d.queens6Solved + d.queens7Solved + d.queensOtherSolved;
				int patchesWins = d.patches6Solved + d.patches7Solved + d.patchesOtherSolved;
				int sudokuWins = d.sudokuEasySolved + d.sudokuMediumSolved + d.sudokuHardSolved;
				int flowWins = d.flowEasySolved + d.flowMediumSolved + d.flowHardSolved;
				int wordWins = d.wordleWon + d.middleWon + d.ladderWon + d.wheelWon;
				bool allEight = queensWins > 0 && patchesWins > 0 && sudokuWins > 0 && flowWins > 0 &&
				                d.wordleWon > 0 && d.middleWon > 0 && d.ladderWon > 0 && d.wheelWon > 0;

				List<string> newlyUnlocked = null;
				void Check(string id, bool cond)
				{
					if (cond && !d.unlockedAchievements.Contains(id))
					{
						d.unlockedAchievements.Add(id);
						if (newlyUnlocked == null) newlyUnlocked = new List<string>();
						newlyUnlocked.Add(id);
						if (d.showcaseBadges.Count < 3 && !d.showcaseBadges.Contains(id))
							d.showcaseBadges.Add(id);
					}
				}

				Check("first_win", totalWins >= 1);
				Check("puzzle_10", totalWins >= 10);
				Check("puzzle_50", totalWins >= 50);
				Check("puzzle_100", totalWins >= 100);
				Check("puzzle_250", totalWins >= 250);
				Check("puzzle_500", totalWins >= 500);
				Check("streak_3", bestGenStreak >= 3);
				Check("streak_7", bestGenStreak >= 7);
				Check("streak_14", bestGenStreak >= 14);
				Check("streak_30", bestGenStreak >= 30);
				Check("streak_60", bestGenStreak >= 60);
				Check("streak_100", bestGenStreak >= 100);
				Check("queens_10", queensWins >= 10);
				Check("queens_25", queensWins >= 25);
				Check("queens_50", queensWins >= 50);
				Check("queens_100", queensWins >= 100);
				Check("patches_10", patchesWins >= 10);
				Check("patches_25", patchesWins >= 25);
				Check("patches_50", patchesWins >= 50);
				Check("patches_100", patchesWins >= 100);
				Check("wordle_10", d.wordleWon >= 10);
				Check("wordle_50", d.wordleWon >= 50);
				Check("middle_10", d.middleWon >= 10);
				Check("middle_25", d.middleWon >= 25);
				Check("ladder_10", d.ladderWon >= 10);
				Check("ladder_25", d.ladderWon >= 25);
				Check("wheel_10", d.wheelWon >= 10);
				Check("wheel_25", d.wheelWon >= 25);
				Check("word_master", wordWins >= 20);
				Check("wheel_bonus_25", d.wheelBonusWords >= 25);
				Check("wheel_bonus_100", d.wheelBonusWords >= 100);
				Check("sudoku_10", sudokuWins >= 10);
				Check("sudoku_50", sudokuWins >= 50);
				Check("flow_10", flowWins >= 10);
				Check("flow_50", flowWins >= 50);
				Check("all_rounder", allEight);

				if (newlyUnlocked != null && newlyUnlocked.Count > 0)
				{
					OnAchievementsUnlocked?.Invoke(newlyUnlocked);
					OnProfileSyncNeeded?.Invoke();
				}
			}
			finally
			{
				_isEvaluatingAchievements = false;
			}
		}

		public static bool ToggleShowcaseBadge(string badgeId)
		{
			var d = Data;
			if (d.unlockedAchievements == null || !d.unlockedAchievements.Contains(badgeId)) return false;
			if (d.showcaseBadges == null) d.showcaseBadges = new List<string>();

			if (d.showcaseBadges.Contains(badgeId))
			{
				d.showcaseBadges.Remove(badgeId);
				Save();
				return true;
			}
			if (d.showcaseBadges.Count >= 3) return false;
			d.showcaseBadges.Add(badgeId);
			Save();
			return true;
		}

		public static string GetBadgeDisplayTitle(string badgeId, bool isTurkish)
		{
			for (int i = 0; i < AllAchievements.Length; i++)
			{
				if (AllAchievements[i].id == badgeId)
					return isTurkish ? AllAchievements[i].trTitle : AllAchievements[i].enTitle;
			}
			return badgeId;
		}

		public static void Save()
		{
			EvaluateAchievements();
			try
			{
				string json = JsonUtility.ToJson(Data, true);
				File.WriteAllText(SavePath, json);
			}
			catch (Exception ex)
			{
				Debug.LogWarning($"[StatsSaveService] Kayıt yazılamadı: {ex.Message}");
			}
		}

		public static WordleModeStats GetOrCreateWordleMode(string modeKey)
		{
			for (int i = 0; i < Data.wordleModes.Count; i++)
			{
				if (Data.wordleModes[i].modeKey == modeKey)
				{
					if (Data.wordleModes[i].guessDistribution == null || Data.wordleModes[i].guessDistribution.Length != 6)
						Data.wordleModes[i].guessDistribution = new int[6];
					return Data.wordleModes[i];
				}
			}

			var created = new WordleModeStats { modeKey = modeKey };
			Data.wordleModes.Add(created);
			return created;
		}

		public static void AddPlayTime(float seconds)
		{
			if (seconds <= 0f) return;
			Data.totalPlayTimeSeconds += seconds;
		}

		public static void RecordQueensWin(int boardSize, float clearSeconds)
		{
			if (boardSize == 6)
			{
				Data.queens6Solved++;
				if (Data.queens6BestTime <= 0f || clearSeconds < Data.queens6BestTime)
					Data.queens6BestTime = clearSeconds;
			}
			else if (boardSize == 7)
			{
				Data.queens7Solved++;
				if (Data.queens7BestTime <= 0f || clearSeconds < Data.queens7BestTime)
					Data.queens7BestTime = clearSeconds;
			}
			else
			{
				Data.queensOtherSolved++;
			}
			Save();
			OnProfileSyncNeeded?.Invoke();
		}

		public static void RecordPatchesWin(int boardSize, float clearSeconds)
		{
			if (boardSize == 6)
			{
				Data.patches6Solved++;
				if (Data.patches6BestTime <= 0f || clearSeconds < Data.patches6BestTime)
					Data.patches6BestTime = clearSeconds;
			}
			else if (boardSize == 7)
			{
				Data.patches7Solved++;
				if (Data.patches7BestTime <= 0f || clearSeconds < Data.patches7BestTime)
					Data.patches7BestTime = clearSeconds;
			}
			else
			{
				Data.patchesOtherSolved++;
			}
			Save();
			OnProfileSyncNeeded?.Invoke();
		}

		public static void RecordWordleWin(int attemptNumber, string word, string langTag, int wordLength)
		{
			int idx = Mathf.Clamp(attemptNumber - 1, 0, 5);

			// Genel Wordle güncelle
			Data.wordlePlayed++;
			Data.wordleWon++;
			Data.wordleCurrentStreak++;
			if (Data.wordleCurrentStreak > Data.wordleBestStreak)
				Data.wordleBestStreak = Data.wordleCurrentStreak;
			Data.wordleGuessDistribution[idx]++;

			// Mod bazlı güncelle (ör. TR_5, EN_6)
			WordleModeStats mode = GetOrCreateWordleMode($"{langTag}_{wordLength}");
			mode.played++;
			mode.won++;
			mode.currentStreak++;
			if (mode.currentStreak > mode.bestStreak)
				mode.bestStreak = mode.currentStreak;
			mode.guessDistribution[idx]++;

			if (!string.IsNullOrEmpty(word))
			{
				string entry = $"{word} ({langTag} {wordLength}H, {attemptNumber}/6)";
				Data.solvedWords.Insert(0, entry);
				if (Data.solvedWords.Count > 30)
					Data.solvedWords.RemoveAt(Data.solvedWords.Count - 1);
			}

			Save();
			OnProfileSyncNeeded?.Invoke();
		}

		public static void RecordWordleLoss(string langTag, int wordLength)
		{
			Data.wordlePlayed++;
			Data.wordleCurrentStreak = 0;

			WordleModeStats mode = GetOrCreateWordleMode($"{langTag}_{wordLength}");
			mode.played++;
			mode.currentStreak = 0;

			Save();
		}

		public static MiddleWordModeStats GetOrCreateMiddleWordMode(string modeKey)
		{
			for (int i = 0; i < Data.middleModes.Count; i++)
			{
				if (Data.middleModes[i].modeKey == modeKey)
				{
					if (Data.middleModes[i].guessDistribution == null || Data.middleModes[i].guessDistribution.Length != 10)
						Data.middleModes[i].guessDistribution = new int[10];
					return Data.middleModes[i];
				}
			}

			var created = new MiddleWordModeStats { modeKey = modeKey };
			Data.middleModes.Add(created);
			return created;
		}

		public static void RecordMiddleWordWin(int attemptNumber, string word, string langTag)
		{
			int idx = Mathf.Clamp(attemptNumber - 1, 0, 9);

			Data.middlePlayed++;
			Data.middleWon++;
			Data.middleCurrentStreak++;
			if (Data.middleCurrentStreak > Data.middleBestStreak)
				Data.middleBestStreak = Data.middleCurrentStreak;
			Data.middleGuessDistribution[idx]++;

			MiddleWordModeStats mode = GetOrCreateMiddleWordMode(langTag);
			mode.played++;
			mode.won++;
			mode.currentStreak++;
			if (mode.currentStreak > mode.bestStreak)
				mode.bestStreak = mode.currentStreak;
			mode.guessDistribution[idx]++;

			if (!string.IsNullOrEmpty(word))
			{
				string entry = $"{word} (Middle {langTag}, {attemptNumber}/10)";
				Data.solvedWords.Insert(0, entry);
				if (Data.solvedWords.Count > 30)
					Data.solvedWords.RemoveAt(Data.solvedWords.Count - 1);
			}

			Save();
			OnProfileSyncNeeded?.Invoke();
		}

		public static void RecordMiddleWordLoss(string langTag)
		{
			Data.middlePlayed++;
			Data.middleCurrentStreak = 0;

			MiddleWordModeStats mode = GetOrCreateMiddleWordMode(langTag);
			mode.played++;
			mode.currentStreak = 0;

			Save();
		}

		public static void RecordWordWheelWordFound()
		{
			Data.wheelWordsFound++;
			Save();
		}

		public static void RecordWordWheelBonusWord(string word, string langTag)
		{
			Data.wheelBonusWords++;
			if (!string.IsNullOrEmpty(word))
			{
				if (Data.recentBonusWords == null)
					Data.recentBonusWords = new List<string>();
				string entry = $"{word} ({langTag})";
				Data.recentBonusWords.Remove(entry);
				Data.recentBonusWords.Insert(0, entry);
				if (Data.recentBonusWords.Count > 24)
					Data.recentBonusWords.RemoveAt(Data.recentBonusWords.Count - 1);
			}
			Save();
		}

		public static void RecordWordWheelWin(string rootWord, string langTag, int bonusCount)
		{
			Data.wheelPlayed++;
			Data.wheelWon++;
			Data.wheelCurrentStreak++;
			if (Data.wheelCurrentStreak > Data.wheelBestStreak)
				Data.wheelBestStreak = Data.wheelCurrentStreak;
			if (bonusCount > Data.wheelBestBonus)
				Data.wheelBestBonus = bonusCount;

			if (!string.IsNullOrEmpty(rootWord))
			{
				string entry = $"{rootWord} (Çark {langTag})";
				Data.solvedWords.Insert(0, entry);
				if (Data.solvedWords.Count > 30)
					Data.solvedWords.RemoveAt(Data.solvedWords.Count - 1);
			}

			Save();
			OnProfileSyncNeeded?.Invoke();
		}

		public static void RecordWheelRootUsed(string rootWord)
		{
			if (string.IsNullOrEmpty(rootWord)) return;
			if (Data.recentWheelRoots == null)
				Data.recentWheelRoots = new List<string>();
			Data.recentWheelRoots.Remove(rootWord);
			Data.recentWheelRoots.Insert(0, rootWord);
			if (Data.recentWheelRoots.Count > 50)
				Data.recentWheelRoots.RemoveAt(Data.recentWheelRoots.Count - 1);
			Save();
		}

		public static void RecordWordWheelLoss()
		{
			Data.wheelPlayed++;
			Data.wheelCurrentStreak = 0;
			Save();
		}

		public static void RecordWordLadderWin(int steps, string targetWord, string langTag)
		{
			Data.ladderPlayed++;
			Data.ladderWon++;
			Data.ladderCurrentStreak++;
			if (Data.ladderCurrentStreak > Data.ladderBestStreak)
				Data.ladderBestStreak = Data.ladderCurrentStreak;
			Data.ladderTotalSteps += Mathf.Max(1, steps);

			if (!string.IsNullOrEmpty(targetWord))
			{
				string entry = $"{targetWord} (Merdiven {langTag}, {steps} adım)";
				Data.solvedWords.Insert(0, entry);
				if (Data.solvedWords.Count > 30)
					Data.solvedWords.RemoveAt(Data.solvedWords.Count - 1);
			}

			Save();
			OnProfileSyncNeeded?.Invoke();
		}

		public static void RecordWordLadderLoss()
		{
			Data.ladderPlayed++;
			Data.ladderCurrentStreak = 0;
			Save();
		}

		public static void ResetAll()
		{
			PlayerStatsData old = Data;
			_data = new PlayerStatsData
			{
				autoCrossEnabled = old.autoCrossEnabled,
				soundEnabled = old.soundEnabled,
				soundVolume = old.soundVolume,
				vibrationEnabled = old.vibrationEnabled,
				selectedThemeId = old.selectedThemeId,
				selectedBackgroundId = old.selectedBackgroundId,
				selectedQueensPaletteId = old.selectedQueensPaletteId,
				selectedPatchesPaletteId = old.selectedPatchesPaletteId,
				targetFps = old.targetFps,
				appLanguage = old.appLanguage,
				notificationsEnabled = old.notificationsEnabled,
				zenModeEnabled = old.zenModeEnabled,
				seenHowToGames = old.seenHowToGames != null ? new List<string>(old.seenHowToGames) : new List<string>()
			};
			Save();
		}

		public static bool HasSeenHowTo(string gameKey)
		{
			return !string.IsNullOrEmpty(gameKey) && Data.seenHowToGames != null && Data.seenHowToGames.Contains(gameKey);
		}

		public static void MarkHowToSeen(string gameKey)
		{
			if (string.IsNullOrEmpty(gameKey)) return;
			if (Data.seenHowToGames == null) Data.seenHowToGames = new List<string>();
			if (!Data.seenHowToGames.Contains(gameKey))
			{
				Data.seenHowToGames.Add(gameKey);
				Save();
			}
		}

		public static string FormatDuration(float totalSeconds)
		{
			if (totalSeconds <= 0f) return "-";
			int mins = Mathf.FloorToInt(totalSeconds / 60f);
			int secs = Mathf.FloorToInt(totalSeconds % 60f);
			if (mins >= 60)
			{
				int hours = mins / 60;
				mins %= 60;
				bool tr = Data.appLanguage != "en";
				return tr ? $"{hours}sa {mins:00}dk {secs:00}sn" : $"{hours}h {mins:00}m {secs:00}s";
			}
			return $"{mins:00}:{secs:00}";
		}
	}
}
