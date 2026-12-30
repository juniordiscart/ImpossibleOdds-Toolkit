using System;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Thrown when the game configuration parses as JSON, but its content doesn't make sense for the game.
	/// </summary>
	public class GameConfigException : Exception
	{
		public GameConfigException(string message)
			: base(message)
		{ }
	}
}
