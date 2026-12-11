using System;
using Queens.Data;
using Queens.UI;
using UnityEngine;
#if UNITY_ANDROID
using Unity.Notifications.Android;
#elif UNITY_IOS
using Unity.Notifications.iOS;
#endif

namespace Queens.Managers
{
	/// <summary>
	/// Akşam 18:00 için yerel günlük bulmaca ve yarım kalan oyun bildirimlerini planlar.
	/// </summary>
	public static class DailyNotificationService
	{
		private const string ChannelId = "puzzlehub_daily_channel";
		private const int TodayNotificationId = 18001;
		private const int TomorrowNotificationId = 18002;
		private static bool _channelRegistered;

		public static void RefreshSchedule()
		{
			bool enabled = StatsSaveService.Data.notificationsEnabled;
#if UNITY_ANDROID && !UNITY_EDITOR
			EnsureAndroidChannel();
			AndroidNotificationCenter.CancelAllScheduledNotifications();
			if (!enabled) return;

			bool tr = ThemeManager.IsTurkish;
			DateTime now = DateTime.Now;
			DateTime today18 = new DateTime(now.Year, now.Month, now.Day, 18, 0, 0);

			bool hasInProgress = HasAnyDailyInProgress(DailySaveService.GetTodayKey());
			bool hasWonToday = DailySaveService.HasAnyDailyWinToday();

			if (now < today18 && (hasInProgress || !hasWonToday))
			{
				string title = tr ? "Puzzle Hub • Günlük Hatırlatma" : "Puzzle Hub • Daily Reminder";
				string body = hasInProgress
					? (tr ? "Yarım kalan günlük bulmacan seni bekliyor!" : "Your unfinished daily puzzle is waiting!")
					: (tr ? "Bugün henüz günlük bulmaca çözmedin. Serini korumak için hemen oyna!" : "You haven't solved a daily puzzle today. Keep your streak alive!");

				ScheduleAndroid(TodayNotificationId, title, body, today18);
			}

			DateTime tomorrow18 = today18.AddDays(1);
			string tomTitle = tr ? "Puzzle Hub • Günlük Bulmacalar" : "Puzzle Hub • Daily Puzzles";
			string tomBody = tr
				? "Bugünkü günlük bulmacaların hazır! Günlük serini devam ettir."
				: "Today's daily puzzles are ready! Keep your daily streak going.";
			ScheduleAndroid(TomorrowNotificationId, tomTitle, tomBody, tomorrow18);
#elif UNITY_IOS && !UNITY_EDITOR
			iOSNotificationCenter.RemoveAllScheduledNotifications();
			if (!enabled) return;

			bool tr = ThemeManager.IsTurkish;
			DateTime now = DateTime.Now;
			DateTime today18 = new DateTime(now.Year, now.Month, now.Day, 18, 0, 0);
			bool hasInProgress = HasAnyDailyInProgress(DailySaveService.GetTodayKey());
			bool hasWonToday = DailySaveService.HasAnyDailyWinToday();

			if (now < today18 && (hasInProgress || !hasWonToday))
			{
				ScheduleIos("daily_today",
					tr ? "Puzzle Hub • Günlük Hatırlatma" : "Puzzle Hub • Daily Reminder",
					hasInProgress
						? (tr ? "Yarım kalan günlük bulmacan seni bekliyor!" : "Your unfinished daily puzzle is waiting!")
						: (tr ? "Bugün henüz günlük bulmaca çözmedin. Serini koru!" : "Keep your daily streak alive!"),
					today18);
			}

			ScheduleIos("daily_tomorrow",
				tr ? "Puzzle Hub • Günlük Bulmacalar" : "Puzzle Hub • Daily Puzzles",
				tr ? "Bugünkü günlük bulmacaların hazır!" : "Today's daily puzzles are ready!",
				today18.AddDays(1));
#endif
		}

		private static bool HasAnyDailyInProgress(string todayKey)
		{
			var q6 = SessionSaveService.GetQueensSession(6, isDaily: true);
			var q7 = SessionSaveService.GetQueensSession(7, isDaily: true);
			if ((q6 != null && q6.hasActiveGame && q6.dateKey == todayKey) ||
				(q7 != null && q7.hasActiveGame && q7.dateKey == todayKey))
				return true;

			var p = SessionSaveService.GetDailyPatchesSession();
			if (p != null && p.hasActiveGame && p.dateKey == todayKey)
				return true;

			var sdk = SessionSaveService.GetSudokuSession(isDaily: true);
			if (sdk != null && sdk.hasActiveGame && sdk.dateKey == todayKey)
				return true;

			var flw = SessionSaveService.GetFlowSession(isDaily: true);
			if (flw != null && flw.hasActiveGame && flw.dateKey == todayKey)
				return true;

			var wt = SessionSaveService.GetWordleSession(Queens.Wordle.Model.WordleLanguage.TR, isDaily: true);
			var we = SessionSaveService.GetWordleSession(Queens.Wordle.Model.WordleLanguage.EN, isDaily: true);
			if ((wt != null && wt.hasActiveGame && wt.dateKey == todayKey && wt.submittedGuesses != null && wt.submittedGuesses.Count > 0) ||
				(we != null && we.hasActiveGame && we.dateKey == todayKey && we.submittedGuesses != null && we.submittedGuesses.Count > 0))
				return true;

			var mt = SessionSaveService.GetMiddleWordSession(Queens.Wordle.Model.WordleLanguage.TR, isDaily: true);
			var me = SessionSaveService.GetMiddleWordSession(Queens.Wordle.Model.WordleLanguage.EN, isDaily: true);
			if ((mt != null && mt.hasActiveGame && mt.dateKey == todayKey && mt.guessCount > 0) ||
				(me != null && me.hasActiveGame && me.dateKey == todayKey && me.guessCount > 0))
				return true;

			var lt = SessionSaveService.GetWordLadderSession(Queens.Wordle.Model.WordleLanguage.TR, isDaily: true);
			var le = SessionSaveService.GetWordLadderSession(Queens.Wordle.Model.WordleLanguage.EN, isDaily: true);
			if ((lt != null && lt.hasActiveGame && lt.dateKey == todayKey && lt.steps != null && lt.steps.Count > 1) ||
				(le != null && le.hasActiveGame && le.dateKey == todayKey && le.steps != null && le.steps.Count > 1))
				return true;

			var wht = SessionSaveService.GetWordWheelSession(Queens.Wordle.Model.WordleLanguage.TR, isDaily: true);
			var whe = SessionSaveService.GetWordWheelSession(Queens.Wordle.Model.WordleLanguage.EN, isDaily: true);
			if ((wht != null && wht.hasActiveGame && wht.dateKey == todayKey) ||
				(whe != null && whe.hasActiveGame && whe.dateKey == todayKey))
				return true;

			return false;
		}

#if UNITY_ANDROID && !UNITY_EDITOR
		private static bool _permissionRequested;

		private static void EnsureAndroidChannel()
		{
			if (!_permissionRequested)
			{
				_permissionRequested = true;
				AndroidNotificationCenter.Initialize();
				if (AndroidNotificationCenter.UserPermissionToPost == PermissionStatus.NotRequested)
					new PermissionRequest();
			}
			if (_channelRegistered) return;
			_channelRegistered = true;
			var channel = new AndroidNotificationChannel
			{
				Id = ChannelId,
				Name = "Daily Puzzle Reminders",
				Importance = Importance.High,
				Description = "Daily 18:00 puzzle and streak reminders"
			};
			AndroidNotificationCenter.RegisterNotificationChannel(channel);
		}

		private static void ScheduleAndroid(int id, string title, string text, DateTime fireTime)
		{
			var notification = new AndroidNotification
			{
				Title = title,
				Text = text,
				FireTime = fireTime
			};
			AndroidNotificationCenter.SendNotificationWithExplicitID(notification, ChannelId, id);
		}
#elif UNITY_IOS && !UNITY_EDITOR
		private static void ScheduleIos(string id, string title, string body, DateTime fireTime)
		{
			var trigger = new iOSNotificationCalendarTrigger
			{
				Year = fireTime.Year,
				Month = fireTime.Month,
				Day = fireTime.Day,
				Hour = fireTime.Hour,
				Minute = fireTime.Minute,
				Repeats = false
			};
			var notification = new iOSNotification
			{
				Identifier = id,
				Title = title,
				Body = body,
				ShowInForeground = false,
				Trigger = trigger
			};
			iOSNotificationCenter.ScheduleNotification(notification);
		}
#endif
	}
}
