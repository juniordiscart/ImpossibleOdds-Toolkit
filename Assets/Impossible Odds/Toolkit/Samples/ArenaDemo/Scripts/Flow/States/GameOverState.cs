using ImpossibleOdds.DependencyInjection;
using UnityEngine;
using UnityEngine.UIElements;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The player died. Continuing leads to the high score entry when the score qualifies,
	/// or straight back to the main menu otherwise.
	/// </summary>
	public class GameOverState : GameFlowStateBase
	{
		[Inject]
		private IHighScoreService highScores = null;
		[Inject]
		private GameplayRunner gameplayRunner = null;
		[Inject]
		private IAudioService audio = null;

		private VisualElement stats = null;
		private Label note = null;

		protected override string PanelName
		{
			get => UiNames.GameOverPanel;
		}

		public override void Enter()
		{
			base.Enter();
			audio.Play(SoundEffect.GameOver);

			// Keep the arena running behind the panel, so the enemies can be seen celebrating.
			gameplayRunner.IsRunning = true;
		}

		public override void Exit()
		{
			gameplayRunner.IsRunning = false;
			base.Exit();
		}

		public override void Update()
		{
			if (commands.Confirm)
			{
				OnContinue();
			}
		}

		protected override void BindUi(VisualElement panel)
		{
			stats = UiRoot.Find<VisualElement>(panel, UiNames.GameOverStats);
			note = UiRoot.Find<Label>(panel, UiNames.GameOverNote);
			UiRoot.Find<Button>(panel, UiNames.GameOverContinue).clicked += OnContinue;
		}

		protected override void Refresh()
		{
			GameSession session = flow.Session;

			stats.Clear();
			stats.Add(UiElements.StatRow("Score", session.Score.ToString("N0")));
			stats.Add(UiElements.StatRow("Reached wave", session.Wave.ToString()));
			stats.Add(UiElements.StatRow("Enemies destroyed", session.Kills.ToString()));
			stats.Add(UiElements.StatRow("Best combo", $"x{session.BestCombo}"));
			stats.Add(UiElements.StatRow("Upgrades", session.PickedUpgrades.Count.ToString()));
			stats.Add(UiElements.StatRow("Difficulty", session.Difficulty.DisplayName()));

			bool qualifies = highScores.Qualifies(session.Score);
			note.text = qualifies ? "That's a new high score!" : string.Empty;
			note.EnableInClassList(UiRoot.HiddenClass, !qualifies);
		}

		private void OnContinue()
		{
			flow.ContinueAfterGameOver(highScores.Qualifies(flow.Session.Score));
		}
	}
}
