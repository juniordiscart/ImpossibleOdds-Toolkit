using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// The player's tank in the scene. It only shows the tank: the PlayerController, a plain C# object
	/// updated by the gameplay runner, moves and aims it.
	/// </summary>
	public class PlayerAvatar : MonoBehaviour
	{
		[SerializeField, Tooltip("Rotated towards the aim point.")]
		private Transform turret = null;
		[SerializeField, Tooltip("Where projectiles leave the barrel.")]
		private Transform muzzle = null;
		[SerializeField, Min(0.1f)]
		private float radius = 0.6f;

		private HitFlash hitFlash = null;

		public float Radius
		{
			get => radius;
		}

		public Transform Turret
		{
			get => (turret != null) ? turret : transform;
		}

		public Vector3 MuzzlePosition
		{
			get => (muzzle != null) ? muzzle.position : (transform.position + (Turret.forward * radius));
		}

		public Vector3 Position
		{
			get => transform.position;
			set => transform.position = value;
		}

		public void Flash()
		{
			hitFlash.Flash();
		}

		public void SetVisible(bool visible)
		{
			gameObject.SetActive(visible);
		}

		private void Awake()
		{
			hitFlash = new HitFlash(GetComponentsInChildren<Renderer>());
		}

		private void Update()
		{
			hitFlash.Update(Time.deltaTime);
		}
	}
}
