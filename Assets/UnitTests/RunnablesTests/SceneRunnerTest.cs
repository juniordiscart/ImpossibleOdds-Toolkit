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
		public void GetRunnerForScene_SceneIsNotActive_CreatesSeparateRunnerInThatScene()
		{
			Scene activeScene = CreateScene();
			Scene otherScene = CreateScene();
			SceneManager.SetActiveScene(activeScene);

			SceneRunner otherRunner = SceneRunner.GetRunnerForScene(otherScene);

			Assert.AreEqual(otherScene, otherRunner.gameObject.scene);
			Assert.IsTrue(SceneRunner.ExistsForScene(otherScene));
			Assert.IsFalse(SceneRunner.Exists, "The active scene shouldn't get a runner.");

			// An exception logged by the runner's Awake would fail this test.
			SceneRunner activeRunner = SceneRunner.Get;

			Assert.AreEqual(activeScene, activeRunner.gameObject.scene);
			Assert.AreNotSame(activeRunner, otherRunner);
			Assert.AreSame(activeRunner, SceneRunner.Get);
			Assert.AreSame(otherRunner, SceneRunner.GetRunnerForScene(otherScene));
		}

		[UnityTest]
		public IEnumerator SceneIsUnloaded_RunnerIsUnregisteredAndActiveSceneGetsFreshRunner()
		{
			Scene activeScene = CreateScene();
			Scene otherScene = CreateScene();
			SceneManager.SetActiveScene(activeScene);
			SceneRunner.GetRunnerForScene(otherScene);

			yield return SceneManager.UnloadSceneAsync(otherScene);

			Assert.IsFalse(SceneRunner.ExistsForScene(otherScene));
			Assert.IsFalse(SceneRunner.Exists);

			SceneRunner activeRunner = SceneRunner.Get;
			Assert.IsTrue(activeRunner != null, "The active scene's runner shouldn't be a destroyed one.");
			Assert.AreEqual(activeScene, activeRunner.gameObject.scene);
		}

		[UnityTest]
		public IEnumerator GetRunnerForScene_SceneIsInvalidOrUnloaded_ThrowsRunnablesException()
		{
			Assert.Throws<RunnablesException>(() => SceneRunner.GetRunnerForScene(default(Scene)));

			Scene scene = CreateScene();
			yield return SceneManager.UnloadSceneAsync(scene);

			Assert.Throws<RunnablesException>(() => SceneRunner.GetRunnerForScene(scene));
			Assert.IsFalse(SceneRunner.ExistsForScene(scene));
		}

		[UnityTest]
		public IEnumerator Awake_DuplicateRunner_WarnsAndRemovesItself()
		{
			Scene scene = CreateScene();
			SceneManager.SetActiveScene(scene);
			SceneRunner original = SceneRunner.Get;

			// Like the GlobalRunner: only the component is removed, the game object and its other components stay.
			LogAssert.Expect(LogType.Warning, new Regex("already exists"));
			GameObject duplicateObject = new GameObject("DuplicateSceneRunner", typeof(BoxCollider));
			SceneRunner duplicate = duplicateObject.AddComponent<SceneRunner>();
			yield return null;

			Assert.IsTrue(duplicate == null, "The duplicate runner should be removed.");
			Assert.IsTrue(duplicateObject != null);
			Assert.IsNotNull(duplicateObject.GetComponent<BoxCollider>());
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
	}
}
