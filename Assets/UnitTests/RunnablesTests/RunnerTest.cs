namespace ImpossibleOdds.Runnables.Tests
{
	using System;
	using System.Text.RegularExpressions;
	using NUnit.Framework;
	using UnityEngine;
	using UnityEngine.TestTools;

	public class RunnerTest
	{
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

		[Test]
		public void Update_RunnableRemovesItself_DoesNotThrowAndOthersStillRun()
		{
			CallbackRunnable first = new CallbackRunnable();
			CallbackRunnable second = new CallbackRunnable();
			first.onUpdate = () => runner.RemoveUpdate(first);
			runner.AddUpdate(first);
			runner.AddUpdate(second);

			Assert.DoesNotThrow(runner.TickUpdate);
			Assert.AreEqual(1, first.UpdateCount);
			Assert.AreEqual(1, second.UpdateCount);

			runner.TickUpdate();
			Assert.AreEqual(1, first.UpdateCount);
			Assert.AreEqual(2, second.UpdateCount);
		}

		[Test]
		public void Update_RunnableRemovesLaterRunnable_LaterRunnableIsNotCalled()
		{
			CallbackRunnable first = new CallbackRunnable();
			CallbackRunnable second = new CallbackRunnable();
			first.onUpdate = () => runner.RemoveUpdate(second);
			runner.AddUpdate(first);
			runner.AddUpdate(second);

			runner.TickUpdate();

			Assert.AreEqual(1, first.UpdateCount);
			Assert.AreEqual(0, second.UpdateCount);
		}

		[Test]
		public void Update_RunnableAddsRunnable_AddedRunnableRunsFromNextUpdate()
		{
			CallbackRunnable first = new CallbackRunnable();
			CallbackRunnable added = new CallbackRunnable();
			first.onUpdate = () => runner.AddUpdate(added);
			runner.AddUpdate(first);

			runner.TickUpdate();
			Assert.AreEqual(0, added.UpdateCount);

			runner.TickUpdate();
			Assert.AreEqual(1, added.UpdateCount);
		}

		[Test]
		public void Update_RunnableRemovesAndReaddsItself_RunsOncePerUpdate()
		{
			CallbackRunnable runnable = new CallbackRunnable();
			runnable.onUpdate = () =>
			{
				runner.RemoveUpdate(runnable);
				runner.AddUpdate(runnable);
			};
			runner.AddUpdate(runnable);

			runner.TickUpdate();
			runner.TickUpdate();
			runner.TickUpdate();

			Assert.AreEqual(3, runnable.UpdateCount);
		}

		[Test]
		public void Update_RunnableThrows_ExceptionIsLoggedAndOthersStillRun()
		{
			CallbackRunnable throwing = new CallbackRunnable();
			CallbackRunnable other = new CallbackRunnable();
			throwing.onUpdate = () => throw new InvalidOperationException("Runnable failure.");
			runner.AddUpdate(throwing);
			runner.AddUpdate(other);

			LogAssert.Expect(LogType.Exception, new Regex("Runnable failure"));
			Assert.DoesNotThrow(runner.TickUpdate);

			Assert.AreEqual(1, other.UpdateCount);
		}

		[Test]
		public void FixedAndLateUpdate_RunnableRemovesItself_DoesNotThrowAndOthersStillRun()
		{
			CallbackRunnable first = new CallbackRunnable();
			CallbackRunnable second = new CallbackRunnable();
			first.onFixedUpdate = () => runner.RemoveFixedUpdate(first);
			first.onLateUpdate = () => runner.RemoveLateUpdate(first);
			runner.AddForAllUpdates(first);
			runner.AddForAllUpdates(second);

			Assert.DoesNotThrow(runner.TickFixedUpdate);
			Assert.DoesNotThrow(runner.TickLateUpdate);
			runner.TickFixedUpdate();
			runner.TickLateUpdate();

			Assert.AreEqual(1, first.FixedUpdateCount);
			Assert.AreEqual(1, first.LateUpdateCount);
			Assert.AreEqual(2, second.FixedUpdateCount);
			Assert.AreEqual(2, second.LateUpdateCount);
		}

		[Test]
		public void AddUpdate_SameRunnableTwice_RunsOncePerUpdate()
		{
			CallbackRunnable runnable = new CallbackRunnable();
			runner.AddUpdate(runnable);
			runner.AddUpdate(runnable);

			runner.TickUpdate();

			Assert.AreEqual(1, runnable.UpdateCount);
		}

		[Test]
		public void AddUpdate_RunnerIsDestroyed_ThrowsRunnablesException()
		{
			UnityEngine.Object.DestroyImmediate(runnerObject);
			CallbackRunnable runnable = new CallbackRunnable();

			Assert.Throws<RunnablesException>(() => runner.AddUpdate(runnable));
			Assert.Throws<RunnablesException>(() => runner.AddFixedUpdate(runnable));
			Assert.Throws<RunnablesException>(() => runner.AddLateUpdate(runnable));
		}

		[Test]
		public void RemoveUpdate_RunnerIsDestroyed_DoesNotThrow()
		{
			CallbackRunnable runnable = new CallbackRunnable();
			runner.AddForAllUpdates(runnable);
			UnityEngine.Object.DestroyImmediate(runnerObject);

			Assert.DoesNotThrow(() => runner.RemoveFromAllUpdates(runnable));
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
			public Action onUpdate = null;
			public Action onFixedUpdate = null;
			public Action onLateUpdate = null;

			public int UpdateCount
			{
				get;
				private set;
			}

			public int FixedUpdateCount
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
				onUpdate?.Invoke();
			}

			public void FixedUpdate()
			{
				FixedUpdateCount++;
				onFixedUpdate?.Invoke();
			}

			public void LateUpdate()
			{
				LateUpdateCount++;
				onLateUpdate?.Invoke();
			}
		}
	}
}
