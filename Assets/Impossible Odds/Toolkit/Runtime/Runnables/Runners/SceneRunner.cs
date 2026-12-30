using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImpossibleOdds.Runnables
{
#if UNITY_6000_5_OR_NEWER
	// Not reset when entering Play Mode without a domain reload: runners remove themselves when they're destroyed, which happens when Play Mode exits.
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	public class SceneRunner : Runner
	{
		private static readonly Dictionary<Scene, SceneRunner> SceneRunners = new Dictionary<Scene, SceneRunner>();

		private Scene registeredScene = default;
		private bool isRegistered = false;

		/// <summary>
		/// Get the runner that is associated with the currently active scene.
		/// If no runner is available for the current scene, one is created and registered.
		/// A runner can only be created in Play Mode, and not while the application is quitting:
		/// use <see cref="Exists"/> when unregistering during shutdown.
		/// </summary>
		public static SceneRunner Get => GetRunnerForScene(SceneManager.GetActiveScene());

		/// <summary>
		/// Checks whether a scene runner exists for the currently active scene.
		/// </summary>
		public static bool Exists => ExistsForScene(SceneManager.GetActiveScene());

		/// <summary>
		/// Get the runner that is associated with the given scene.
		/// If no runner is available for the scene, a runner is created and registered.
		/// </summary>
		/// <param name="scene">The scene to retrieve the runner for.</param>
		/// <returns>The scene runner associated with the given scene.</returns>
		public static SceneRunner GetRunnerForScene(Scene scene)
		{
			if (!scene.IsValid())
			{
				throw new RunnablesException($"Couldn't search a {nameof(SceneRunner)} for scene {scene.name} because it is invalid.");
			}

			if (SceneRunners.TryGetValue(scene, out SceneRunner runner))
			{
				return runner;
			}
			else
			{
				if (!scene.isLoaded)
				{
					throw new RunnablesException($"Couldn't search a {nameof(SceneRunner)} for scene {scene.name} because it isn't loaded.");
				}

				RunnerLifetime.ThrowIfCannotCreate(nameof(SceneRunner));

				// Move the object to the requested scene before adding the runner,
				// so that the runner registers itself for that scene when it awakes.
				GameObject sceneRunnerObj = new GameObject($"{nameof(SceneRunner)}_{scene.name}");
				if (sceneRunnerObj.scene != scene)
				{
					SceneManager.MoveGameObjectToScene(sceneRunnerObj, scene);
				}

				return sceneRunnerObj.AddComponent<SceneRunner>();
			}

		}

		/// <summary>
		/// Checks whether a scene runner exists for the given scene.
		/// </summary>
		/// <param name="scene">The scene to check for whether a scene runner exists.</param>
		/// <returns>True if a runner is associated with the given scene. False otherwise.</returns>
		public static bool ExistsForScene(Scene scene)
		{
			return SceneRunners.ContainsKey(scene);
		}

		private static void RegisterRunner(Scene scene, SceneRunner runner)
		{
			runner.ThrowIfNull(nameof(runner));

			if (!scene.IsValid())
			{
				throw new RunnablesException($"Cannot register a {nameof(SceneRunner)} for scene {scene.name} because it is invalid.");
			}
			else if (SceneRunners.ContainsKey(scene))
			{
				throw new RunnablesException($"Only one instance of a {nameof(SceneRunner)} can be associated with scene {scene.name}.");
			}

			SceneRunners.Add(scene, runner);
			runner.registeredScene = scene;
			runner.isRegistered = true;
		}

		private static void RemoveRunner(SceneRunner runner)
		{
			if (!runner.isRegistered)
			{
				return;
			}

			// Only remove the registration when it is this runner's: a duplicate runner never got registered,
			// and the runner may have moved to another scene since it registered.
			if (SceneRunners.TryGetValue(runner.registeredScene, out SceneRunner registeredRunner) && ReferenceEquals(registeredRunner, runner))
			{
				SceneRunners.Remove(runner.registeredScene);
			}

			runner.isRegistered = false;
		}

		private void Awake()
		{
			// A scene keeps the runner it has already. Only remove the component: its game object may hold other components.
			if (SceneRunners.TryGetValue(gameObject.scene, out SceneRunner sceneRunner) && !ReferenceEquals(sceneRunner, this))
			{
				Log.Warning(this, $"A {nameof(SceneRunner)} already exists for scene {gameObject.scene.name} on {sceneRunner.gameObject.name}. The one on {gameObject.name} is removed.");
				Destroy(this);
				return;
			}

			RegisterRunner(gameObject.scene, this);
		}

		private void OnDestroy()
		{
			RemoveRunner(this);
		}
	}
}