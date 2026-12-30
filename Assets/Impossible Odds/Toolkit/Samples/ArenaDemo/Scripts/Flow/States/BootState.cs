using System;
using ImpossibleOdds.DependencyInjection;
using UnityEngine.UIElements;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Loads the configuration, settings and high scores. The game flow moves on to the main menu
	/// by itself once everything is loaded: that transition has IsReady as its condition.
	/// </summary>
	public class BootState : GameFlowStateBase
	{
		[Inject]
		private IConfigService config = null;
		[Inject]
		private ISettingsService settings = null;
		[Inject]
		private IHighScoreService highScores = null;

		private Label status = null;
		private Button retry = null;
		private string loadError = null;

		public bool IsReady
		{
			get;
			private set;
		}

		protected override string PanelName
		{
			get => UiNames.BootPanel;
		}

		public override void Enter()
		{
			base.Enter();
			Load();
		}

		protected override void BindUi(VisualElement panel)
		{
			status = UiRoot.Find<Label>(panel, UiNames.BootStatus);
			retry = UiRoot.Find<Button>(panel, UiNames.BootRetry);
			retry.clicked += Load;
		}

		protected override void Refresh()
		{
			bool hasError = loadError != null;
			status.text = hasError ? $"The game configuration couldn't be loaded:\n{loadError}" : "Loading...";
			retry.EnableInClassList(UiRoot.HiddenClass, !hasError);
		}

		private void Load()
		{
			settings.Load();
			highScores.Load();

			// On failure, fix the file and press Retry: the toolkit's exception messages point at the problem.
			IsReady = config.TryLoad(out Exception error);
			loadError = error?.Message;
			Refresh();
		}
	}
}
