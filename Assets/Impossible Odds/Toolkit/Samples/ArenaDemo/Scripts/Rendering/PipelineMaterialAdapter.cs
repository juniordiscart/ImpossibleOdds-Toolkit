using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Makes the demo's Built-in materials work in the project's render pipeline. With the Built-in pipeline it
	/// does nothing. With a scriptable render pipeline, such as URP or HDRP, it creates a copy of the pipeline's
	/// default material for each material of the palette, with the same colour and emission.
	///
	/// The material assets themselves are never changed, so nothing in the project gets modified.
	/// </summary>
	public class PipelineMaterialAdapter : IDisposable
	{
		private static readonly int ColorId = Shader.PropertyToID("_Color");
		private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
		private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
		private static readonly int EmissiveColorId = Shader.PropertyToID("_EmissiveColor");
		private const string EmissionKeyword = "_EMISSION";

		private readonly Dictionary<Material, Material> replacements = new Dictionary<Material, Material>();

		/// <summary>
		/// True when the materials are replaced, i.e. when the project uses a scriptable render pipeline.
		/// </summary>
		public bool IsAdapting
		{
			get => replacements.Count > 0;
		}

		public PipelineMaterialAdapter(MaterialPalette palette)
		{
			palette.ThrowIfNull(nameof(palette));

			RenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline;
			if (pipeline == null)
			{
				return;
			}

			Material template = pipeline.defaultMaterial;
			if (template == null)
			{
				Log.Warning($"The render pipeline {pipeline.GetType().Name} has no default material. The demo's materials are left as they are.");
				return;
			}

			foreach (Material source in palette.Materials)
			{
				if ((source != null) && !replacements.ContainsKey(source))
				{
					replacements.Add(source, CreateReplacement(source, template));
				}
			}
		}

		/// <summary>
		/// The material to render with instead of the given one. Returns the material itself when it isn't replaced.
		/// </summary>
		public Material GetMaterial(Material source)
		{
			return ((source != null) && replacements.TryGetValue(source, out Material replacement)) ? replacement : source;
		}

		/// <summary>
		/// Replaces the materials of the renderer, if needed.
		/// </summary>
		public void Apply(Renderer renderer)
		{
			renderer.ThrowIfNull(nameof(renderer));
			if (!IsAdapting)
			{
				return;
			}

			Material[] materials = renderer.sharedMaterials;
			for (int i = 0; i < materials.Length; ++i)
			{
				materials[i] = GetMaterial(materials[i]);
			}

			renderer.sharedMaterials = materials;
		}

		public void Dispose()
		{
			foreach (Material replacement in replacements.Values)
			{
				Object.Destroy(replacement);
			}

			replacements.Clear();
		}

		private static Material CreateReplacement(Material source, Material template)
		{
			Material replacement = new Material(template)
			{
				name = $"{source.name} ({template.shader.name})"
			};

			Color color = source.color;
			SetColorIfPresent(replacement, BaseColorId, color);
			SetColorIfPresent(replacement, ColorId, color);

			if (source.IsKeywordEnabled(EmissionKeyword))
			{
				Color emission = source.GetColor(EmissionColorId);
				replacement.EnableKeyword(EmissionKeyword);
				SetColorIfPresent(replacement, EmissionColorId, emission);
				SetColorIfPresent(replacement, EmissiveColorId, emission);
				replacement.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
			}

			return replacement;
		}

		private static void SetColorIfPresent(Material material, int propertyId, Color color)
		{
			if (material.HasProperty(propertyId))
			{
				material.SetColor(propertyId, color);
			}
		}
	}
}
