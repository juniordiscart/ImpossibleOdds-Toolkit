using System;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.Photon.WebRpc
{
	[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public sealed class WebRpcFieldAttribute : PreserveAttribute, ILookupParameter<string>, INullValueHandlingParameter
	{
		/// <inheritdoc />
		object ILookupParameter.Key => Key;

		/// <inheritdoc />
		public string Key { get; set; }

		/// <summary>
		/// How a null value of this member is written. <see cref="NullValueHandling.Default"/> uses the handling of the serialization definition.
		/// A member marked as required is always written.
		/// </summary>
		public NullValueHandling NullValueHandling { get; set; } = NullValueHandling.Default;

		public WebRpcFieldAttribute()
		{ }

		public WebRpcFieldAttribute(string key)
		{
			Key = key;
		}
	}
}