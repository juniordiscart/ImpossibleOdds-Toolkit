using System;
using System.Collections.Generic;

namespace ImpossibleOdds.StateMachines
{
#if UNITY_6000_5_OR_NEWER
	// Not reset when entering Play Mode without a domain reload: constant data, the same in every Play session.
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	public class StateMachine<TStateKey> : IStateMachine<TStateKey>
	{
		private static readonly IEqualityComparer<TStateKey> KeyComparer = EqualityComparer<TStateKey>.Default;

		private readonly Dictionary<TStateKey, IState> stateMapping = new Dictionary<TStateKey, IState>();
		private readonly Dictionary<TStateKey, List<IStateTransition<TStateKey>>> transitions = new Dictionary<TStateKey, List<IStateTransition<TStateKey>>>();
		private readonly Queue<TStateKey> pendingMoves = new Queue<TStateKey>();
		private TStateKey currentState = default;
		private bool isStarted = false;
		private bool isMoving = false;

		// Subscribers through the non-generic interface. Kept apart, because delegates of different types can't be combined.
		private Action<object> onStateChangedUntyped = null;
		private Action<IStateTransition> onTransitionTriggeredUntyped = null;

		/// <inheritdoc />
		public event Action<TStateKey> onStateChanged;
		/// <inheritdoc />
		public event Action<IStateTransition<TStateKey>> onTransitionTriggered;

		/// <inheritdoc />
		event Action<object> IStateMachine.onStateChanged
		{
			add => onStateChangedUntyped += value;
			remove => onStateChangedUntyped -= value;
		}

		/// <inheritdoc />
		event Action<IStateTransition> IStateMachine.onTransitionTriggered
		{
			add => onTransitionTriggeredUntyped += value;
			remove => onTransitionTriggeredUntyped -= value;
		}

		/// <inheritdoc />
		public TStateKey CurrentState => currentState;

		/// <inheritdoc />
		object IStateMachine.CurrentState => CurrentState;

		/// <summary>
		/// True once the state machine moved to its first state. It stops being started when its current state is removed.
		/// </summary>
		public bool IsStarted => isStarted;

		/// <inheritdoc />
		public void AddState(TStateKey stateKey, IState state)
		{
			stateKey.ThrowIfNull(nameof(stateKey));
			state.ThrowIfNull(nameof(state));

			if (stateMapping.TryGetValue(stateKey, out IState existingState))
			{
				if (ReferenceEquals(existingState, state))
				{
					return;
				}

				// Replacing the current state: the old state object is left, and the new one is entered.
				if (IsCurrentState(stateKey))
				{
					existingState.Exit();
					stateMapping[stateKey] = state;
					state.Enter();
					return;
				}
			}

			stateMapping[stateKey] = state;
		}

		/// <inheritdoc />
		void IStateMachine.AddState(object stateKey, IState state)
		{
			AddState(ToStateKey(stateKey, nameof(stateKey)), state);
		}

		/// <inheritdoc />
		public void AddStates(IEnumerable<KeyValuePair<TStateKey, IState>> states)
		{
			states.ThrowIfNull(nameof(states));
			foreach (KeyValuePair<TStateKey, IState> state in states)
			{
				AddState(state.Key, state.Value);
			}
		}

		/// <inheritdoc />
		void IStateMachine.AddStates(IEnumerable<KeyValuePair<object, IState>> states)
		{
			states.ThrowIfNull(nameof(states));
			foreach (KeyValuePair<object, IState> state in states)
			{
				AddState(ToStateKey(state.Key, nameof(states)), state.Value);
			}
		}

		/// <inheritdoc />
		public void MoveToState(TStateKey stateKey)
		{
			stateKey.ThrowIfNull(nameof(stateKey));
			ThrowIfStateDoesNotExist(stateKey);

			// A move requested while moving, e.g. from a state's Enter or Exit method, happens after the current move.
			if (isMoving)
			{
				pendingMoves.Enqueue(stateKey);
				return;
			}

			isMoving = true;
			try
			{
				MoveToStateInternal(stateKey);
				while (pendingMoves.Count > 0)
				{
					TStateKey pendingState = pendingMoves.Dequeue();

					// The state may have been removed since the move was requested.
					ThrowIfStateDoesNotExist(pendingState);
					MoveToStateInternal(pendingState);
				}
			}
			finally
			{
				pendingMoves.Clear();
				isMoving = false;
			}
		}

		/// <inheritdoc />
		void IStateMachine.MoveToState(object stateKey)
		{
			MoveToState(ToStateKey(stateKey, nameof(stateKey)));
		}

		/// <inheritdoc />
		public void RemoveState(TStateKey stateKey)
		{
			stateKey.ThrowIfNull(nameof(stateKey));

			if (!stateMapping.TryGetValue(stateKey, out IState state))
			{
				return;
			}

			// Removing the current state leaves the state machine without a state, until it's moved to one again.
			if (IsCurrentState(stateKey))
			{
				isStarted = false;
				currentState = default;
				state.Exit();
			}

			stateMapping.Remove(stateKey);

			// Remove the transitions from and to this state.
			if (transitions.TryGetValue(stateKey, out List<IStateTransition<TStateKey>> outgoingTransitions))
			{
				foreach (IStateTransition<TStateKey> transition in outgoingTransitions)
				{
					transition.onTriggered -= OnTransitionTriggered;
				}

				transitions.Remove(stateKey);
			}

			foreach (List<IStateTransition<TStateKey>> stateTransitions in transitions.Values)
			{
				for (int i = stateTransitions.Count - 1; i >= 0; --i)
				{
					if (KeyComparer.Equals(stateTransitions[i].To, stateKey))
					{
						stateTransitions[i].onTriggered -= OnTransitionTriggered;
						stateTransitions.RemoveAt(i);
					}
				}
			}
		}

		/// <inheritdoc />
		void IStateMachine.RemoveState(object stateKey)
		{
			RemoveState(ToStateKey(stateKey, nameof(stateKey)));
		}

		/// <inheritdoc />
		public void RemoveStates(IEnumerable<TStateKey> stateKeys)
		{
			stateKeys.ThrowIfNull(nameof(stateKeys));
			foreach (TStateKey stateKey in stateKeys)
			{
				RemoveState(stateKey);
			}
		}

		/// <inheritdoc />
		void IStateMachine.RemoveStates(IEnumerable<object> stateKeys)
		{
			stateKeys.ThrowIfNull(nameof(stateKeys));
			foreach (object stateKey in stateKeys)
			{
				RemoveState(ToStateKey(stateKey, nameof(stateKeys)));
			}
		}

		/// <inheritdoc />
		public bool StateExists(TStateKey stateKey)
		{
			stateKey.ThrowIfNull(nameof(stateKey));
			return stateMapping.ContainsKey(stateKey);
		}

		/// <inheritdoc />
		bool IStateMachine.StateExists(object stateKey)
		{
			return StateExists(ToStateKey(stateKey, nameof(stateKey)));
		}

		/// <inheritdoc />
		public IState GetState(TStateKey stateKey)
		{
			stateKey.ThrowIfNull(nameof(stateKey));
			return stateMapping.TryGetValue(stateKey, out IState state) ? state : null;
		}

		/// <inheritdoc />
		IState IStateMachine.GetState(object stateKey)
		{
			return GetState(ToStateKey(stateKey, nameof(stateKey)));
		}

		/// <inheritdoc />
		public void AddTransition(IStateTransition<TStateKey> transition)
		{
			transition.ThrowIfNull(nameof(transition));

			TStateKey from = transition.From;
			TStateKey to = transition.To;
			if (from == null)
			{
				throw new StateMachineException("The transition's origin state is null.");
			}
			else if (to == null)
			{
				throw new StateMachineException("The transition's destination state is null.");
			}
			else if (KeyComparer.Equals(from, to))
			{
				throw new StateMachineException($"The transition's origin state is the same as its destination state ({from}).");
			}
			else if (!StateExists(from))
			{
				throw new StateMachineException($"The transition's origin state ({from}) is not present in this state machine.");
			}
			else if (!StateExists(to))
			{
				throw new StateMachineException($"The transition's destination state ({to}) is not present in this state machine.");
			}

			if (!transitions.TryGetValue(from, out List<IStateTransition<TStateKey>> stateTransitions))
			{
				stateTransitions = new List<IStateTransition<TStateKey>>();
				transitions.Add(from, stateTransitions);
			}

			if (!stateTransitions.Contains(transition))
			{
				stateTransitions.Add(transition);
				transition.onTriggered += OnTransitionTriggered;
			}
		}

		/// <inheritdoc />
		void IStateMachine.AddTransition(IStateTransition transition)
		{
			AddTransition(ToTransition(transition, nameof(transition)));
		}

		/// <inheritdoc />
		public void AddTransitions(IEnumerable<IStateTransition<TStateKey>> transitions)
		{
			transitions.ThrowIfNull(nameof(transitions));
			foreach (IStateTransition<TStateKey> transition in transitions)
			{
				AddTransition(transition);
			}
		}

		/// <inheritdoc />
		void IStateMachine.AddTransitions(IEnumerable<IStateTransition> transitions)
		{
			transitions.ThrowIfNull(nameof(transitions));
			foreach (IStateTransition transition in transitions)
			{
				AddTransition(ToTransition(transition, nameof(transitions)));
			}
		}

		/// <inheritdoc />
		public void RemoveTransition(IStateTransition<TStateKey> transition)
		{
			transition.ThrowIfNull(nameof(transition));

			TStateKey from = transition.From;
			if ((from == null) || !transitions.TryGetValue(from, out List<IStateTransition<TStateKey>> stateTransitions))
			{
				return;
			}

			if (stateTransitions.Remove(transition))
			{
				transition.onTriggered -= OnTransitionTriggered;
			}
		}

		/// <inheritdoc />
		void IStateMachine.RemoveTransition(IStateTransition transition)
		{
			RemoveTransition(ToTransition(transition, nameof(transition)));
		}

		/// <summary>
		/// Updates the current state, and triggers the first of its outgoing transitions that can trigger.
		/// </summary>
		public void Update()
		{
			if (!isStarted)
			{
				return;
			}

			TStateKey updatedState = currentState;
			stateMapping[updatedState].Update();

			// When the state moved the state machine elsewhere during its update, its transitions no longer apply.
			if (!isStarted || !KeyComparer.Equals(currentState, updatedState))
			{
				return;
			}

			if (!transitions.TryGetValue(updatedState, out List<IStateTransition<TStateKey>> stateTransitions))
			{
				return;
			}

			for (int i = 0; i < stateTransitions.Count; ++i)
			{
				IStateTransition<TStateKey> transition = stateTransitions[i];
				if (transition.CanTrigger)
				{
					transition.Trigger();
					break;
				}
			}
		}

		private void MoveToStateInternal(TStateKey stateKey)
		{
			// If the state machine is already in this state, then don't bother.
			if (IsCurrentState(stateKey))
			{
				return;
			}

			if (isStarted)
			{
				stateMapping[currentState].Exit();
			}

			currentState = stateKey;
			isStarted = true;
			stateMapping[stateKey].Enter();

			onStateChanged?.Invoke(stateKey);
			onStateChangedUntyped?.Invoke(stateKey);
		}

		private bool IsCurrentState(TStateKey stateKey)
		{
			return isStarted && KeyComparer.Equals(currentState, stateKey);
		}

		private void ThrowIfStateDoesNotExist(TStateKey stateKey)
		{
			if (!stateMapping.ContainsKey(stateKey))
			{
				throw new KeyNotFoundException($"No state is associated with key {stateKey} in this state machine.");
			}
		}

		private void OnTransitionTriggered(IStateTransition transition)
		{
			if (!(transition is IStateTransition<TStateKey> typedTransition))
			{
				return;
			}

			if (!IsCurrentState(typedTransition.From))
			{
				Log.Warning($"A transition between states {typedTransition.From} and {typedTransition.To} has triggered, but the state machine is not in state {typedTransition.From}. The state machine will not move to state {typedTransition.To}.");
				return;
			}

			onTransitionTriggered?.Invoke(typedTransition);
			onTransitionTriggeredUntyped?.Invoke(typedTransition);
			MoveToState(typedTransition.To);
		}

		private static TStateKey ToStateKey(object stateKey, string argumentName)
		{
			stateKey.ThrowIfNull(argumentName);

			if (stateKey is TStateKey typedStateKey)
			{
				return typedStateKey;
			}

			throw new ArgumentException(
				$"A key of type {stateKey.GetType().Name} can't be used in a state machine with keys of type {typeof(TStateKey).Name}.", argumentName);
		}

		private static IStateTransition<TStateKey> ToTransition(IStateTransition transition, string argumentName)
		{
			transition.ThrowIfNull(argumentName);

			if (transition is IStateTransition<TStateKey> typedTransition)
			{
				return typedTransition;
			}

			throw new ArgumentException(
				$"A transition of type {transition.GetType().Name} can't be used in a state machine with keys of type {typeof(TStateKey).Name}.", argumentName);
		}
	}
}
