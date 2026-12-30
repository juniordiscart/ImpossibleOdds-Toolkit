namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The keys that work in the menus and screens, next to the buttons. Each one is true only in the
	/// frame it was pressed.
	/// </summary>
	public interface IGameCommands
	{
		/// <summary>
		/// Pause, resume or go back (Esc).
		/// </summary>
		bool Back
		{
			get;
		}

		/// <summary>
		/// Continue or confirm (Enter).
		/// </summary>
		bool Confirm
		{
			get;
		}

		/// <summary>
		/// Show or hide the Under the Hood overlay (F1).
		/// </summary>
		bool ToggleOverlay
		{
			get;
		}

		/// <summary>
		/// Reload the game configuration (F5).
		/// </summary>
		bool ReloadConfig
		{
			get;
		}

		/// <summary>
		/// Whether one of the numbered choices was picked (1, 2, 3...), counted from 0.
		/// </summary>
		bool TryGetChoice(int choiceCount, out int choice);
	}
}
