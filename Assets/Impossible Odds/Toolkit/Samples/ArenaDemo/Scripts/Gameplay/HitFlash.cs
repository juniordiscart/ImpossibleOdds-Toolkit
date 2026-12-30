using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Briefly tints a set of renderers white when something gets hit.
	/// Uses a property block, so the shared materials are never changed.
	/// </summary>
	public class HitFlash
	{
		private const float Duration = 0.1f;

		// The colour property of the Built-in pipeline's Standard shader and of the URP/HDRP lit shaders.
		private static readonly int ColorId = Shader.PropertyToID("_Color");
		private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

		private readonly Renderer[] renderers;
		private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
		private float timeLeft = 0f;

		public HitFlash(Renderer[] renderers)
		{
			renderers.ThrowIfNull(nameof(renderers));
			this.renderers = renderers;
		}

		public void Flash()
		{
			timeLeft = Duration;
			block.SetColor(ColorId, Color.white);
			block.SetColor(BaseColorId, Color.white);
			Apply(block);
		}

		public void Update(float deltaTime)
		{
			if (timeLeft <= 0f)
			{
				return;
			}

			timeLeft -= deltaTime;
			if (timeLeft <= 0f)
			{
				Reset();
			}
		}

		public void Reset()
		{
			timeLeft = 0f;
			Apply(null);
		}

		private void Apply(MaterialPropertyBlock properties)
		{
			foreach (Renderer r in renderers)
			{
				if (r != null)
				{
					r.SetPropertyBlock(properties);
				}
			}
		}
	}
}
