using System.Runtime.CompilerServices;
using UnityEngine;

[assembly: InternalsVisibleTo("RunnablesTests")]

namespace ImpossibleOdds.Runnables
{
	/// <summary>
	/// Decides whether runners can be created: only in Play Mode, and not while the application is quitting.
	/// A runner created outside of Play Mode is never updated, and one created while quitting is left behind.
	/// </summary>
#if UNITY_6000_5_OR_NEWER
	// Not reset when entering Play Mode without a domain reload: reset by Initialize at the start of every Play session.
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	internal static class RunnerLifetime
	{
		/// <summary>
		/// True once the application started quitting. Settable for tests, which can't quit the application.
		/// </summary>
		internal static bool IsQuitting
		{
			get;
			set;
		}

		/// <summary>
		/// True when new runners can be created.
		/// </summary>
		internal static bool CanCreateRunners
		{
			get => Application.isPlaying && !IsQuitting;
		}

		/// <summary>
		/// Throws when a runner of the given type can't be created at this moment.
		/// </summary>
		internal static void ThrowIfCannotCreate(string runnerTypeName)
		{
			if (!Application.isPlaying)
			{
				throw new RunnablesException($"A {runnerTypeName} can only be created in Play Mode: outside of it, runners don't receive updates.");
			}
			else if (IsQuitting)
			{
				throw new RunnablesException($"A {runnerTypeName} can't be created while the application is quitting. Check whether it exists first when unregistering during shutdown.");
			}
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void Initialize()
		{
			// Reset explicitly: static state survives entering Play Mode when domain reloading is disabled.
			IsQuitting = false;
			Application.quitting -= OnQuitting;
			Application.quitting += OnQuitting;
		}

		private static void OnQuitting()
		{
			IsQuitting = true;
		}
	}
}
