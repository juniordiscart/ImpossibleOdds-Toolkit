using System;
using ImpossibleOdds.Weblink;

namespace ImpossibleOdds.Photon.WebRpc
{
	[AttributeUsage(AttributeTargets.Method)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public sealed class WebRpcResponseCallbackAttribute : WeblinkResponseCallbackAttribute
	{
		public WebRpcResponseCallbackAttribute(Type responseType)
		: base(responseType)
		{
			if (!typeof(IWebRpcResponse).IsAssignableFrom(responseType))
			{
				throw new WebRpcException($"The type {responseType.Name} does not implement the {nameof(IWebRpcResponse)} interface. This type cannot be used as a response callback type.");
			}
		}
	}
}