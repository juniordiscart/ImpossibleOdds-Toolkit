using System.Collections.Generic;
using ImpossibleOdds.DependencyInjection;
using ImpossibleOdds.Runnables;
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Spawns the enemies of a wave, as the configuration describes them, and marks the wave as cleared
	/// once all of them are destroyed. Past the last authored wave, the last one repeats with stronger
	/// and more numerous enemies. It's a runnable on the gameplay runner, so it stops when the game pauses.
	/// See Docs/Runnables.md#runners.
	/// </summary>
	[Injectable]
	public class WaveSpawner : IRunnable
	{
		private struct PendingSpawn
		{
			public EnemyDefinition definition;
			public float time;
		}

		[Inject]
		private IConfigService config = null;
		[Inject]
		private GameSession session = null;
		[Inject]
		private EnemyDirector director = null;
		[Inject]
		private ArenaBounds bounds = null;
		[Inject]
		private IAudioService audio = null;

		private readonly List<PendingSpawn> pending = new List<PendingSpawn>();
		private float waveTime = 0f;
		private float healthMultiplier = 1f;
		private int nextGate = 0;

		public bool IsSpawning
		{
			get => pending.Count > 0;
		}

		public void StartWave(int wave)
		{
			audio.Play(SoundEffect.WaveStart);
			GameConfig gameConfig = config.Current;
			int lastAuthored = gameConfig.Waves.Count;
			int wavesPastLast = Mathf.Max(0, wave - lastAuthored);
			WaveDefinition definition = gameConfig.Waves[Mathf.Min(wave, lastAuthored) - 1];

			healthMultiplier = 1f + (gameConfig.Endless.HealthGrowthPerWave * wavesPastLast);
			int extraPerGroup = gameConfig.Endless.ExtraSpawnsPerWave * wavesPastLast;

			// Spawn groups run side by side, each at its own interval.
			pending.Clear();
			foreach (SpawnGroup group in definition.Spawns)
			{
				gameConfig.TryGetEnemy(group.EnemyId, out EnemyDefinition enemy);
				int count = group.Count + extraPerGroup;
				for (int i = 0; i < count; ++i)
				{
					pending.Add(new PendingSpawn { definition = enemy, time = definition.Delay + (i * group.Interval) });
				}
			}

			pending.Sort((a, b) => a.time.CompareTo(b.time));
			waveTime = 0f;
			session.IsWaveCleared = false;
			Log.Info($"Wave {wave}: {pending.Count} enemies, health x{healthMultiplier:0.00}.");
		}

		public void Update()
		{
			if (session.IsPlayerDead)
			{
				return;
			}

			waveTime += Time.deltaTime;
			while ((pending.Count > 0) && (pending[0].time <= waveTime))
			{
				Vector3 gate = bounds.SpawnGates[nextGate];
				nextGate = (nextGate + 1) % bounds.SpawnGates.Count;
				director.Spawn(pending[0].definition, gate, healthMultiplier);
				pending.RemoveAt(0);
			}

			if ((pending.Count == 0) && (director.Active.Count == 0) && !session.IsWaveCleared)
			{
				session.IsWaveCleared = true;
			}
		}
	}
}
