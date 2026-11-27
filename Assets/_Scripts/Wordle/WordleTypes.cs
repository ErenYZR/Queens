using System.Globalization;

namespace Queens.Wordle.Model
{
	public enum WordleLanguage
	{
		TR,
		EN
	}

	public enum LetterStatus
	{
		None = 0,
		Absent = 1,   // Gri: Kelimede yok
		Present = 2,  // Sarı: Kelimede var ama yeri yanlış
		Correct = 3   // Yeşil: Yeri de harfi de doğru
	}

	public static class WordleCulture
	{
		public static readonly CultureInfo Turkish = new CultureInfo("tr-TR");
		public static readonly CultureInfo English = new CultureInfo("en-US");

		public static CultureInfo GetCulture(WordleLanguage language)
		{
			return language == WordleLanguage.TR ? Turkish : English;
		}

		public static string ToUpper(string input, WordleLanguage language)
		{
			if (string.IsNullOrEmpty(input)) return string.Empty;
			return input.Trim().ToUpper(GetCulture(language));
		}
	}
}
