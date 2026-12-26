namespace ImpossibleOdds.Runnables.Tests
{
	using NUnit.Framework;
	using UnityEngine;
	using UnityEngine.SceneManagement;

	/// <summary>
	/// Runners don't receive updates outside of Play Mode, so they shouldn't be created there.
	/// </summary>
	public class RunnersInEditModeTest
	{
		[Test]
		public void GlobalRunnerGet_InEditMode_ThrowsAndCreatesNothing()
		{
			int runnerCount = CountRunners<GlobalRunner>();

			Assert.Throws<RunnablesException>(() => _ = GlobalRunner.Get);
			Assert.IsFalse(GlobalRunner.Exists);
			Assert.AreEqual(runnerCount, CountRunners<GlobalRunner>());
		}

		[Test]
		public void SceneRunnerGet_InEditMode_ThrowsAndCreatesNothing()
		{
			Scene activeScene = SceneManager.GetActiveScene();
			int rootCount = activeScene.rootCount;

			Assert.Throws<RunnablesException>(() => _ = SceneRunner.Get);
			Assert.IsFalse(SceneRunner.Exists);
			Assert.AreEqual(rootCount, activeScene.rootCount);
		}

		private static int CountRunners<TRunner>()
		where TRunner : Runner
		{
			int count = 0;
			foreach (TRunner runner in Resources.FindObjectsOfTypeAll<TRunner>())
			{
				if (runner.gameObject.scene.IsValid())
				{
					count++;
				}
			}

			return count;
		}
	}
}
