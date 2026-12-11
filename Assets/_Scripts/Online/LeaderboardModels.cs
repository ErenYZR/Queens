using System;
using System.Collections.Generic;

namespace Queens.Online
{
	/// <summary>
	/// Supabase bağlantı ayarları (Adım 2'de web panelinden aldığımız değerleri buraya gireceğiz).
	/// Not: AnonKey herkese açık istemci anahtarıdır; güvenlik sunucudaki RLS kurallarıyla sağlanır.
	/// </summary>
	public static class OnlineConfig
	{
		public static string SupabaseUrl = "https://ofxtvycvxcdatcfezdsc.supabase.co";
		public static string SupabaseAnonKey = "sb_publishable_eEaixmOgk-heSTUlR7ByEg_i1yy0noV";

		public static bool IsConfigured =>
			!string.IsNullOrEmpty(SupabaseUrl) && !string.IsNullOrEmpty(SupabaseAnonKey);
	}

	[Serializable]
	public class FriendEntry
	{
		public string playerId;
		public string nickname;
		public string friendCode;
		public string bannerId;
	}

	[Serializable]
	public class FriendRequestEntry
	{
		public long id;
		public string otherPlayerId;
		public string otherNickname;
		public string otherFriendCode;
		public bool isIncoming;
	}

	[Serializable]
	public class DailyLeaderboardEntry
	{
		public string playerId;
		public string nickname;
		public string friendCode;
		public string dateKey;
		public string modeKey;
		public bool won;
		public int scoreValue; // Küçük olan daha iyidir: Queens/Patches/Çark için saniye, Wordle için tahmin sayısı
		public string scoreSummary;
		public bool usedHint;
		public bool isMe;
		public string bannerId;
	}

	[Serializable]
	public class PlayerProfileData
	{
		public string playerId;       // Cihazın benzersiz ID'si (Supabase auth.uid ile eşleşecek)
		public string accessToken;    // Sunucu oturum anahtarı (JWT)
		public string refreshToken;   // Uzun ömürlü yenileme anahtarı (oturumun açık kalması için)
		public string nickname;       // Kullanıcının seçtiği görünen ad
		public string friendCode;     // Örn: "OYUNCU#4821"
		public bool isRegistered;     // Anonim yerine e-posta/şifre ile bağlı mı?
		public string email;          // Kayıtlı e-posta (varsa)
		public bool profileSynced;    // Sunucuya kaydedildi mi?
		public List<FriendEntry> friends = new List<FriendEntry>();
	}
}
