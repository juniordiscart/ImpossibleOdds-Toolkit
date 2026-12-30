using ImpossibleOdds.DependencyInjection;
using UnityEngine;
using UnityEngine.UIElements;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Asks the player's name and adds the score to highscores.xml.
	/// </summary>
	public class EnterHighScoreState : GameFlowStateBase
	{
		[Inject]
		private IHighScoreService highScores = null;

		private Label rank = null;
		private TextField nameField = null;

		protected override string PanelName
		{
			get => UiNames.HighScorePanel;
		}

		public override void Update()
		{
			if (commands.Confirm)
			{
				OnSubmit();
			}
		}

		protected override void BindUi(VisualElement panel)
		{
			rank = UiRoot.Find<Label>(panel, UiNames.HighScoreRank);
			nameField = UiRoot.Find<TextField>(panel, UiNames.HighScoreName);
			nameField.maxLength = HighScoreService.MaxNameLength;
			UiRoot.Find<Button>(panel, UiNames.HighScoreSubmit).clicked += OnSubmit;
		}

		protected override void Refresh()
		{
			rank.text = $"Your score of {flow.Session.Score:N0} made the top {HighScoreTable.Capacity}.";

			// The name of the last entry is a good guess for the next one.
			HighScoreEntry latest = null;
			foreach (HighScoreEntry entry in highScores.Entries)
			{
				if ((latest == null) || (entry.Date > latest.Date))
				{
					latest = entry;
				}
			}

			nameField.value = (latest != null) ? latest.Name : string.Empty;
			nameField.Focus();
		}

		private void OnSubmit()
		{
			GameSession session = flow.Session;
			int newRank = highScores.Submit(nameField.value, session.Score, session.Wave, session.Difficulty);
			Log.Info($"Saved high score {session.Score} at rank {newRank} to {highScores.FilePath}.");
			flow.SubmitHighScore();
		}
	}
}
