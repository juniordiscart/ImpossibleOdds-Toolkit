using System;
using System.IO;
using ImpossibleOdds.Json;
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	public interface IConfigService
	{
		/// <summary>
		/// Raised after a configuration loaded successfully, also after a reload.
		/// </summary>
		event Action<GameConfig> onConfigLoaded;

		/// <summary>
		/// The active configuration, or null when none has loaded yet.
		/// </summary>
		GameConfig Current
		{
			get;
		}

		/// <summary>
		/// Where the active configuration was read from.
		/// </summary>
		string Source
		{
			get;
		}

		/// <summary>
		/// Path of the optional override file. When it exists, it's used instead of the built-in config.
		/// </summary>
		string OverridePath
		{
			get;
		}

		/// <summary>
		/// (Re)loads the configuration. On failure, the previous configuration stays active.
		/// </summary>
		/// <param name="error">The reason the configuration didn't load, or null on success.</param>
		/// <returns>True when the configuration loaded.</returns>
		bool TryLoad(out Exception error);

		/// <summary>
		/// The active configuration written back as formatted JSON.
		/// </summary>
		string SerializeCurrent();

		/// <summary>
		/// Writes the active configuration to the override path, so it can be edited outside of Unity.
		/// </summary>
		void ExportCurrent();
	}

	/// <summary>
	/// Loads the game configuration from the built-in TextAsset, or from an override file when one exists.
	/// </summary>
	public class ConfigService : IConfigService
	{
		public const string OverrideFileName = "game-config.json";

		private readonly TextAsset builtInConfig;
		private readonly string overridePath;
		private readonly JsonOptions prettyPrint = new JsonOptions()
		{
			CompactOutput = false,
			EscapeSlashCharacter = false
		};

		public event Action<GameConfig> onConfigLoaded;

		public GameConfig Current
		{
			get;
			private set;
		}

		public string Source
		{
			get;
			private set;
		} = string.Empty;

		public string OverridePath
		{
			get => overridePath;
		}

		public ConfigService(TextAsset builtInConfig, string overridePath)
		{
			builtInConfig.ThrowIfNull(nameof(builtInConfig));
			overridePath.ThrowIfNullOrWhitespace(nameof(overridePath));

			this.builtInConfig = builtInConfig;
			this.overridePath = overridePath;
		}

		public bool TryLoad(out Exception error)
		{
			bool useOverride = File.Exists(overridePath);
			string source = useOverride ? overridePath : $"{builtInConfig.name} (built-in)";

			try
			{
				string json = useOverride ? File.ReadAllText(overridePath) : builtInConfig.text;
				Current = GameConfig.Parse(json);
				Source = source;
			}
			catch (Exception e)
			{
				Log.Warning($"The game configuration from {source} didn't load: {e.Message}");
				error = e;
				return false;
			}

			Log.Info($"Loaded the game configuration from {source}.");
			error = null;
			onConfigLoaded.InvokeIfNotNull(Current);
			return true;
		}

		public string SerializeCurrent()
		{
			return (Current != null) ? JsonProcessor.Serialize(Current, prettyPrint) : string.Empty;
		}

		public void ExportCurrent()
		{
			if (Current == null)
			{
				throw new InvalidOperationException("No configuration is loaded to export.");
			}

			Directory.CreateDirectory(Path.GetDirectoryName(overridePath));
			File.WriteAllText(overridePath, SerializeCurrent());
			Log.Info($"Exported the game configuration to {overridePath}.");
		}
	}
}
