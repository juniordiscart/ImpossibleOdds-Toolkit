using ImpossibleOdds.DependencyInjection;
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Swaps the materials of the renderers below it through the PipelineMaterialAdapter. It sits on the root
	/// of each prefab and of the arena. The adapter arrives by method injection: the scene scope injects
	/// the arena, the pools and the gameplay scope inject what they instantiate. Like every injected
	/// component, it's marked Injectable, or the injector skips it.
	/// </summary>
	[Injectable]
	public class PipelineMaterialBinder : MonoBehaviour
	{
		private bool isApplied = false;

		[Inject]
		private void Apply(PipelineMaterialAdapter adapter)
		{
			// A project with a global dependency scope injects the scene with its own container first, which has
			// no adapter. Wait for the scene scope instead. A pooled object is also only adapted once.
			if ((adapter == null) || isApplied)
			{
				return;
			}

			isApplied = true;
			foreach (Renderer target in GetComponentsInChildren<Renderer>(true))
			{
				adapter.Apply(target);
			}
		}
	}
}
