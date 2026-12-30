using System;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.Photon.WebRpc
{
	[AttributeUsage(AttributeTargets.Field)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public sealed class WebRpcUrlFieldAttribute : PreserveAttribute, ILookupParameter<string>
	{
		object ILookupParameter.Key => Key;

		public string Key { get; set; }

		public WebRpcUrlFieldAttribute()
		{ }

		public WebRpcUrlFieldAttribute(string key)
		{
			Key = key;
		}
	}
}