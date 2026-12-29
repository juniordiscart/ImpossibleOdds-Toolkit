namespace ImpossibleOdds.StateMachines.Tests
{
	using System;
	using System.Collections.Generic;
	using NUnit.Framework;

	/// <summary>
	/// Tests the non-generic interface, and state machines with reference type keys.
	/// </summary>
	public class StateMachineInterfaceTest
	{
		private List<string> log = null;

		[SetUp]
		public void SetUp()
		{
			log = new List<string>();
		}

		[Test]
		public void OnStateChanged_EnumKeysWithTypedAndUntypedSubscribers_BothAreNotified()
		{
			StateMachine<TestKey> stateMachine = CreateEnumStateMachine();
			IStateMachine untyped = stateMachine;
			List<object> untypedChanges = new List<object>();
			List<TestKey> typedChanges = new List<TestKey>();

			untyped.onStateChanged += untypedChanges.Add;
			stateMachine.onStateChanged += typedChanges.Add;
			stateMachine.MoveToState(TestKey.B);

			CollectionAssert.AreEqual(new object[] { TestKey.B }, untypedChanges);
			CollectionAssert.AreEqual(new[] { TestKey.B }, typedChanges);
		}

		[Test]
		public void OnStateChanged_ReferenceKeysWithUntypedThenTypedSubscriber_BothAreNotified()
		{
			StateMachine<string> stateMachine = CreateStringStateMachine();
			IStateMachine untyped = stateMachine;
			List<object> untypedChanges = new List<object>();
			List<string> typedChanges = new List<string>();

			// Used to throw when combining the delegates, as Action<object> and Action<string> are different types.
			untyped.onStateChanged += untypedChanges.Add;
			stateMachine.onStateChanged += typedChanges.Add;
			stateMachine.MoveToState("b");

			CollectionAssert.AreEqual(new object[] { "b" }, untypedChanges);
			CollectionAssert.AreEqual(new[] { "b" }, typedChanges);
		}

		[Test]
		public void OnStateChanged_UntypedSubscriberRemoved_IsNoLongerNotified()
		{
			StateMachine<TestKey> stateMachine = CreateEnumStateMachine();
			IStateMachine untyped = stateMachine;
			int changes = 0;
			Action<object> listener = k => changes++;

			untyped.onStateChanged += listener;
			untyped.onStateChanged -= listener;
			stateMachine.MoveToState(TestKey.B);

			Assert.AreEqual(0, changes);
		}

		[Test]
		public void OnTransitionTriggered_TypedAndUntypedSubscribers_BothAreNotified()
		{
			StateMachine<TestKey> stateMachine = CreateEnumStateMachine();
			IStateMachine untyped = stateMachine;
			TestTransition<TestKey> transition = new TestTransition<TestKey>(TestKey.A, TestKey.B);
			stateMachine.AddTransition(transition);
			stateMachine.MoveToState(TestKey.A);
			List<IStateTransition> untypedTriggers = new List<IStateTransition>();
			List<IStateTransition<TestKey>> typedTriggers = new List<IStateTransition<TestKey>>();

			untyped.onTransitionTriggered += untypedTriggers.Add;
			stateMachine.onTransitionTriggered += typedTriggers.Add;
			transition.Trigger();

			CollectionAssert.AreEqual(new[] { transition }, untypedTriggers);
			CollectionAssert.AreEqual(new[] { transition }, typedTriggers);
		}

		[Test]
		public void UntypedMethods_EnumKeys_Work()
		{
			IStateMachine stateMachine = new StateMachine<TestKey>();
			RecordingState stateA = new RecordingState("A", log);
			RecordingState stateC = new RecordingState("C", log);

			stateMachine.AddStates(new[]
			{
				new KeyValuePair<object, IState>(TestKey.A, stateA),
				new KeyValuePair<object, IState>(TestKey.B, new RecordingState("B", log)),
			});
			stateMachine.AddState(TestKey.C, stateC);
			stateMachine.AddTransitions(new List<IStateTransition> { new TestTransition<TestKey>(TestKey.A, TestKey.B) });
			TestTransition<TestKey> toC = new TestTransition<TestKey>(TestKey.B, TestKey.C);
			stateMachine.AddTransition(toC);
			stateMachine.RemoveTransition(toC);
			stateMachine.MoveToState(TestKey.A);

			Assert.IsTrue(stateMachine.StateExists(TestKey.B));
			Assert.AreSame(stateA, stateMachine.GetState(TestKey.A));
			Assert.AreEqual(TestKey.A, stateMachine.CurrentState);
			Assert.AreEqual(0, toC.SubscriberCount);

			stateMachine.RemoveStates(new object[] { TestKey.B, TestKey.C });
			Assert.IsFalse(stateMachine.StateExists(TestKey.B));
			Assert.IsFalse(stateMachine.StateExists(TestKey.C));

			stateMachine.RemoveState(TestKey.A);
			Assert.IsFalse(stateMachine.StateExists(TestKey.A));
		}

		[Test]
		public void UntypedMethods_KeyOfWrongType_ThrowArgumentException()
		{
			IStateMachine stateMachine = CreateEnumStateMachine();

			Assert.Throws<ArgumentException>(() => stateMachine.AddState("A", new RecordingState("x", log)));
			Assert.Throws<ArgumentException>(() => stateMachine.AddStates(new[] { new KeyValuePair<object, IState>(1, new RecordingState("x", log)) }));
			Assert.Throws<ArgumentException>(() => stateMachine.MoveToState("A"));
			Assert.Throws<ArgumentException>(() => stateMachine.RemoveState("A"));
			Assert.Throws<ArgumentException>(() => stateMachine.RemoveStates(new object[] { "A" }));
			Assert.Throws<ArgumentException>(() => stateMachine.StateExists("A"));
			Assert.Throws<ArgumentException>(() => stateMachine.GetState("A"));
			Assert.Throws<ArgumentException>(() => stateMachine.AddTransition(new TestTransition<string>("a", "b")));
			Assert.Throws<ArgumentException>(() => stateMachine.AddTransitions(new IStateTransition[] { new TestTransition<string>("a", "b") }));
			Assert.Throws<ArgumentException>(() => stateMachine.RemoveTransition(new TestTransition<string>("a", "b")));
		}

		[Test]
		public void UntypedMethods_NullArguments_ThrowArgumentNullException()
		{
			IStateMachine stateMachine = CreateEnumStateMachine();

			Assert.Throws<ArgumentNullException>(() => stateMachine.AddState(null, new RecordingState("x", log)));
			Assert.Throws<ArgumentNullException>(() => stateMachine.AddStates(null));
			Assert.Throws<ArgumentNullException>(() => stateMachine.AddStates(new[] { new KeyValuePair<object, IState>(null, new RecordingState("x", log)) }));
			Assert.Throws<ArgumentNullException>(() => stateMachine.RemoveStates(null));
			Assert.Throws<ArgumentNullException>(() => stateMachine.AddTransitions(null));
			Assert.Throws<ArgumentNullException>(() => stateMachine.MoveToState(null));
			Assert.Throws<ArgumentNullException>(() => stateMachine.RemoveState(null));
			Assert.Throws<ArgumentNullException>(() => stateMachine.StateExists(null));
			Assert.Throws<ArgumentNullException>(() => stateMachine.GetState(null));
			Assert.Throws<ArgumentNullException>(() => stateMachine.AddTransition(null));
			Assert.Throws<ArgumentNullException>(() => stateMachine.RemoveTransition(null));
		}

		[Test]
		public void ReferenceKeys_BeforeFirstMove_RemoveStateAndTriggerDoNotThrow()
		{
			StateMachine<string> stateMachine = CreateStringStateMachine();
			TestTransition<string> transition = new TestTransition<string>("a", "b");
			stateMachine.AddTransition(transition);

			Assert.DoesNotThrow(transition.Trigger);
			Assert.DoesNotThrow(() => stateMachine.RemoveState("a"));
			Assert.IsFalse(stateMachine.IsStarted);
			CollectionAssert.IsEmpty(log);
		}

		[Test]
		public void AddTransition_ReferenceKeyIsNull_ThrowsStateMachineException()
		{
			StateMachine<string> stateMachine = CreateStringStateMachine();

			Assert.Throws<StateMachineException>(() => stateMachine.AddTransition(new TestTransition<string>(null, "a")));
			Assert.Throws<StateMachineException>(() => stateMachine.AddTransition(new TestTransition<string>("a", null)));
		}

		private StateMachine<TestKey> CreateEnumStateMachine()
		{
			StateMachine<TestKey> stateMachine = new StateMachine<TestKey>();
			stateMachine.AddState(TestKey.A, new RecordingState("A", log));
			stateMachine.AddState(TestKey.B, new RecordingState("B", log));
			return stateMachine;
		}

		private StateMachine<string> CreateStringStateMachine()
		{
			StateMachine<string> stateMachine = new StateMachine<string>();
			stateMachine.AddState("a", new RecordingState("a", log));
			stateMachine.AddState("b", new RecordingState("b", log));
			return stateMachine;
		}
	}
}
