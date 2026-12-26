using System;
using ImpossibleOdds.Weblink;

namespace ImpossibleOdds.Photon.WebRpc
{
	[AttributeUsage(AttributeTargets.Class)]
	public sealed class WebRpcResponseTypeAttribute : WeblinkResponseAttribute
	{
		public WebRpcResponseTypeAttribute(Type responseType)
		: base(responseType)
		{
			if (!typeof(IWebRpcResponse).IsAssignableFrom(responseType))
			{
				throw new WebRpcException($"Type {responseType.Name} does not implement interface {nameof(IWebRpcResponse)}.");
			}
		}
	}
}