using System;
using ImpossibleOdds.DependencyInjection;
using ImpossibleOdds.Runnables;
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Press F5 to reload the game configuration while playing. In the editor, save game-config.json
	/// and Unity picks up the change; in a build, edit the exported override file.
	/// When the new configuration has an error, the message is shown and the previous one stays active.
	/// The installer binds it with a generator binding, and it runs on the scene runner.
	/// See Docs/DependencyInjection.md#bindings and Docs/Runnables.md#runnables.
	/// </summary>
	[Injectable]
	public class ConfigHotReload : IRunnable
	{
		[Inject]
		private IGameCommands commands = null;
		[Inject]
		private IConfigService config = null;
		[Inject]
		private UiRoot ui = null;

		public void Update()
		{
			if (commands.ReloadConfig)
			{
				Reload();
			}
		}

		/// <summary>
		/// Reloads the configuration and reports the result in a toast.
		/// A wave that's already running keeps its enemies; the next wave uses the new values.
		/// </summary>
		public void Reload()
		{
			if (config.TryLoad(out Exception error))
			{
				ui.ShowToast($"Configuration reloaded from {config.Source}.");
			}
			else
			{
				ui.ShowToast($"Configuration not reloaded, the previous one stays active.\n{error.Message}", true, 8f);
			}
		}
	}
}
