using ImpossibleOdds.DependencyInjection;
using ImpossibleOdds.Runnables;
using ImpossibleOdds.StateMachines;
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Decides what one enemy does. Every enemy has its own small state machine:
	///
	/// Spawning → Active ⇄ Stunned, any of them → Dying, and Celebrating once the player is dead.
	///
	/// The brain is a runnable of its own on the gameplay runner, created and injected when the enemy spawns.
	/// See Docs/StateMachines.md and Docs/Runnables.md.
	/// </summary>
	[Injectable]
	public class EnemyBrain : IRunnable
	{
		[Inject]
		private PlayerController player = null;
		[Inject]
		private ProjectileSystem projectiles = null;
		[Inject]
		private ArenaBounds bounds = null;
		[Inject]
		private GameSession session = null;
		[Inject]
		private ScoreService score = null;
		[Inject]
		private IAudioService audio = null;

		private readonly StateMachine<EnemyState> stateMachine = new StateMachine<EnemyState>();
		private readonly StateTransition<EnemyState> stun = new StateTransition<EnemyState>(EnemyState.Active, EnemyState.Stunned);
		private readonly StateTransition<EnemyState> dieWhileActive = new StateTransition<EnemyState>(EnemyState.Active, EnemyState.Dying);
		private readonly StateTransition<EnemyState> dieWhileStunned = new StateTransition<EnemyState>(EnemyState.Stunned, EnemyState.Dying);
		private readonly StateTransition<EnemyState> celebrateWhileActive = new StateTransition<EnemyState>(EnemyState.Active, EnemyState.Celebrating);
		private readonly StateTransition<EnemyState> celebrateWhileStunned = new StateTransition<EnemyState>(EnemyState.Stunned, EnemyState.Celebrating);

		private EnemyDirector director = null;

		public EnemyDefinition Definition
		{
			get;
			private set;
		}

		public EnemyAgent Agent
		{
			get;
			private set;
		}

		public IEnemyBehaviour Behaviour
		{
			get;
			private set;
		}

		public float Health
		{
			get;
			private set;
		}

		public float ContactDamage
		{
			get;
			private set;
		}

		public EnemyState State
		{
			get => stateMachine.CurrentState;
		}

		/// <summary>
		/// The state machine through its non-generic interface, for debugging tools.
		/// </summary>
		public IStateMachine StateMachine
		{
			get => stateMachine;
		}

		public bool CanBeHit
		{
			get => (State == EnemyState.Active) || (State == EnemyState.Stunned);
		}

		public Vector3 Position
		{
			get => Agent.transform.position;
		}

		public Vector3 Forward
		{
			get => Agent.transform.forward;
		}

		public float Radius
		{
			get => Agent.Radius;
		}

		public PlayerController Player
		{
			get => player;
		}

		public ProjectileSystem Projectiles
		{
			get => projectiles;
		}

		/// <summary>
		/// Damage dealt by this enemy's projectiles and contact, scaled by the difficulty.
		/// </summary>
		public float DamageMultiplier
		{
			get => session.Profile.EnemyDamage;
		}

		/// <summary>
		/// Prepares the brain for a newly spawned enemy.
		/// </summary>
		public void Initialize(EnemyDefinition definition, EnemyAgent agent, float health, EnemyDirector director)
		{
			Definition = definition;
			Agent = agent;
			Health = health;
			ContactDamage = definition.ContactDamage * session.Profile.EnemyDamage;
			Behaviour = definition.Behaviour.CreateBehaviour();
			this.director = director;

			stateMachine.AddState(EnemyState.Spawning, new EnemySpawningState(this));
			EnemyActiveState active = new EnemyActiveState(this);
			stateMachine.AddState(EnemyState.Active, active);
			EnemyStunnedState stunned = new EnemyStunnedState(this);
			stateMachine.AddState(EnemyState.Stunned, stunned);
			stateMachine.AddState(EnemyState.Dying, new EnemyDyingState(this));
			stateMachine.AddState(EnemyState.Celebrating, new EnemyCelebratingState(this));

			EnemySpawningState spawning = (EnemySpawningState)stateMachine.GetState(EnemyState.Spawning);
			stateMachine.AddTransition(new StateTransition<EnemyState>(EnemyState.Spawning, EnemyState.Active, () => spawning.IsDone));
			stateMachine.AddTransition(new StateTransition<EnemyState>(EnemyState.Stunned, EnemyState.Active, () => stunned.IsDone));
			stateMachine.AddTransitions(new IStateTransition<EnemyState>[] { stun, dieWhileActive, dieWhileStunned, celebrateWhileActive, celebrateWhileStunned });

			// When the player dies, every enemy celebrates. The director removes this subscription when the
			// enemy is released, with PurgeDelegatesOf. See Docs/CoreUtilities.md#delegates--events.
			session.onPlayerDied += OnPlayerDied;

			stateMachine.MoveToState(session.IsPlayerDead ? EnemyState.Celebrating : EnemyState.Spawning);
		}

		public void Update()
		{
			Agent.Tick(Time.deltaTime);
			stateMachine.Update();
		}

		/// <summary>
		/// Damages the enemy and pushes it back.
		/// </summary>
		public void TakeHit(float damage, Vector3 knockback)
		{
			if (!CanBeHit)
			{
				return;
			}

			Health -= damage;
			Agent.Flash();
			Move(knockback);

			if (Health <= 0f)
			{
				score.RegisterKill(Definition.Score);
				audio.Play(SoundEffect.EnemyDestroyed);
				TriggerFromCurrentState(dieWhileActive, dieWhileStunned);
			}
			else
			{
				audio.Play(SoundEffect.EnemyHit);
				TriggerFromCurrentState(stun);
			}
		}

		/// <summary>
		/// Moves the enemy, keeping it inside the arena.
		/// </summary>
		public void Move(Vector3 offset)
		{
			Agent.transform.position = bounds.Clamp(Agent.transform.position + offset, Radius);
		}

		/// <summary>
		/// Turns towards a direction on the ground plane, at most maxDegrees.
		/// </summary>
		public void TurnTowards(Vector3 direction, float maxDegrees)
		{
			direction.y = 0f;
			if (direction.sqrMagnitude > 0.0001f)
			{
				Agent.transform.rotation = Quaternion.RotateTowards(Agent.transform.rotation, Quaternion.LookRotation(direction), maxDegrees);
			}
		}

		/// <summary>
		/// Damages the player when touching it, and bounces off.
		/// </summary>
		public void CheckPlayerContact()
		{
			if (!player.IsAlive)
			{
				return;
			}

			Vector3 offset = Position - player.Position;
			offset.y = 0f;
			float reach = Radius + player.Radius;
			if (offset.sqrMagnitude > (reach * reach))
			{
				return;
			}

			if (player.TakeDamage(ContactDamage))
			{
				Move(offset.normalized * 1.5f);
				TriggerFromCurrentState(stun);
			}
		}

		/// <summary>
		/// Called by the dying state once its animation is done.
		/// </summary>
		public void Despawn()
		{
			director.Release(this);
		}

		private void OnPlayerDied()
		{
			TriggerFromCurrentState(celebrateWhileActive, celebrateWhileStunned);
		}

		/// <summary>
		/// Triggers the transition that leaves from the current state, if any. Triggering a transition from
		/// another state is ignored by the state machine, but it logs a warning, as it's usually a mistake.
		/// </summary>
		private void TriggerFromCurrentState(params StateTransition<EnemyState>[] transitions)
		{
			foreach (StateTransition<EnemyState> transition in transitions)
			{
				if (transition.From == State)
				{
					transition.Trigger();
					return;
				}
			}
		}
	}
}
