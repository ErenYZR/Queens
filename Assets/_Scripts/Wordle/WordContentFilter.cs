using System;
using System.Collections.Generic;

namespace Queens.Wordle.Model
{
	/// <summary>
	/// Bulmacalarda hedef kelime, sınır kelime veya ipucu olarak çıkabilecek
	/// hakaret, küfür ve cinsel içerikli uygunsuz kelimeleri filtreler.
	/// </summary>
	public static class WordContentFilter
	{
		private static readonly HashSet<string> BlockedTurkishExact = new HashSet<string>(StringComparer.Ordinal)
		{
			"AM", "AMCIK", "AMINA", "AMINI", "AMLI", "APTAL", "AHMAK", "ALÇAK",
			"BOK", "BOKU", "BOKLU", "BOKTAN",
			"DANGALAK", "DENYO", "DÖL", "DÖLÜ", "DÜMBÜK",
			"ENAYİ", "EROJEN", "EROTİK",
			"FAHİŞE", "FETİŞ",
			"GAVAT", "GERİZEKALI", "GÖT", "GÖTÜ", "GÖTÜM", "GÖTÜN",
			"HÖDÜK",
			"İBNE", "İBNECE", "İĞRENÇ", "İT",
			"KAHPE", "KALTAK", "KALTK", "KERHANE", "KEZBAN", "KLİTORİS", "KRO",
			"LAVUK",
			"MÜPTEZEL", "MASTÜRBASYON", "MEME", "MEMESİ",
			"NAMUSSUZ",
			"ORGAZM", "ORGİ", "OROSPU",
			"PENİS", "PEZEVENK", "PİÇ", "PİÇİ", "PİÇLİK", "PORNO", "PUŞT",
			"SALAK", "SEKS", "SEKSİ", "SIÇMAK", "SIÇTI", "SİK", "SİKİK", "SİKİŞ", "SİKTİR", "SÜRTÜK",
			"ŞEREFSİZ",
			"TAŞAK", "TAŞŞAK", "TECAVÜZ",
			"VAJİNA", "VULVA",
			"YARAK", "YARRAK", "YAVŞAK",
			"ZİNA", "ZÜPPE"
		};

		private static readonly string[] BlockedTurkishRoots =
		{
			"AMCIK", "APTAL", "AHMAK", "BOKTAN", "DANGALAK", "ENAYİ", "FAHİŞE",
			"GAVAT", "GERİZEKAL", "GÖTÜN", "İBNE", "KAHPE", "KALTAK", "KERHANE",
			"KLİTORİS", "MASTÜRBASYON", "NAMUSSUZ", "ORGAZM", "OROSPU", "PENİS",
			"PEZEVENK", "PİÇ", "PORNO", "PUŞT", "SALAK", "SEKS", "SİKİ", "SİKTİR",
			"SÜRTÜK", "ŞEREFSİZ", "TAŞAK", "TAŞŞAK", "TECAVÜZ", "VAJİNA",
			"YARAK", "YARRAK", "YAVŞAK"
		};

		private static readonly HashSet<string> BlockedEnglishExact = new HashSet<string>(StringComparer.Ordinal)
		{
			"ANAL", "ANUS", "ARSE", "ASS", "ASSHOLE", "ASSES",
			"BASTARD", "BITCH", "BITCHES", "BLOWJOB", "BONER", "BOOB", "BOOBS", "BREAST", "BREASTS", "BUTT",
			"CLIT", "CLITORIS", "COCK", "COCKS", "COON", "CRAP", "CUM", "CUNT", "CUNTS",
			"DAMN", "DICK", "DICKS", "DILDO", "DUMB", "DUMBASS", "DYKE",
			"EROTIC", "ERECTION",
			"FAG", "FAGGOT", "FETISH", "FUCK", "FUCKED", "FUCKER", "FUCKING", "FUCKS",
			"HOE", "HOES", "HORNY",
			"IDIOT", "IDIOTS", "INCEST",
			"JERK", "JIZZ",
			"KIKE",
			"LOSER", "LUST",
			"MORON", "MOTHERFUCKER",
			"NAKED", "NIGGA", "NIGGER", "NUDE", "NUDES", "NUTSACK",
			"ORGASM", "ORGY",
			"PENIS", "PISS", "POOP", "PORN", "PORNO", "PRICK", "PUSSY",
			"RAPE", "RAPIST", "RECTUM", "RETARD", "RETARDED",
			"SCROTUM", "SEMEN", "SEX", "SEXY", "SHIT", "SHITS", "SHITTY", "SKANK", "SLUT", "SLUTS", "SPERM", "STUPID", "SUCKER",
			"TESTICLE", "TIT", "TITS", "TITTY", "TURD", "TWAT",
			"VAGINA", "VULVA",
			"WANK", "WANKER", "WHORE", "WHORES"
		};

		private static readonly string[] BlockedEnglishRoots =
		{
			"ASSHOLE", "BASTARD", "BITCH", "BLOWJOB", "COCK", "CUNT", "DICK",
			"DILDO", "FAGGOT", "FUCK", "IDIOT", "MORON", "NIGGA", "NIGGER",
			"ORGASM", "PENIS", "PORN", "PUSSY", "RAPIST", "RETARD", "SHIT",
			"SLUT", "VAGINA", "WANK", "WHORE"
		};

		public static bool IsAppropriateForPuzzle(string word, WordleLanguage language)
		{
			if (string.IsNullOrWhiteSpace(word)) return false;
			string norm = WordleCulture.ToUpper(word, language);

			if (language == WordleLanguage.TR)
			{
				if (BlockedTurkishExact.Contains(norm)) return false;
				for (int i = 0; i < BlockedTurkishRoots.Length; i++)
				{
					if (norm.StartsWith(BlockedTurkishRoots[i], StringComparison.Ordinal))
						return false;
				}
				return true;
			}
			else
			{
				if (BlockedEnglishExact.Contains(norm)) return false;
				for (int i = 0; i < BlockedEnglishRoots.Length; i++)
				{
					if (norm.StartsWith(BlockedEnglishRoots[i], StringComparison.Ordinal))
						return false;
				}
				return true;
			}
		}
	}
}
