namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The keys of the game flow state machine.
	/// </summary>
	public enum GameFlowState
	{
		Boot,
		MainMenu,
		Settings,
		Playing,
		Paused,
		WaveCleared,
		GameOver,
		EnterHighScore
	}
}
