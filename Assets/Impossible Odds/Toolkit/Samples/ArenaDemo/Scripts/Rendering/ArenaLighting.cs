using UnityEngine;
using UnityEngine.Rendering;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Sets up the arena's light from code, so that it doesn't depend on the lighting settings of the
	/// project the demo is imported in: one directional light and a flat ambient colour.
	/// HDRP works with physical light units, so its sun gets a far higher intensity.
	/// </summary>
	public class ArenaLighting : MonoBehaviour
	{
		[SerializeField]
		private Light sun = null;
		[SerializeField]
		private Color sunColor = new Color(1f, 0.95f, 0.88f);
		[SerializeField, Min(0f), Tooltip("The sun's intensity with the Built-in render pipeline and URP.")]
		private float intensity = 1.05f;
		[SerializeField, Min(0f), Tooltip("The sun's intensity in lux, with HDRP.")]
		private float hdrpIntensity = 20000f;
		[SerializeField]
		private Color ambientColor = new Color(0.17f, 0.19f, 0.26f);
		[SerializeField]
		private Color backgroundColor = new Color(0.03f, 0.035f, 0.05f);

		private void Awake()
		{
			RenderSettings.ambientMode = AmbientMode.Flat;
			RenderSettings.ambientLight = ambientColor;
			RenderSettings.skybox = null;
			RenderSettings.fog = false;

			if (sun != null)
			{
				sun.type = LightType.Directional;
				sun.color = sunColor;
				sun.shadows = LightShadows.Soft;
				sun.intensity = IsHdrp() ? hdrpIntensity : intensity;
			}

			Camera camera = Camera.main;
			if (camera != null)
			{
				camera.clearFlags = CameraClearFlags.SolidColor;
				camera.backgroundColor = backgroundColor;
			}
		}

		private static bool IsHdrp()
		{
			// The demo doesn't reference the pipeline packages, so it goes by the pipeline asset's type name.
			RenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline;
			return (pipeline != null) && pipeline.GetType().Name.StartsWith("HDRenderPipeline");
		}
	}
}
