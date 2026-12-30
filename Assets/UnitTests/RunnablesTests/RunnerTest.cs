namespace ImpossibleOdds.Runnables.Tests
{
	using System;
	using System.Collections;
	using System.Text.RegularExpressions;
	using NUnit.Framework;
	using UnityEngine;
	using UnityEngine.TestTools;

	public class RunnerTest
	{
		/// <summary>
		/// The kinds of update a runner passes on.
		/// </summary>
		public enum Phase
		{
			Update,
			FixedUpdate,
			LateUpdate
		}

		private GameObject runnerObject = null;
		private ManualRunner runner = null;

		[SetUp]
		public void SetUp()
		{
			runnerObject = new GameObject(nameof(RunnerTest));
			runner = runnerObject.AddComponent<ManualRunner>();
			// Unity doesn't tick a disabled component, so only the test drives the updates.
			runner.enabled = false;
		}

		[TearDown]
		public void TearDown()
		{
			if (runnerObject != null)
			{
				UnityEngine.Object.DestroyImmediate(runnerObject);
			}
		}

		[UnityTest]
		public IEnumerator EnabledRunner_InPlayerLoop_PassesEachKindOfUpdateOn()
		{
			CallbackRunnable runnable = new CallbackRunnable();
			runner.AddForAllUpdates(runnable);
			runner.enabled = true;

			yield return new WaitForFixedUpdate();
			yield return null;
			yield return null;

			Assert.Greater(runnable.GetCount(Phase.Update), 0);
			Assert.Greater(runnable.GetCount(Phase.FixedUpdate), 0);
			Assert.Greater(runnable.GetCount(Phase.LateUpdate), 0);
		}

		[Test]
		public void AddAndRemove_SinglePhase_OnlyThatPhaseIsCalled([Values] Phase phase)
		{
			CallbackRunnable runnable = new CallbackRunnable();

			Add(phase, runnable);
			TickAll();
			AssertCounts(runnable, phase, 1, 0);

			Remove(phase, runnable);
			TickAll();
			AssertCounts(runnable, phase, 1, 0);
		}

		[Test]
		public void AddForAllUpdatesAndRemoveFromAllUpdates_RunnableImplementsSomePhases_OnlyThosePhasesAreAffected()
		{
			UpdateAndLateRunnable runnable = new UpdateAndLateRunnable();

			runner.AddForAllUpdates(runnable);
			TickAll();
			Assert.AreEqual(1, runnable.UpdateCount);
			Assert.AreEqual(1, runnable.LateUpdateCount);

			runner.RemoveFromAllUpdates(runnable);
			TickAll();
			Assert.AreEqual(1, runnable.UpdateCount);
			Assert.AreEqual(1, runnable.LateUpdateCount);
		}

		[Test]
		public void AddUpdate_SameRunnableTwice_RunsOncePerUpdate()
		{
			CallbackRunnable runnable = new CallbackRunnable();
			runner.AddUpdate(runnable);
			runner.AddUpdate(runnable);

			runner.TickUpdate();

			Assert.AreEqual(1, runnable.GetCount(Phase.Update));
		}

		[Test]
		public void Tick_RunnableRemovesItself_OthersStillRunAndItIsNotCalledAgain([Values] Phase phase)
		{
			CallbackRunnable first = new CallbackRunnable();
			CallbackRunnable second = new CallbackRunnable();
			first.SetCallback(phase, () => Remove(phase, first));
			Add(phase, first);
			Add(phase, second);

			Tick(phase);
			Assert.AreEqual(1, first.GetCount(phase));
			Assert.AreEqual(1, second.GetCount(phase));

			Tick(phase);
			Assert.AreEqual(1, first.GetCount(phase));
			Assert.AreEqual(2, second.GetCount(phase));
		}

		[Test]
		public void Update_RunnableRemovesLaterRunnable_LaterRunnableIsNotCalled()
		{
			CallbackRunnable first = new CallbackRunnable();
			CallbackRunnable second = new CallbackRunnable();
			first.SetCallback(Phase.Update, () => runner.RemoveUpdate(second));
			runner.AddUpdate(first);
			runner.AddUpdate(second);

			runner.TickUpdate();

			Assert.AreEqual(1, first.GetCount(Phase.Update));
			Assert.AreEqual(0, second.GetCount(Phase.Update));
		}

		[Test]
		public void Update_RunnableAddsRunnable_AddedRunnableRunsFromNextUpdate()
		{
			CallbackRunnable first = new CallbackRunnable();
			CallbackRunnable added = new CallbackRunnable();
			first.SetCallback(Phase.Update, () => runner.AddUpdate(added));
			runner.AddUpdate(first);

			runner.TickUpdate();
			Assert.AreEqual(0, added.GetCount(Phase.Update));

			runner.TickUpdate();
			Assert.AreEqual(1, added.GetCount(Phase.Update));
		}

		[Test]
		public void Update_RunnableRemovesAndReaddsItself_RunsOncePerUpdate()
		{
			CallbackRunnable runnable = new CallbackRunnable();
			runnable.SetCallback(Phase.Update, () =>
			{
				runner.RemoveUpdate(runnable);
				runner.AddUpdate(runnable);
			});
			runner.AddUpdate(runnable);

			runner.TickUpdate();
			runner.TickUpdate();
			runner.TickUpdate();

			Assert.AreEqual(3, runnable.GetCount(Phase.Update));
		}

		[Test]
		public void Update_RunnableThrows_ExceptionIsLoggedAndOthersStillRun()
		{
			CallbackRunnable throwing = new CallbackRunnable();
			CallbackRunnable other = new CallbackRunnable();
			throwing.SetCallback(Phase.Update, () => throw new InvalidOperationException("Runnable failure."));
			runner.AddUpdate(throwing);
			runner.AddUpdate(other);

			LogAssert.Expect(LogType.Exception, new Regex("Runnable failure"));
			runner.TickUpdate();

			Assert.AreEqual(1, other.GetCount(Phase.Update));
		}

		[Test]
		public void Add_RunnerIsDestroyed_ThrowsRunnablesException()
		{
			UnityEngine.Object.DestroyImmediate(runnerObject);
			CallbackRunnable runnable = new CallbackRunnable();

			Assert.Throws<RunnablesException>(() => runner.AddUpdate(runnable));
			Assert.Throws<RunnablesException>(() => runner.AddFixedUpdate(runnable));
			Assert.Throws<RunnablesException>(() => runner.AddLateUpdate(runnable));
		}

		[Test]
		public void RemoveFromAllUpdates_RunnerIsDestroyed_DoesNotThrow()
		{
			CallbackRunnable runnable = new CallbackRunnable();
			runner.AddForAllUpdates(runnable);
			UnityEngine.Object.DestroyImmediate(runnerObject);

			Assert.DoesNotThrow(() => runner.RemoveFromAllUpdates(runnable));
		}

		[Test]
		public void Count_FollowsAddAndRemove_OnlyForThatPhase([Values] Phase phase)
		{
			CallbackRunnable first = new CallbackRunnable();
			CallbackRunnable second = new CallbackRunnable();
			AssertPhaseCounts(0, 0, 0);

			Add(phase, first);
			Add(phase, second);
			Add(phase, first);
			Assert.AreEqual(2, Count(phase));
			Assert.AreEqual(2, runner.UpdateCount + runner.FixedUpdateCount + runner.LateUpdateCount);

			Remove(phase, first);
			Remove(phase, first);
			Assert.AreEqual(1, Count(phase));

			Remove(phase, second);
			AssertPhaseCounts(0, 0, 0);
		}

		[Test]
		public void Count_AddForAllUpdates_CountsEachImplementedPhase()
		{
			runner.AddForAllUpdates(new UpdateAndLateRunnable());

			AssertPhaseCounts(1, 0, 1);
		}

		[Test]
		public void Count_RunnableRemovedDuringUpdate_IsNotCountedAnymore([Values] Phase phase)
		{
			CallbackRunnable first = new CallbackRunnable();
			CallbackRunnable second = new CallbackRunnable();
			int countSeenDuringUpdate = -1;
			first.SetCallback(phase, () =>
			{
				Remove(phase, first);
				countSeenDuringUpdate = Count(phase);
			});
			Add(phase, first);
			Add(phase, second);

			Tick(phase);

			Assert.AreEqual(1, countSeenDuringUpdate);
			Assert.AreEqual(1, Count(phase));
		}

		[Test]
		public void Count_RunnableAddedDuringUpdate_IsCountedRightAway()
		{
			CallbackRunnable first = new CallbackRunnable();
			CallbackRunnable added = new CallbackRunnable();
			int countSeenDuringUpdate = -1;
			first.SetCallback(Phase.Update, () =>
			{
				runner.AddUpdate(added);
				countSeenDuringUpdate = runner.UpdateCount;
			});
			runner.AddUpdate(first);

			runner.TickUpdate();

			Assert.AreEqual(2, countSeenDuringUpdate);
			Assert.AreEqual(2, runner.UpdateCount);
		}

		[Test]
		public void Count_RunnableRemovedAndAddedAgainDuringUpdate_IsCountedOnce()
		{
			CallbackRunnable first = new CallbackRunnable();
			first.SetCallback(Phase.Update, () =>
			{
				runner.RemoveUpdate(first);
				runner.AddUpdate(first);
			});
			runner.AddUpdate(first);

			runner.TickUpdate();
			runner.TickUpdate();

			Assert.AreEqual(1, runner.UpdateCount);
			Assert.AreEqual(2, first.GetCount(Phase.Update));
		}

		private int Count(Phase phase)
		{
			switch (phase)
			{
				case Phase.Update:
					return runner.UpdateCount;
				case Phase.FixedUpdate:
					return runner.FixedUpdateCount;
				case Phase.LateUpdate:
					return runner.LateUpdateCount;
				default:
					throw new ArgumentOutOfRangeException(nameof(phase), phase, null);
			}
		}

		private void AssertPhaseCounts(int update, int fixedUpdate, int lateUpdate)
		{
			Assert.AreEqual(update, runner.UpdateCount, "Update");
			Assert.AreEqual(fixedUpdate, runner.FixedUpdateCount, "FixedUpdate");
			Assert.AreEqual(lateUpdate, runner.LateUpdateCount, "LateUpdate");
		}

		private void Add(Phase phase, CallbackRunnable runnable)
		{
			switch (phase)
			{
				case Phase.Update:
					runner.AddUpdate(runnable);
					break;
				case Phase.FixedUpdate:
					runner.AddFixedUpdate(runnable);
					break;
				case Phase.LateUpdate:
					runner.AddLateUpdate(runnable);
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(phase));
			}
		}

		private void Remove(Phase phase, CallbackRunnable runnable)
		{
			switch (phase)
			{
				case Phase.Update:
					runner.RemoveUpdate(runnable);
					break;
				case Phase.FixedUpdate:
					runner.RemoveFixedUpdate(runnable);
					break;
				case Phase.LateUpdate:
					runner.RemoveLateUpdate(runnable);
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(phase));
			}
		}

		private void Tick(Phase phase)
		{
			switch (phase)
			{
				case Phase.Update:
					runner.TickUpdate();
					break;
				case Phase.FixedUpdate:
					runner.TickFixedUpdate();
					break;
				case Phase.LateUpdate:
					runner.TickLateUpdate();
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(phase));
			}
		}

		private void TickAll()
		{
			foreach (Phase phase in Enum.GetValues(typeof(Phase)))
			{
				Tick(phase);
			}
		}

		private static void AssertCounts(CallbackRunnable runnable, Phase phase, int expectedInPhase, int expectedInOtherPhases)
		{
			foreach (Phase other in Enum.GetValues(typeof(Phase)))
			{
				int expected = (other == phase) ? expectedInPhase : expectedInOtherPhases;
				Assert.AreEqual(expected, runnable.GetCount(other), $"Call count of {other}.");
			}
		}

		private class ManualRunner : Runner
		{
			public void TickUpdate()
			{
				Update();
			}

			public void TickFixedUpdate()
			{
				FixedUpdate();
			}

			public void TickLateUpdate()
			{
				LateUpdate();
			}
		}

		private class CallbackRunnable : IRunnable, IFixedRunnable, ILateRunnable
		{
			private readonly int[] counts = new int[3];
			private readonly Action[] callbacks = new Action[3];

			public int GetCount(Phase phase)
			{
				return counts[(int)phase];
			}

			public void SetCallback(Phase phase, Action callback)
			{
				callbacks[(int)phase] = callback;
			}

			public void Update()
			{
				Call(Phase.Update);
			}

			public void FixedUpdate()
			{
				Call(Phase.FixedUpdate);
			}

			public void LateUpdate()
			{
				Call(Phase.LateUpdate);
			}

			private void Call(Phase phase)
			{
				counts[(int)phase]++;
				callbacks[(int)phase]?.Invoke();
			}
		}

		/// <summary>
		/// Implements only some kinds of update, to check that runners register only those.
		/// </summary>
		private class UpdateAndLateRunnable : IRunnable, ILateRunnable
		{
			public int UpdateCount
			{
				get;
				private set;
			}

			public int LateUpdateCount
			{
				get;
				private set;
			}

			public void Update()
			{
				UpdateCount++;
			}

			public void LateUpdate()
			{
				LateUpdateCount++;
			}
		}
	}
}
