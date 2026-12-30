using System;
using ImpossibleOdds.StateMachines;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// A transition between two states, used by both the game flow and the enemies.
	/// With a condition, the state machine triggers it by itself as soon as the condition holds.
	/// Without one, it only triggers when Trigger is called, e.g. from a button.
	/// See Docs/StateMachines.md#transitions.
	/// </summary>
	public class StateTransition<TStateKey> : IStateTransition<TStateKey>
	{
		private readonly TStateKey from;
		private readonly TStateKey to;
		private readonly Func<bool> condition;

		public event Action<IStateTransition> onTriggered;

		public TStateKey From
		{
			get => from;
		}

		public TStateKey To
		{
			get => to;
		}

		object IStateTransition.From
		{
			get => From;
		}

		object IStateTransition.To
		{
			get => To;
		}

		public bool CanTrigger
		{
			get => (condition != null) && condition();
		}

		/// <summary>
		/// Creates a transition that only triggers when Trigger is called.
		/// </summary>
		public StateTransition(TStateKey from, TStateKey to)
			: this(from, to, null)
		{ }

		/// <summary>
		/// Creates a transition that triggers by itself when the condition holds.
		/// </summary>
		public StateTransition(TStateKey from, TStateKey to, Func<bool> condition)
		{
			this.from = from;
			this.to = to;
			this.condition = condition;
		}

		public void Trigger()
		{
			onTriggered.InvokeIfNotNull(this);
		}
	}
}
