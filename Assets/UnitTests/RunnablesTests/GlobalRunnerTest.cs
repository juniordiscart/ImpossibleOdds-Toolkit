namespace ImpossibleOdds.Runnables.Tests
{
	using System.Collections;
	using NUnit.Framework;
	using UnityEngine;
	using UnityEngine.TestTools;

	public class GlobalRunnerTest
	{
		[SetUp]
		public void SetUp()
		{
			DestroyAllGlobalRunners();
		}

		[TearDown]
		public void TearDown()
		{
			RunnerLifetime.IsQuitting = false;
			DestroyAllGlobalRunners();
		}

		[Test]
		public void Exists_BeforeAndAfterGet_ReflectsWhetherRunnerExists()
		{
			Assert.IsFalse(GlobalRunner.Exists);

			GlobalRunner runner = GlobalRunner.Get;
			Assert.IsTrue(GlobalRunner.Exists);

			Object.DestroyImmediate(runner.gameObject);
			Assert.IsFalse(GlobalRunner.Exists);
		}

		[Test]
		public void Get_QuittingAndNoRunnerExists_ThrowsAndCreatesNothing()
		{
			RunnerLifetime.IsQuitting = true;

			Assert.Throws<RunnablesException>(() => _ = GlobalRunner.Get);
			Assert.IsFalse(GlobalRunner.Exists);
		}

		[Test]
		public void Get_QuittingAndRunnerExists_ReturnsExistingRunner()
		{
			GlobalRunner runner = GlobalRunner.Get;
			RunnerLifetime.IsQuitting = true;

			Assert.AreSame(runner, GlobalRunner.Get);
		}

		[Test]
		public void Get_NoRunnerExists_CreatesRunnerThatSurvivesSceneLoads()
		{
			GlobalRunner runner = GlobalRunner.Get;

			Assert.IsNotNull(runner);
			Assert.AreEqual("DontDestroyOnLoad", runner.gameObject.scene.name);
			Assert.AreSame(runner, GlobalRunner.Get);
		}

		[Test]
		public void Get_RunnerPlacedByHand_ReturnsThatRunner()
		{
			GlobalRunner placed = new GameObject("PlacedGlobalRunner").AddComponent<GlobalRunner>();

			Assert.AreSame(placed, GlobalRunner.Get);
			Assert.AreEqual("DontDestroyOnLoad", placed.gameObject.scene.name);
		}

		[UnityTest]
		public IEnumerator Awake_SecondRunnerPlacedByHand_SecondRunnerIsRemoved()
		{
			GlobalRunner first = new GameObject("FirstGlobalRunner").AddComponent<GlobalRunner>();
			GameObject secondObject = new GameObject("SecondGlobalRunner");
			GlobalRunner second = secondObject.AddComponent<GlobalRunner>();

			// Destroy only takes effect at the end of the frame.
			yield return null;

			Assert.IsTrue(second == null);
			Assert.IsTrue(secondObject != null, "Only the component should be removed, not its game object.");
			Assert.AreSame(first, GlobalRunner.Get);

			Object.Destroy(secondObject);
		}

		[UnityTest]
		public IEnumerator OnDestroy_DuplicateRunnerIsRemoved_OriginalRunnerStaysGlobal()
		{
			GlobalRunner original = GlobalRunner.Get;
			new GameObject("DuplicateGlobalRunner").AddComponent<GlobalRunner>();

			yield return null;

			Assert.IsTrue(original != null);
			Assert.AreSame(original, GlobalRunner.Get);
		}

		[Test]
		public void Get_GlobalRunnerWasDestroyed_CreatesNewRunner()
		{
			GlobalRunner first = GlobalRunner.Get;
			Object.DestroyImmediate(first.gameObject);

			GlobalRunner second = GlobalRunner.Get;

			Assert.IsTrue(second != null);
			Assert.AreNotSame(first, second);
		}

		[Test]
		public void Get_RunnerPlacedByHandIsNotRoot_ReturnsThatRunnerWithoutMovingIt()
		{
			GameObject parent = new GameObject("GlobalRunnerParent");
			GameObject child = new GameObject("ChildGlobalRunner");
			child.transform.SetParent(parent.transform);

			GlobalRunner placed = child.AddComponent<GlobalRunner>();

			Assert.AreSame(placed, GlobalRunner.Get);
			Assert.AreSame(parent.transform, placed.transform.parent);
			Assert.AreNotEqual("DontDestroyOnLoad", placed.gameObject.scene.name);

			Object.DestroyImmediate(parent);
		}

		private static void DestroyAllGlobalRunners()
		{
			foreach (GlobalRunner runner in Resources.FindObjectsOfTypeAll<GlobalRunner>())
			{
				// Skip assets such as prefabs; only runners in a scene are relevant.
				if (runner.gameObject.scene.IsValid())
				{
					Object.DestroyImmediate(runner.gameObject);
				}
			}
		}
	}
}
