using UnityEngine;

namespace Queens.UI
{
	public class UIManager : MonoBehaviour
	{
		public static UIManager instance { get; private set; }

		[Header("Paneller")]
		[SerializeField] private GameObject mainMenuPanel;
		[SerializeField] private GameObject inGamePanel;
		[SerializeField] private GameObject victoryPanel; // YENÝ EKLENDÝ

		private void Awake()
		{
			if(instance != null && instance != this)
			{
				Destroy(this.gameObject);
				return;
			}

			instance = this;
		}

		public void ShowMainMenu()
		{
			mainMenuPanel.SetActive(true);
			inGamePanel.SetActive(false);
			victoryPanel.SetActive(false);
		}

		public void ShowInGameUI()
		{
			mainMenuPanel.SetActive(false);
			inGamePanel.SetActive(true);
			victoryPanel.SetActive(false);
		}

		public void ShowVictoryPanel() // YENÝ EKLENDÝ
		{
			mainMenuPanel.SetActive(false);
			inGamePanel.SetActive(false);
			victoryPanel.SetActive(true);
		}
	}
}