using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// An enemy in the scene. Like the player's avatar, it only shows the enemy:
	/// its EnemyBrain, a plain C# object, decides what it does.
	/// </summary>
	public class EnemyAgent : MonoBehaviour
	{
		[SerializeField, Min(0.1f)]
		private float radius = 0.5f;
		[SerializeField, Tooltip("Optional. Shown while the enemy warns that it's about to attack. Keep it inactive in the prefab.")]
		private GameObject telegraph = null;

		private HitFlash hitFlash = null;
		private Vector3 baseScale = Vector3.one;

		public float Radius
		{
			get => radius;
		}

		/// <summary>
		/// The model name it was created for, so it returns to the right pool.
		/// </summary>
		public string ModelName
		{
			get;
			set;
		}

		/// <summary>
		/// Scales the model relative to its prefab size, e.g. while spawning or dying.
		/// </summary>
		public void SetScale(float scale)
		{
			transform.localScale = baseScale * scale;
		}

		public void SetTelegraph(bool visible)
		{
			if (telegraph != null)
			{
				telegraph.SetActive(visible);
			}
		}

		public void Flash()
		{
			hitFlash.Flash();
		}

		public void ResetView()
		{
			hitFlash.Reset();
			SetScale(1f);
			SetTelegraph(false);
		}

		public void Tick(float deltaTime)
		{
			hitFlash.Update(deltaTime);
		}

		private void Awake()
		{
			baseScale = transform.localScale;
			hitFlash = new HitFlash(GetComponentsInChildren<Renderer>());
		}
	}
}
