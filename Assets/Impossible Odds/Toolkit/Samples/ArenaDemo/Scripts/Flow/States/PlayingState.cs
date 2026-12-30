using ImpossibleOdds.DependencyInjection;
using UnityEngine;
using UnityEngine.UIElements;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The game is running. Entering and leaving this state only starts and stops the gameplay runner,
	/// so pausing doesn't tear anything down. The game flow leaves this state by itself when the
	/// wave is cleared or the player dies.
	/// </summary>
	public class PlayingState : GameFlowStateBase
	{
		[Inject]
		private GameplayRunner gameplayRunner = null;
		[Inject]
		private ISettingsService settings = null;

		private HudView hud = null;
		private GameplayScope shownGameplay = null;

		protected override string PanelName
		{
			get => UiNames.HudPanel;
		}

		public override void Enter()
		{
			base.Enter();
			gameplayRunner.IsRunning = true;
		}

		public override void Exit()
		{
			gameplayRunner.IsRunning = false;
			base.Exit();
		}

		public override void Update()
		{
			hud.Update(flow.Gameplay, settings.Settings.ShowFps);

			if (commands.Back)
			{
				flow.Pause();
			}
		}

		protected override void BindUi(VisualElement panel)
		{
			hud = new HudView(panel);
		}

		protected override void Refresh()
		{
			// A new run starts with a clean HUD, so the first wave gets its banner too.
			if (shownGameplay != flow.Gameplay)
			{
				shownGameplay = flow.Gameplay;
				hud.Reset();
			}

			hud.Update(flow.Gameplay, settings.Settings.ShowFps);
		}
	}
}
