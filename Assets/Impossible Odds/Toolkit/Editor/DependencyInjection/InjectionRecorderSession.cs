using UnityEditor;
using UnityEngine;

namespace ImpossibleOdds.DependencyInjection.Editor
{
	/// <summary>
	/// Owns the recorder shown in the Injection Recorder window, and keeps it attached to <see cref="DependencyInjector.Tracer"/>.
	/// While recording, the recorder is attached again after every domain reload, such as when entering Play Mode.
	/// A tracer that was set by other code is kept: both receive the events through a <see cref="CompositeInjectionTracer"/>.
	/// </summary>
	[InitializeOnLoad]
#if UNITY_6000_5_OR_NEWER
	// Not reset when entering Play Mode without a domain reload: editor state that follows Play Mode changes itself.
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	public static class InjectionRecorderSession
	{
		private const string RecordingKey = "ImpossibleOdds.DependencyInjection.Recording";
		private const string RecordInjectionIdMismatchesKey = "ImpossibleOdds.DependencyInjection.RecordInjectionIdMismatches";
		private const string ClearOnPlayKey = "ImpossibleOdds.DependencyInjection.ClearOnPlay";

		private static RecordingInjectionTracer recorder = null;
		private static IInjectionTracer previousTracer = null;
		private static CompositeInjectionTracer composite = null;

		static InjectionRecorderSession()
		{
			EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
			if (IsRecording)
			{
				Attach();
			}
		}

		/// <summary>
		/// The recorder, or null when nothing was recorded since the last domain reload.
		/// It keeps its records after recording stops.
		/// </summary>
		public static RecordingInjectionTracer Recorder => recorder;

		/// <summary>
		/// True while the user wants injections to be recorded. Kept for the rest of the editor session.
		/// </summary>
		public static bool IsRecording => SessionState.GetBool(RecordingKey, false);

		/// <summary>
		/// True when the recorder receives injection events. Recording but not attached means that other code
		/// replaced <see cref="DependencyInjector.Tracer"/> after the recorder was attached.
		/// </summary>
		public static bool IsAttached
		{
			get
			{
				IInjectionTracer current = DependencyInjector.Tracer;
				return (recorder != null) && ((current == recorder) || ((composite != null) && (current == composite)));
			}
		}

		/// <summary>
		/// Record members skipped because they are not marked for the injection identifier in use.
		/// </summary>
		public static bool RecordInjectionIdMismatches
		{
			get => EditorPrefs.GetBool(RecordInjectionIdMismatchesKey, false);
			set
			{
				EditorPrefs.SetBool(RecordInjectionIdMismatchesKey, value);
				if (recorder != null)
				{
					recorder.RecordInjectionIdMismatches = value;
				}
			}
		}

		/// <summary>
		/// Clear the records when entering Play Mode.
		/// </summary>
		public static bool ClearOnPlay
		{
			get => EditorPrefs.GetBool(ClearOnPlayKey, true);
			set => EditorPrefs.SetBool(ClearOnPlayKey, value);
		}

		public static void StartRecording()
		{
			SessionState.SetBool(RecordingKey, true);
			Attach();
		}

		public static void StopRecording()
		{
			SessionState.SetBool(RecordingKey, false);
			Detach();
		}

		/// <summary>
		/// Attaches the recorder to the injector, next to any tracer that is set already.
		/// </summary>
		public static void Attach()
		{
			if (recorder == null)
			{
				recorder = new RecordingInjectionTracer
				{
					RecordInjectionIdMismatches = RecordInjectionIdMismatches
				};
			}

			if (IsAttached)
			{
				return;
			}

			IInjectionTracer current = DependencyInjector.Tracer;
			if (current == null)
			{
				previousTracer = null;
				composite = null;
				DependencyInjector.Tracer = recorder;
			}
			else
			{
				previousTracer = current;
				composite = new CompositeInjectionTracer(current, recorder);
				DependencyInjector.Tracer = composite;
			}
		}

		private static void Detach()
		{
			IInjectionTracer current = DependencyInjector.Tracer;
			if ((recorder != null) && (current == recorder))
			{
				DependencyInjector.Tracer = null;
			}
			else if ((composite != null) && (current == composite))
			{
				DependencyInjector.Tracer = previousTracer;
			}

			// When other code replaced the tracer in the meantime, its tracer is left alone.
			previousTracer = null;
			composite = null;
		}

		/// <summary>
		/// Called in Play Mode before the first scene loads, after code that sets a tracer at SubsystemRegistration,
		/// so the recorder is added next to that tracer instead of being replaced by it.
		/// </summary>
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		private static void AttachBeforeSceneLoad()
		{
			if (IsRecording)
			{
				Attach();
			}
		}

		private static void OnPlayModeStateChanged(PlayModeStateChange state)
		{
			switch (state)
			{
				case PlayModeStateChange.ExitingEditMode:
					if (ClearOnPlay && (recorder != null))
					{
						recorder.Clear();
					}
					break;
				case PlayModeStateChange.EnteredPlayMode:
				case PlayModeStateChange.EnteredEditMode:
					if (IsRecording)
					{
						Attach();
					}
					break;
			}
		}
	}
}
