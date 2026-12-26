namespace ImpossibleOdds.Runnables.Tests
{
	using System;
	using System.Collections;
	using System.Collections.Generic;
	using System.Text.RegularExpressions;
	using NUnit.Framework;
	using UnityEngine;
	using UnityEngine.SceneManagement;
	using UnityEngine.TestTools;

	public class SceneRunnerTest
	{
		private readonly List<Scene> createdScenes = new List<Scene>();
		private Scene originalActiveScene = default;

		[SetUp]
		public void SetUp()
		{
			originalActiveScene = SceneManager.GetActiveScene();
		}

		[UnityTearDown]
		public IEnumerator TearDown()
		{
			RunnerLifetime.IsQuitting = false;
			if (originalActiveScene.IsValid() && originalActiveScene.isLoaded)
			{
				SceneManager.SetActiveScene(originalActiveScene);
			}

			foreach (Scene scene in createdScenes)
			{
				if (scene.IsValid() && scene.isLoaded)
				{
					yield return SceneManager.UnloadSceneAsync(scene);
				}
			}

			createdScenes.Clear();
		}

		[Test]
		public void GetRunnerForScene_SceneIsNotActive_RegistersOnlyForThatScene()
		{
			Scene activeScene = CreateScene();
			Scene otherScene = CreateScene();
			SceneManager.SetActiveScene(activeScene);

			SceneRunner runner = SceneRunner.GetRunnerForScene(otherScene);

			Assert.AreEqual(otherScene, runner.gameObject.scene);
			Assert.IsTrue(SceneRunner.ExistsForScene(otherScene));
			Assert.IsFalse(SceneRunner.ExistsForScene(activeScene));
			Assert.AreSame(runner, SceneRunner.GetRunnerForScene(otherScene));
		}

		[Test]
		public void GetRunnerForScene_ActiveSceneHasRunner_CreatesRunnerForOtherSceneWithoutError()
		{
			Scene activeScene = CreateScene();
			Scene otherScene = CreateScene();
			SceneManager.SetActiveScene(activeScene);
			SceneRunner activeRunner = SceneRunner.Get;

			// An error logged by the runner's Awake would fail this test.
			SceneRunner otherRunner = SceneRunner.GetRunnerForScene(otherScene);

			Assert.AreNotSame(activeRunner, otherRunner);
			Assert.AreSame(activeRunner, SceneRunner.GetRunnerForScene(activeScene));
			Assert.AreSame(otherRunner, SceneRunner.GetRunnerForScene(otherScene));
		}

		[UnityTest]
		public IEnumerator GetRunnerForScene_SceneIsUnloaded_ActiveSceneHasNoStaleRunner()
		{
			Scene activeScene = CreateScene();
			Scene otherScene = CreateScene();
			SceneManager.SetActiveScene(activeScene);
			SceneRunner.GetRunnerForScene(otherScene);

			yield return SceneManager.UnloadSceneAsync(otherScene);

			Assert.IsFalse(SceneRunner.ExistsForScene(otherScene));
			Assert.IsFalse(SceneRunner.ExistsForScene(activeScene));
			Assert.DoesNotThrow(() => SceneRunner.Get.AddUpdate(new EmptyRunnable()));
		}

		[Test]
		public void OnDestroy_DuplicateRunnerIsDestroyed_OriginalRunnerStaysRegistered()
		{
			Scene scene = CreateScene();
			SceneManager.SetActiveScene(scene);
			SceneRunner original = SceneRunner.Get;

			LogAssert.Expect(LogType.Exception, new Regex("Only one instance"));
			SceneRunner duplicate = new GameObject("DuplicateSceneRunner").AddComponent<SceneRunner>();
			UnityEngine.Object.DestroyImmediate(duplicate.gameObject);

			Assert.IsTrue(SceneRunner.ExistsForScene(scene));
			Assert.AreSame(original, SceneRunner.GetRunnerForScene(scene));
		}

		[Test]
		public void OnDestroy_RunnerIsDestroyed_RunnerIsUnregistered()
		{
			Scene scene = CreateScene();
			SceneRunner runner = SceneRunner.GetRunnerForScene(scene);

			UnityEngine.Object.DestroyImmediate(runner.gameObject);

			Assert.IsFalse(SceneRunner.ExistsForScene(scene));
		}

		[Test]
		public void GetRunnerForScene_QuittingAndNoRunnerExists_ThrowsAndCreatesNothing()
		{
			Scene scene = CreateScene();
			RunnerLifetime.IsQuitting = true;

			Assert.Throws<RunnablesException>(() => SceneRunner.GetRunnerForScene(scene));
			Assert.IsFalse(SceneRunner.ExistsForScene(scene));
			Assert.AreEqual(0, scene.rootCount);
		}

		[Test]
		public void GetRunnerForScene_QuittingAndRunnerExists_ReturnsExistingRunner()
		{
			Scene scene = CreateScene();
			SceneRunner runner = SceneRunner.GetRunnerForScene(scene);
			RunnerLifetime.IsQuitting = true;

			Assert.AreSame(runner, SceneRunner.GetRunnerForScene(scene));
		}

		private Scene CreateScene()
		{
			Scene scene = SceneManager.CreateScene($"{nameof(SceneRunnerTest)}_{Guid.NewGuid():N}");
			createdScenes.Add(scene);
			return scene;
		}

		private class EmptyRunnable : IRunnable
		{
			public void Update()
			{ }
		}
	}
}
