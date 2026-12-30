using System.Collections.Generic;
using ImpossibleOdds.DependencyInjection;
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Spawns enemies and keeps track of the ones in play.
	///
	/// Each spawned enemy gets a new brain, created and injected from the session's container,
	/// and added to the gameplay runner. When the enemy is done, its brain is removed from the runner,
	/// its event subscriptions are purged, and its model returns to the pool.
	/// </summary>
	[Injectable]
	public class EnemyDirector
	{
		private readonly IReadOnlyDependencyContainer container;
		private readonly List<EnemyBrain> active = new List<EnemyBrain>();

		[Inject]
		private EnemyPool pool = null;
		[Inject]
		private GameplayRunner runner = null;
		[Inject]
		private GameSession session = null;

		/// <summary>
		/// The enemies in play, including those spawning and dying.
		/// </summary>
		public IReadOnlyList<EnemyBrain> Active
		{
			get => active;
		}

		/// <param name="container">The container to create the enemy brains with.</param>
		public EnemyDirector(IReadOnlyDependencyContainer container)
		{
			container.ThrowIfNull(nameof(container));
			this.container = container;
		}

		public EnemyBrain Spawn(EnemyDefinition definition, Vector3 position, float healthMultiplier)
		{
			Quaternion facing = Quaternion.LookRotation(-position.normalized);
			EnemyAgent agent = pool.Get(definition.Model, position, facing);
			agent.ResetView();

			EnemyBrain brain = DependencyInjector.CreateAndInject<EnemyBrain>(container);
			brain.Initialize(definition, agent, definition.Health * session.Profile.EnemyHealth * healthMultiplier, this);
			active.Add(brain);
			runner.AddUpdate(brain);
			return brain;
		}

		public void Release(EnemyBrain brain)
		{
			if (!active.Remove(brain))
			{
				return;
			}

			runner.RemoveUpdate(brain);

			// One line removes every method of the brain from the session's events,
			// without having to list them. See Docs/CoreUtilities.md#delegates--events.
			session.PurgeDelegatesOf(brain);

			pool.Release(brain.Agent);
		}

		public void ReleaseAll()
		{
			for (int i = active.Count - 1; i >= 0; --i)
			{
				Release(active[i]);
			}
		}
	}
}
