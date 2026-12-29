namespace ImpossibleOdds.StateMachines.Tests
{
	using System.Collections.Generic;
	using NUnit.Framework;

	public class StateMachineTest
	{
		private List<string> log = null;
		private StateMachine<TestKey> stateMachine = null;
		private RecordingState stateA = null;
		private RecordingState stateB = null;
		private RecordingState stateC = null;

		[SetUp]
		public void SetUp()
		{
			log = new List<string>();
			stateMachine = new StateMachine<TestKey>();
			stateA = new RecordingState("A", log);
			stateB = new RecordingState("B", log);
			stateC = new RecordingState("C", log);
			stateMachine.AddState(TestKey.A, stateA);
			stateMachine.AddState(TestKey.B, stateB);
			stateMachine.AddState(TestKey.C, stateC);
		}

		[Test]
		public void MoveToState_FirstMove_OnlyEntersTheState()
		{
			// A is the default key: it must not be exited, as it was never entered.
			stateMachine.MoveToState(TestKey.B);

			CollectionAssert.AreEqual(new[] { "B.Enter" }, log);
			Assert.IsTrue(stateMachine.IsStarted);
			Assert.AreEqual(TestKey.B, stateMachine.CurrentState);
		}

		[Test]
		public void MoveToState_OtherState_ExitsThenEntersThenNotifies()
		{
			stateMachine.MoveToState(TestKey.A);
			log.Clear();
			TestKey currentStateDuringEnter = TestKey.D;
			stateB.onEnter = () => currentStateDuringEnter = stateMachine.CurrentState;
			stateMachine.onStateChanged += k => log.Add($"Changed.{k}");

			stateMachine.MoveToState(TestKey.B);

			// The new state is already the current state while it's entered, and listeners are notified last.
			CollectionAssert.AreEqual(new[] { "A.Exit", "B.Enter", "Changed.B" }, log);
			Assert.AreEqual(TestKey.B, currentStateDuringEnter);
			Assert.AreEqual(TestKey.B, stateMachine.CurrentState);
		}

		[Test]
		public void MoveToState_CurrentState_DoesNothing()
		{
			stateMachine.MoveToState(TestKey.A);
			log.Clear();
			int changes = 0;
			stateMachine.onStateChanged += k => changes++;

			stateMachine.MoveToState(TestKey.A);

			CollectionAssert.IsEmpty(log);
			Assert.AreEqual(0, changes);
		}

		[Test]
		public void MoveToState_UnknownState_ThrowsKeyNotFoundException()
		{
			Assert.Throws<KeyNotFoundException>(() => stateMachine.MoveToState(TestKey.D));
		}

		[Test]
		public void MoveToState_RequestedFromEnter_HappensAfterTheCurrentMoveInOrder()
		{
			List<TestKey> changes = new List<TestKey>();
			stateMachine.MoveToState(TestKey.A);
			log.Clear();
			stateMachine.onStateChanged += changes.Add;
			stateB.onEnter = () => stateMachine.MoveToState(TestKey.C);

			stateMachine.MoveToState(TestKey.B);

			CollectionAssert.AreEqual(new[] { "A.Exit", "B.Enter", "B.Exit", "C.Enter" }, log);
			CollectionAssert.AreEqual(new[] { TestKey.B, TestKey.C }, changes);
			Assert.AreEqual(TestKey.C, stateMachine.CurrentState);
		}

		[Test]
		public void MoveToState_RequestedFromExit_EachStateIsExitedOnce()
		{
			stateMachine.MoveToState(TestKey.A);
			log.Clear();

			// Request the move only once: without queueing, every nested Exit would request it again and recurse without end.
			bool requested = false;
			stateA.onExit = () =>
			{
				if (!requested)
				{
					requested = true;
					stateMachine.MoveToState(TestKey.C);
				}
			};

			stateMachine.MoveToState(TestKey.B);

			CollectionAssert.AreEqual(new[] { "A.Exit", "B.Enter", "B.Exit", "C.Enter" }, log);
			Assert.AreEqual(TestKey.C, stateMachine.CurrentState);
		}

		[Test]
		public void MoveToState_RequestedFromListener_HappensAfterTheCurrentMove()
		{
			List<TestKey> changes = new List<TestKey>();
			stateMachine.onStateChanged += changes.Add;
			stateMachine.onStateChanged += k =>
			{
				if (k == TestKey.A)
				{
					stateMachine.MoveToState(TestKey.B);
				}
			};

			stateMachine.MoveToState(TestKey.A);

			CollectionAssert.AreEqual(new[] { "A.Enter", "A.Exit", "B.Enter" }, log);
			CollectionAssert.AreEqual(new[] { TestKey.A, TestKey.B }, changes);
		}

		[Test]
		public void MoveToState_EnterThrows_StateMachineCanStillMove()
		{
			stateA.onEnter = () => throw new System.InvalidOperationException();
			Assert.Throws<System.InvalidOperationException>(() => stateMachine.MoveToState(TestKey.A));
			log.Clear();

			stateMachine.MoveToState(TestKey.B);

			CollectionAssert.AreEqual(new[] { "A.Exit", "B.Enter" }, log);
		}

		[Test]
		public void RemoveState_CurrentState_ExitsAndStopsTheStateMachine()
		{
			stateMachine.MoveToState(TestKey.A);
			log.Clear();

			stateMachine.RemoveState(TestKey.A);
			stateMachine.Update();

			CollectionAssert.AreEqual(new[] { "A.Exit" }, log);
			Assert.IsFalse(stateMachine.IsStarted);
			Assert.IsFalse(stateMachine.StateExists(TestKey.A));
			Assert.IsNull(stateMachine.GetState(TestKey.A));
		}

		[Test]
		public void RemoveState_CurrentStateThenReadded_MovingToItEntersTheNewState()
		{
			stateMachine.MoveToState(TestKey.A);
			stateMachine.RemoveState(TestKey.A);
			RecordingState newStateA = new RecordingState("A2", log);
			stateMachine.AddState(TestKey.A, newStateA);
			log.Clear();

			stateMachine.MoveToState(TestKey.A);
			stateMachine.Update();

			CollectionAssert.AreEqual(new[] { "A2.Enter", "A2.Update" }, log);
		}

		[TestCase(TestKey.B)]
		[TestCase(TestKey.D)] // Not present.
		public void RemoveState_OtherState_CurrentStateIsUntouched(TestKey removed)
		{
			stateMachine.MoveToState(TestKey.A);
			log.Clear();

			stateMachine.RemoveState(removed);
			stateMachine.Update();

			CollectionAssert.AreEqual(new[] { "A.Update" }, log);
			Assert.IsTrue(stateMachine.IsStarted);
			Assert.AreEqual(TestKey.A, stateMachine.CurrentState);
			Assert.IsFalse(stateMachine.StateExists(removed));
		}

		[Test]
		public void RemoveState_StateHasTransitions_TransitionsAreUnsubscribed()
		{
			TestTransition<TestKey> toB = new TestTransition<TestKey>(TestKey.A, TestKey.B);
			TestTransition<TestKey> fromB = new TestTransition<TestKey>(TestKey.B, TestKey.C);
			stateMachine.AddTransition(toB);
			stateMachine.AddTransition(fromB);

			stateMachine.RemoveState(TestKey.B);

			Assert.AreEqual(0, toB.SubscriberCount);
			Assert.AreEqual(0, fromB.SubscriberCount);
		}

		[Test]
		public void RemoveState_TransitionReaddedAfterwards_TriggersOnce()
		{
			TestTransition<TestKey> toB = new TestTransition<TestKey>(TestKey.A, TestKey.B);
			stateMachine.AddTransition(toB);
			stateMachine.RemoveState(TestKey.B);
			stateMachine.AddState(TestKey.B, stateB);
			stateMachine.AddTransition(toB);
			stateMachine.MoveToState(TestKey.A);
			int triggered = 0;
			stateMachine.onTransitionTriggered += t => triggered++;

			toB.Trigger();

			Assert.AreEqual(1, toB.SubscriberCount);
			Assert.AreEqual(1, triggered);
			Assert.AreEqual(TestKey.B, stateMachine.CurrentState);
		}

		[Test]
		public void AddState_ReplacesCurrentState_ExitsOldAndEntersNew()
		{
			stateMachine.MoveToState(TestKey.A);
			log.Clear();
			RecordingState newStateA = new RecordingState("A2", log);

			stateMachine.AddState(TestKey.A, newStateA);
			stateMachine.Update();

			CollectionAssert.AreEqual(new[] { "A.Exit", "A2.Enter", "A2.Update" }, log);
			Assert.AreSame(newStateA, stateMachine.GetState(TestKey.A));
		}

		[Test]
		public void AddState_ReplacesOtherState_NoCallsUntilMovedToIt()
		{
			stateMachine.MoveToState(TestKey.A);
			log.Clear();
			RecordingState newStateB = new RecordingState("B2", log);

			stateMachine.AddState(TestKey.B, newStateB);
			CollectionAssert.IsEmpty(log);

			stateMachine.MoveToState(TestKey.B);

			CollectionAssert.AreEqual(new[] { "A.Exit", "B2.Enter" }, log);
			Assert.AreSame(newStateB, stateMachine.GetState(TestKey.B));
		}

		[Test]
		public void AddState_SameStateAgain_DoesNothing()
		{
			stateMachine.MoveToState(TestKey.A);
			log.Clear();

			stateMachine.AddState(TestKey.A, stateA);

			CollectionAssert.IsEmpty(log);
		}

		[Test]
		public void Update_NotStarted_DoesNothing()
		{
			Assert.IsFalse(stateMachine.IsStarted);

			stateMachine.Update();

			CollectionAssert.IsEmpty(log);
		}

		[Test]
		public void Update_TransitionCanTrigger_MovesToItsDestination()
		{
			TestTransition<TestKey> blocked = new TestTransition<TestKey>(TestKey.A, TestKey.C);
			TestTransition<TestKey> open = new TestTransition<TestKey>(TestKey.A, TestKey.B) { canTrigger = true };
			stateMachine.AddTransition(blocked);
			stateMachine.AddTransition(open);
			stateMachine.MoveToState(TestKey.A);
			List<IStateTransition<TestKey>> triggered = new List<IStateTransition<TestKey>>();
			stateMachine.onTransitionTriggered += triggered.Add;
			stateMachine.onTransitionTriggered += t => log.Add("Triggered");
			log.Clear();

			stateMachine.Update();

			// The state is updated first, and the transition event is raised before the move.
			CollectionAssert.AreEqual(new[] { "A.Update", "Triggered", "A.Exit", "B.Enter" }, log);
			CollectionAssert.AreEqual(new[] { open }, triggered);
		}

		[Test]
		public void Update_SeveralTransitionsCanTrigger_FirstAddedWins()
		{
			TestTransition<TestKey> first = new TestTransition<TestKey>(TestKey.A, TestKey.C) { canTrigger = true };
			TestTransition<TestKey> second = new TestTransition<TestKey>(TestKey.A, TestKey.B) { canTrigger = true };
			TestTransition<TestKey> next = new TestTransition<TestKey>(TestKey.C, TestKey.B) { canTrigger = true };
			stateMachine.AddTransition(first);
			stateMachine.AddTransition(second);
			stateMachine.AddTransition(next);
			stateMachine.MoveToState(TestKey.A);
			List<IStateTransition<TestKey>> triggered = new List<IStateTransition<TestKey>>();
			stateMachine.onTransitionTriggered += triggered.Add;

			stateMachine.Update();

			// Only one transition per update: the destination's own transitions wait for the next update.
			CollectionAssert.AreEqual(new[] { first }, triggered);
			Assert.AreEqual(TestKey.C, stateMachine.CurrentState);
		}

		[Test]
		public void Update_StateMovesDuringItsUpdate_ItsTransitionsAreSkipped()
		{
			TestTransition<TestKey> toC = new TestTransition<TestKey>(TestKey.A, TestKey.C) { canTrigger = true };
			stateMachine.AddTransition(toC);
			stateMachine.MoveToState(TestKey.A);
			stateA.onUpdate = () => stateMachine.MoveToState(TestKey.B);
			log.Clear();

			stateMachine.Update();

			CollectionAssert.AreEqual(new[] { "A.Update", "A.Exit", "B.Enter" }, log);
			Assert.AreEqual(TestKey.B, stateMachine.CurrentState);
		}

		[Test]
		public void TransitionTriggered_NotInOriginState_DoesNotMove()
		{
			TestTransition<TestKey> fromB = new TestTransition<TestKey>(TestKey.B, TestKey.C);
			stateMachine.AddTransition(fromB);
			stateMachine.MoveToState(TestKey.A);
			log.Clear();

			fromB.Trigger();

			CollectionAssert.IsEmpty(log);
			Assert.AreEqual(TestKey.A, stateMachine.CurrentState);
		}

		[Test]
		public void TransitionTriggered_NotStarted_DoesNotMove()
		{
			// A is the default key, so before the first move the state machine must not consider itself in A.
			TestTransition<TestKey> fromA = new TestTransition<TestKey>(TestKey.A, TestKey.B);
			stateMachine.AddTransition(fromA);

			fromA.Trigger();

			CollectionAssert.IsEmpty(log);
			Assert.IsFalse(stateMachine.IsStarted);
		}

		[Test]
		public void AddTransition_SameTransitionTwice_SubscribesOnce()
		{
			TestTransition<TestKey> transition = new TestTransition<TestKey>(TestKey.A, TestKey.B);

			stateMachine.AddTransition(transition);
			stateMachine.AddTransition(transition);

			Assert.AreEqual(1, transition.SubscriberCount);
		}

		[TestCase(TestKey.A, TestKey.A)] // Same origin and destination.
		[TestCase(TestKey.D, TestKey.A)] // Origin not present.
		[TestCase(TestKey.A, TestKey.D)] // Destination not present.
		public void AddTransition_InvalidTransition_ThrowsStateMachineException(TestKey from, TestKey to)
		{
			TestTransition<TestKey> transition = new TestTransition<TestKey>(from, to);

			Assert.Throws<StateMachineException>(() => stateMachine.AddTransition(transition));
			Assert.AreEqual(0, transition.SubscriberCount);
		}

		[Test]
		public void RemoveTransition_TransitionIsUnsubscribedAndNoLongerTriggers()
		{
			TestTransition<TestKey> transition = new TestTransition<TestKey>(TestKey.A, TestKey.B) { canTrigger = true };
			stateMachine.AddTransition(transition);
			stateMachine.MoveToState(TestKey.A);

			stateMachine.RemoveTransition(transition);
			stateMachine.Update();

			Assert.AreEqual(0, transition.SubscriberCount);
			Assert.AreEqual(TestKey.A, stateMachine.CurrentState);
		}
	}
}
