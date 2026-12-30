using System.Collections.Generic;
using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Every material the demo uses. They're made for the Built-in render pipeline: in a URP or HDRP project,
	/// the PipelineMaterialAdapter creates a copy of each one for that pipeline when the demo starts.
	/// </summary>
	[CreateAssetMenu(menuName = "Impossible Odds/Arena Demo/Material Palette", fileName = "MaterialPalette")]
	public class MaterialPalette : ScriptableObject
	{
		[SerializeField]
		private List<Material> materials = new List<Material>();

		public IReadOnlyList<Material> Materials
		{
			get => materials;
		}
	}
}
