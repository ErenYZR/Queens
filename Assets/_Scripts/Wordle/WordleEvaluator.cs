using System;

namespace Queens.Wordle.Model
{
	/// <summary>
	/// Saf C# Wordle eşleştirme motoru (UnityEngine bağımlılığı yoktur -> Unit Test edilebilir!).
	/// Çift harf hatalarını önlemek için 2-Pass (iki turlu) algoritma kullanır.
	/// </summary>
	public static class WordleEvaluator
	{
		public static LetterStatus[] EvaluateGuess(string guess, string target, WordleLanguage language)
		{
			string normalizedGuess = WordleCulture.ToUpper(guess, language);
			string normalizedTarget = WordleCulture.ToUpper(target, language);

			if (normalizedGuess.Length != normalizedTarget.Length)
				throw new ArgumentException("Tahmin ve hedef kelime aynı uzunlukta olmalıdır.");

			int length = normalizedTarget.Length;
			LetterStatus[] result = new LetterStatus[length];
			bool[] targetUsed = new bool[length];

			// 1. TUR (Pass 1): Önce tam eşleşen (Yeşil / Correct) harfleri işaretle
			for (int i = 0; i < length; i++)
			{
				if (normalizedGuess[i] == normalizedTarget[i])
				{
					result[i] = LetterStatus.Correct;
					targetUsed[i] = true;
				}
			}

			// 2. TUR (Pass 2): Yeşil olmayanlar için, hedefte henüz kullanılmamış harf ara (Sarı / Present)
			for (int i = 0; i < length; i++)
			{
				if (result[i] == LetterStatus.Correct) continue;

				bool foundElsewhere = false;
				for (int j = 0; j < length; j++)
				{
					if (!targetUsed[j] && normalizedGuess[i] == normalizedTarget[j])
					{
						targetUsed[j] = true;
						foundElsewhere = true;
						break;
					}
				}

				result[i] = foundElsewhere ? LetterStatus.Present : LetterStatus.Absent;
			}

			return result;
		}
	}
}
