using System;
using System.Collections.Generic;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The state of one run, from pressing Play until the game is over.
	/// </summary>
	public class GameSession
	{
		private readonly List<UpgradeConfig> pickedUpgrades = new List<UpgradeConfig>();

		/// <summary>
		/// Raised once, when the player dies.
		/// </summary>
		public event Action onPlayerDied;

		public Difficulty Difficulty
		{
			get;
		}

		/// <summary>
		/// The multipliers of the chosen difficulty.
		/// </summary>
		public DifficultyProfile Profile
		{
			get;
		}

		public PlayerStats Player
		{
			get;
		}

		public int Score
		{
			get;
			private set;
		}

		/// <summary>
		/// Number of enemies destroyed.
		/// </summary>
		public int Kills
		{
			get;
			private set;
		}

		/// <summary>
		/// The upgrades picked so far, in the order they were picked.
		/// </summary>
		public IReadOnlyList<UpgradeConfig> PickedUpgrades
		{
			get => pickedUpgrades;
		}

		/// <summary>
		/// The current wave, starting at 1.
		/// </summary>
		public int Wave
		{
			get;
			private set;
		} = 1;

		/// <summary>
		/// The best combo multiplier reached during the run.
		/// </summary>
		public int BestCombo
		{
			get;
			private set;
		} = 1;

		public bool IsPlayerDead
		{
			get;
			private set;
		}

		public bool IsWaveCleared
		{
			get;
			set;
		}

		public GameSession(Difficulty difficulty, DifficultyProfile profile, PlayerStats player)
		{
			profile.ThrowIfNull(nameof(profile));
			player.ThrowIfNull(nameof(player));

			Difficulty = difficulty;
			Profile = profile;
			Player = player;
		}

		/// <summary>
		/// Counts a destroyed enemy and the points it was worth.
		/// </summary>
		public void AddKill(int points, int combo)
		{
			++Kills;
			Score += points;
			BestCombo = Math.Max(BestCombo, combo);
		}

		/// <summary>
		/// Applies an upgrade to the player and remembers it.
		/// </summary>
		public void ApplyUpgrade(UpgradeConfig upgrade)
		{
			upgrade.ThrowIfNull(nameof(upgrade));
			upgrade.Apply(Player);
			pickedUpgrades.Add(upgrade);
		}

		public void AdvanceWave()
		{
			++Wave;
			IsWaveCleared = false;
		}

		public void EndWithPlayerDeath()
		{
			if (IsPlayerDead)
			{
				return;
			}

			IsPlayerDead = true;
			onPlayerDied.InvokeIfNotNull();
		}
	}
}
