using ImpossibleOdds.StateMachines;
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The keys of an enemy's state machine. Every enemy has a small state machine of its own.
	/// See Docs/StateMachines.md#states.
	/// </summary>
	public enum EnemyState
	{
		Spawning,
		Active,
		Stunned,
		Dying,
		Celebrating
	}

	/// <summary>
	/// Base class of the enemy states: each state belongs to one enemy's brain.
	/// </summary>
	public abstract class EnemyStateBase : IState
	{
		protected readonly EnemyBrain brain;

		protected float TimeInState
		{
			get;
			private set;
		}

		protected EnemyStateBase(EnemyBrain brain)
		{
			this.brain = brain;
		}

		public virtual void Enter()
		{
			TimeInState = 0f;
		}

		public virtual void Exit()
		{ }

		public void Update()
		{
			TimeInState += Time.deltaTime;
			Tick(Time.deltaTime);
		}

		protected abstract void Tick(float deltaTime);
	}

	/// <summary>
	/// The enemy grows out of the spawn gate. It can't be hit and doesn't hurt yet.
	/// </summary>
	public class EnemySpawningState : EnemyStateBase
	{
		private const float Duration = 0.6f;

		public bool IsDone
		{
			get => TimeInState >= Duration;
		}

		public EnemySpawningState(EnemyBrain brain)
			: base(brain)
		{ }

		public override void Enter()
		{
			base.Enter();
			brain.Agent.SetScale(0.01f);
		}

		public override void Exit()
		{
			brain.Agent.SetScale(1f);
		}

		protected override void Tick(float deltaTime)
		{
			brain.Agent.SetScale(Mathf.SmoothStep(0.01f, 1f, TimeInState / Duration));
		}
	}

	/// <summary>
	/// The enemy does what its behaviour from the configuration tells it to.
	/// </summary>
	public class EnemyActiveState : EnemyStateBase
	{
		public EnemyActiveState(EnemyBrain brain)
			: base(brain)
		{ }

		protected override void Tick(float deltaTime)
		{
			brain.Behaviour.Tick(brain, deltaTime);
			brain.CheckPlayerContact();
		}
	}

	/// <summary>
	/// A short pause after being hit, so hits feel like they land.
	/// </summary>
	public class EnemyStunnedState : EnemyStateBase
	{
		private const float Duration = 0.12f;

		public bool IsDone
		{
			get => TimeInState >= Duration;
		}

		public EnemyStunnedState(EnemyBrain brain)
			: base(brain)
		{ }

		protected override void Tick(float deltaTime)
		{ }
	}

	/// <summary>
	/// The enemy shrinks away, then returns to its pool.
	/// </summary>
	public class EnemyDyingState : EnemyStateBase
	{
		private const float Duration = 0.25f;

		public EnemyDyingState(EnemyBrain brain)
			: base(brain)
		{ }

		protected override void Tick(float deltaTime)
		{
			float progress = TimeInState / Duration;
			brain.Agent.SetScale(1f - Mathf.Clamp01(progress));
			brain.Agent.transform.Rotate(0f, 720f * deltaTime, 0f);

			if (progress >= 1f)
			{
				brain.Despawn();
			}
		}
	}

	/// <summary>
	/// The player is dead: the enemy spins on the spot.
	/// </summary>
	public class EnemyCelebratingState : EnemyStateBase
	{
		public EnemyCelebratingState(EnemyBrain brain)
			: base(brain)
		{ }

		public override void Enter()
		{
			base.Enter();
			brain.Agent.SetScale(1f);
		}

		protected override void Tick(float deltaTime)
		{
			brain.Agent.transform.Rotate(0f, 360f * deltaTime, 0f);
		}
	}
}
