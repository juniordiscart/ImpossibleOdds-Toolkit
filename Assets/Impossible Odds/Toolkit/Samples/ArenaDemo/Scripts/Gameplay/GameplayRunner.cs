using ImpossibleOdds.Runnables;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The runner that updates every gameplay object: spawner, enemies, weapons, and so on.
	/// None of those are MonoBehaviours; they only need the update calls this runner passes on.
	/// Pausing the game is a matter of disabling this one component: every gameplay runnable stops at once,
	/// while the menus, which run on the scene runner, keep working.
	/// See Docs/Runnables.md#advanced.
	/// </summary>
	public class GameplayRunner : Runner
	{
		public bool IsRunning
		{
			get => enabled;
			set => enabled = value;
		}
	}
}
