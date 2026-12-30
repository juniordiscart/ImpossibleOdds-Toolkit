using System.Collections.Generic;
using ImpossibleOdds.Json;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The root of the game configuration, loaded from game-config.json.
	/// </summary>
	[JsonObject]
	public class GameConfig
	{
		[JsonField, JsonRequired]
		private PlayerConfig player = null;
		[JsonField, JsonRequired]
		private List<DifficultyProfile> difficulties = new List<DifficultyProfile>();
		[JsonField, JsonRequired]
		private List<EnemyDefinition> enemies = new List<EnemyDefinition>();
		[JsonField, JsonRequired]
		private List<WaveDefinition> waves = new List<WaveDefinition>();
		[JsonField]
		private EndlessConfig endless = new EndlessConfig();
		[JsonField, JsonRequired]
		private List<UpgradeConfig> upgrades = new List<UpgradeConfig>();

		// Built after loading, not part of the data.
		private readonly Dictionary<string, EnemyDefinition> enemiesById = new Dictionary<string, EnemyDefinition>();

		public PlayerConfig Player
		{
			get => player;
		}

		public IReadOnlyList<DifficultyProfile> Difficulties
		{
			get => difficulties;
		}

		public IReadOnlyList<EnemyDefinition> Enemies
		{
			get => enemies;
		}

		public IReadOnlyList<WaveDefinition> Waves
		{
			get => waves;
		}

		public EndlessConfig Endless
		{
			get => endless;
		}

		public IReadOnlyList<UpgradeConfig> Upgrades
		{
			get => upgrades;
		}

		/// <summary>
		/// Parses and validates a JSON configuration.
		/// Malformed JSON or data that doesn't fit the config types throws the toolkit's exceptions,
		/// e.g. a SerializationException for a missing required value or an unknown "type".
		/// Data that parses, but doesn't make sense for the game, throws a GameConfigException.
		/// </summary>
		/// <param name="json">The JSON text of the configuration.</param>
		/// <returns>The validated configuration.</returns>
		public static GameConfig Parse(string json)
		{
			GameConfig config = JsonProcessor.Deserialize<GameConfig>(json);
			config.Validate();
			return config;
		}

		public bool TryGetEnemy(string id, out EnemyDefinition enemy)
		{
			return enemiesById.TryGetValue(id, out enemy);
		}

		public DifficultyProfile GetDifficulty(Difficulty difficulty)
		{
			foreach (DifficultyProfile profile in difficulties)
			{
				if (profile.Difficulty == difficulty)
				{
					return profile;
				}
			}

			throw new GameConfigException($"No difficulty profile is defined for '{difficulty}'.");
		}

		/// <summary>
		/// Checks the rules the JSON processor can't know about, such as waves that
		/// refer to enemies that don't exist.
		/// </summary>
		public void Validate()
		{
			if (waves.Count == 0)
			{
				throw new GameConfigException("The configuration defines no waves.");
			}

			if (upgrades.Count < 3)
			{
				throw new GameConfigException($"The configuration defines {upgrades.Count} upgrades, but at least 3 are needed to offer a choice.");
			}

			HashSet<string> ids = new HashSet<string>();
			foreach (EnemyDefinition enemy in enemies)
			{
				if (string.IsNullOrWhiteSpace(enemy.Id))
				{
					throw new GameConfigException("An enemy has an empty id.");
				}

				if (!ids.Add(enemy.Id))
				{
					throw new GameConfigException($"The enemy id '{enemy.Id}' is used more than once.");
				}
			}

			ids.Clear();
			foreach (UpgradeConfig upgrade in upgrades)
			{
				if (!ids.Add(upgrade.Id))
				{
					throw new GameConfigException($"The upgrade id '{upgrade.Id}' is used more than once.");
				}
			}

			for (int i = 0; i < waves.Count; ++i)
			{
				if (waves[i].Spawns.Count == 0)
				{
					throw new GameConfigException($"Wave {i + 1} has no spawn groups.");
				}

				foreach (SpawnGroup group in waves[i].Spawns)
				{
					if (!enemiesById.ContainsKey(group.EnemyId))
					{
						throw new GameConfigException($"Wave {i + 1} spawns the enemy '{group.EnemyId}', which isn't defined.");
					}

					if (group.Count <= 0)
					{
						throw new GameConfigException($"Wave {i + 1} spawns {group.Count} of '{group.EnemyId}': the count must be positive.");
					}
				}
			}

			foreach (Difficulty difficulty in System.Enum.GetValues(typeof(Difficulty)))
			{
				GetDifficulty(difficulty);
			}
		}

		/// <summary>
		/// Called by the JSON processor once all values are read. A good place to build
		/// lookups from the loaded data. See Docs/Json.md#callbacks.
		/// </summary>
		[OnJsonDeserialized]
		private void OnDeserialized()
		{
			enemiesById.Clear();
			foreach (EnemyDefinition enemy in enemies)
			{
				// Duplicates are reported by Validate.
				if ((enemy != null) && !string.IsNullOrEmpty(enemy.Id))
				{
					enemiesById.TryAdd(enemy.Id, enemy);
				}
			}
		}
	}
}
