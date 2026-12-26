namespace ImpossibleOdds.StateMachines.Tests
{
	using System;
	using System.Collections.Generic;

	public enum TestKey
	{
		A,
		B,
		C,
		D
	}

	/// <summary>
	/// A state that records its calls in a shared log, as "Name.Method".
	/// </summary>
	public class RecordingState : IState
	{
		private readonly string name;
		private readonly List<string> log;

		public Action onEnter = null;
		public Action onExit = null;
		public Action onUpdate = null;

		public RecordingState(string name, List<string> log)
		{
			this.name = name;
			this.log = log;
		}

		public void Enter()
		{
			log.Add(name + ".Enter");
			onEnter?.Invoke();
		}

		public void Exit()
		{
			log.Add(name + ".Exit");
			onExit?.Invoke();
		}

		public void Update()
		{
			log.Add(name + ".Update");
			onUpdate?.Invoke();
		}
	}

	public class TestTransition<TStateKey> : IStateTransition<TStateKey>
	{
		public bool canTrigger = false;

		public event Action<IStateTransition> onTriggered;

		public TStateKey From
		{
			get;
		}

		public TStateKey To
		{
			get;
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
			get => canTrigger;
		}

		public int SubscriberCount
		{
			get => (onTriggered != null) ? onTriggered.GetInvocationList().Length : 0;
		}

		public TestTransition(TStateKey from, TStateKey to)
		{
			From = from;
			To = to;
		}

		public void Trigger()
		{
			onTriggered?.Invoke(this);
		}
	}
}
