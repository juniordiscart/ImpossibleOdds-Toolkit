using ImpossibleOdds.DependencyInjection;
using ImpossibleOdds.Runnables;
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Starts the game once the scene has been injected.
	///
	/// The SceneDependencyScope injects the scene in its Start. ExecuteAfter guarantees that this
	/// script's Start runs after it, so the injected values are there. See Docs/CoreUtilities.md#script-execution-order.
	/// </summary>
	[Injectable, ExecuteAfter(typeof(SceneDependencyScope))]
	public class ArenaBootstrapper : MonoBehaviour
	{
		private GameFlow flow = null;
		private UiRoot ui = null;
		private ConfigHotReload configHotReload = null;
		private UnderTheHood underTheHood = null;
		private bool isStarted = false;
		private int previousTargetFrameRate = -1;

		// Method injection: all dependencies arrive in one call. See Docs/DependencyInjection.md#injection.
		[Inject]
		private void Init(GameFlow flow, UiRoot ui, ConfigHotReload configHotReload, UnderTheHood underTheHood)
		{
			this.flow = flow;
			this.ui = ui;
			this.configHotReload = configHotReload;
			this.underTheHood = underTheHood;
		}

		private void Awake()
		{
			// Don't render faster than the display can show. When vertical sync is enabled in the quality
			// settings, it caps the frame rate itself and Unity ignores this value.
			previousTargetFrameRate = Application.targetFrameRate;
			int refreshRate = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
			Application.targetFrameRate = (refreshRate > 0) ? refreshRate : 60;
		}

		private void Start()
		{
			if (flow == null)
			{
				Log.Error(this, $"{nameof(ArenaBootstrapper)} wasn't injected. Is there a {nameof(SceneDependencyScope)} with an {nameof(ArenaInstaller)} in the scene?");
				enabled = false;
				return;
			}

			// The panel renderer may still be loading its UI at this point.
			ui.WhenReady(StartGame);
		}

		private void StartGame()
		{
			// The UI can arrive after this object is gone, e.g. when Play Mode stops right away.
			if (this == null)
			{
				return;
			}

			SceneRunner.Get.AddUpdate(ui);
			SceneRunner.Get.AddUpdate(configHotReload);
			SceneRunner.Get.AddUpdate(underTheHood);
			flow.Start();
			isStarted = true;
		}

		private void OnDestroy()
		{
			// The demo may run inside another project: leave its frame rate as it was.
			Application.targetFrameRate = previousTargetFrameRate;

			if (!isStarted)
			{
				return;
			}

			flow.Stop();
			if (SceneRunner.Exists)
			{
				SceneRunner.Get.RemoveUpdate(ui);
				SceneRunner.Get.RemoveUpdate(configHotReload);
				SceneRunner.Get.RemoveUpdate(underTheHood);
			}
		}
	}
}
