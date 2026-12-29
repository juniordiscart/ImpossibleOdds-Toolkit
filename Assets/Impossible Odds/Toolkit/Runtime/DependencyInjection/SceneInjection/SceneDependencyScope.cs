using UnityEngine;

namespace ImpossibleOdds.DependencyInjection
{
	/// <summary>
	/// Injects the current scene's GameObjects with a DependencyContainer
	/// populated by scope installers on this GameObject and its children.
	/// </summary>
	[ExecuteAt(ExecutionOrderValue)]
	public class SceneDependencyScope : AbstractDependencyScopeBehaviour
	{
		public const int ExecutionOrderValue = -9999;

		[SerializeField, Tooltip("Set an injection identifier to use during injection. When left empty no identifier will be used.")]
		private string injectionId = string.Empty;

		public string InjectionId
		{
			get => injectionId;
			set => injectionId = value;
		}

		public override void Inject()
		{
			if (string.IsNullOrWhiteSpace(injectionId))
			{
				Log.Info(this.gameObject, $"Injecting scene '{gameObject.scene.name}' with the scene dependency scope.");
				gameObject.scene.GetRootGameObjects().Inject(DependencyContainer, true);
			}
			else
			{
				Log.Info(this.gameObject, $"Injecting scene '{gameObject.scene.name}' with the scene dependency scope using '{injectionId}' as injection identifier.");
				gameObject.scene.GetRootGameObjects().Inject(DependencyContainer, injectionId, true);
			}
		}
	}
}