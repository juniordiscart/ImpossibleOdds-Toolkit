using UnityEngine;

namespace ImpossibleOdds.Runnables
{
#if UNITY_6000_5_OR_NEWER
	// Not reset when entering Play Mode without a domain reload: the runner is destroyed when Play Mode exits, after which a new one is created on demand.
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	public class GlobalRunner : Runner
	{
		private static GlobalRunner globalRunner;

		/// <summary>
		/// Get the global runner. If none is available, one is created.
		/// A global runner placed in a scene by hand is used as the global runner as well.
		/// A runner can only be created in Play Mode, and not while the application is quitting:
		/// use <see cref="Exists"/> when unregistering during shutdown.
		/// </summary>
		public static GlobalRunner Get
		{
			get
			{
				if (globalRunner == null)
				{
					CreateGlobalRunner();
				}

				return globalRunner;
			}
		}

		/// <summary>
		/// Checks whether a global runner exists, without creating one.
		/// </summary>
		public static bool Exists
		{
			get => globalRunner != null;
		}

		private static void CreateGlobalRunner()
		{
			RunnerLifetime.ThrowIfCannotCreate(nameof(GlobalRunner));

			// The runner claims the global spot itself when it awakes.
			GameObject globalRunnerObj = new GameObject("ImpossibleOdds::GlobalRunner");
			globalRunnerObj.AddComponent<GlobalRunner>();
		}

		private void Awake()
		{
			if (globalRunner == null)
			{
				globalRunner = this;
				if (transform.parent == null)
				{
					DontDestroyOnLoad(gameObject);
				}
				else
				{
					Log.Warning(this, $"The {nameof(GlobalRunner)} on {gameObject.name} isn't a root object, so it can't be kept alive across scene loads. It's destroyed with its scene, after which a new one is created on demand.");
				}
			}
			else if (!ReferenceEquals(globalRunner, this))
			{
				// Only remove the component: its game object may hold other components.
				Log.Warning(this, $"A {nameof(GlobalRunner)} already exists on {globalRunner.gameObject.name}. The one on {gameObject.name} is removed.");
				Destroy(this);
			}
		}

		private void OnDestroy()
		{
			if (ReferenceEquals(globalRunner, this))
			{
				globalRunner = null;
			}
		}
	}
}