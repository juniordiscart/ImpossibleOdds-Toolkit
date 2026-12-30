using ImpossibleOdds.DependencyInjection;
using UnityEngine;
using UnityEngine.UIElements;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The title screen, with the high scores read from highscores.xml.
	/// </summary>
	public class MainMenuState : GameFlowStateBase
	{
		[Inject]
		private ISettingsService settings = null;
		[Inject]
		private IHighScoreService highScores = null;

		private Label difficulty = null;
		private VisualElement scoreTable = null;

		protected override string PanelName
		{
			get => UiNames.MenuPanel;
		}

		public override void Enter()
		{
			flow.EndSession();
			base.Enter();
		}

		protected override void BindUi(VisualElement panel)
		{
			difficulty = UiRoot.Find<Label>(panel, UiNames.MenuDifficulty);
			scoreTable = UiRoot.Find<VisualElement>(panel, UiNames.MenuHighScores);
			UiRoot.Find<Button>(panel, UiNames.MenuPlay).clicked += OnPlay;
			UiRoot.Find<Button>(panel, UiNames.MenuSettings).clicked += OnSettings;
			UiRoot.Find<Button>(panel, UiNames.MenuQuit).clicked += OnQuit;
		}

		protected override void Refresh()
		{
			// The settings store the difficulty by its code name. DisplayName shows its friendly name.
			// See Docs/CoreUtilities.md#enums.
			difficulty.text = $"Difficulty: {settings.Settings.Difficulty.DisplayName()}   (change it in Settings)";
			FillHighScores();
		}

		private void FillHighScores()
		{
			scoreTable.Clear();
			if (highScores.Entries.Count == 0)
			{
				scoreTable.Add(UiElements.Label("No high scores yet. Be the first!", "score-empty"));
				return;
			}

			scoreTable.Add(ScoreRow("#", "Name", "Score", "Wave", "Difficulty", "score-row--header"));
			foreach (HighScoreEntry entry in highScores.Entries)
			{
				scoreTable.Add(ScoreRow(entry.Rank.ToString(), entry.Name, entry.Score.ToString("N0"), entry.Wave.ToString(), entry.Difficulty.DisplayName(), (entry.Rank == 1) ? "score-row--first" : null));
			}
		}

		private static VisualElement ScoreRow(string rank, string name, string score, string wave, string difficulty, string extraClass)
		{
			VisualElement row = new VisualElement();
			row.AddToClassList("score-row");
			if (extraClass != null)
			{
				row.AddToClassList(extraClass);
			}

			row.Add(UiElements.Label(rank, "score-cell", "score-cell--rank"));
			row.Add(UiElements.Label(name, "score-cell", "score-cell--name"));
			row.Add(UiElements.Label(score, "score-cell", "score-cell--number"));
			row.Add(UiElements.Label(wave, "score-cell", "score-cell--number"));
			row.Add(UiElements.Label(difficulty, "score-cell", "score-cell--difficulty"));
			return row;
		}

		private void OnPlay()
		{
			flow.StartGame(settings.Settings.Difficulty);
		}

		private void OnSettings()
		{
			flow.OpenSettings();
		}

		private void OnQuit()
		{
#if UNITY_EDITOR
			UnityEditor.EditorApplication.isPlaying = false;
#else
			Application.Quit();
#endif
		}
	}
}
