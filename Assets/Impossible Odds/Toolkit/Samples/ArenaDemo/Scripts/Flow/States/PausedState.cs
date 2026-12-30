using UnityEngine;
using UnityEngine.UIElements;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The game is paused: the gameplay runner is stopped, the menus keep running on the scene runner.
	/// Shows the player's current values and the upgrades picked so far.
	/// </summary>
	public class PausedState : GameFlowStateBase
	{
		private VisualElement build = null;

		protected override string PanelName
		{
			get => UiNames.PausePanel;
		}

		public override void Update()
		{
			if (commands.Back)
			{
				OnResume();
			}
		}

		protected override void BindUi(VisualElement panel)
		{
			build = UiRoot.Find<VisualElement>(panel, UiNames.PauseBuild);
			UiRoot.Find<Button>(panel, UiNames.PauseResume).clicked += OnResume;
			UiRoot.Find<Button>(panel, UiNames.PauseQuit).clicked += OnQuit;
		}

		protected override void Refresh()
		{
			GameSession session = flow.Session;
			PlayerStats player = session.Player;

			build.Clear();
			build.Add(UiElements.StatRow(PlayerStat.Damage.DisplayName(), $"{player.Damage:0.#}"));
			build.Add(UiElements.StatRow(PlayerStat.FireRate.DisplayName(), $"{player.FireRate:0.#} / s"));
			build.Add(UiElements.StatRow(PlayerStat.MoveSpeed.DisplayName(), $"{player.MoveSpeed:0.#}"));
			build.Add(UiElements.StatRow(PlayerStat.MaxHealth.DisplayName(), $"{player.MaxHealth:0}"));
			build.Add(UiElements.StatRow("Projectiles per shot", $"{1 + player.ExtraProjectiles}"));
			build.Add(UiElements.StatRow("Pierce", $"{player.Pierce}"));

			string upgrades = (session.PickedUpgrades.Count == 0) ? "none yet" : string.Join(", ", UpgradeTitles(session));
			Label picked = UiElements.Label($"Upgrades: {upgrades}", "caption");
			picked.style.whiteSpace = WhiteSpace.Normal;
			build.Add(picked);
		}

		private static string[] UpgradeTitles(GameSession session)
		{
			string[] titles = new string[session.PickedUpgrades.Count];
			for (int i = 0; i < titles.Length; ++i)
			{
				titles[i] = session.PickedUpgrades[i].Title;
			}

			return titles;
		}

		private void OnResume()
		{
			flow.Resume();
		}

		private void OnQuit()
		{
			flow.QuitToMenu();
		}
	}
}
