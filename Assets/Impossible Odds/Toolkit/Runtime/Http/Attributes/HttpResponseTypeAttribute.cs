using System;
using ImpossibleOdds.Weblink;

namespace ImpossibleOdds.Http
{
	[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
	public sealed class HttpResponseTypeAttribute : WeblinkResponseAttribute
	{
		public HttpResponseTypeAttribute(Type responseType)
		: base(responseType)
		{
			if (!typeof(IHttpResponse).IsAssignableFrom(responseType))
			{
				throw new HttpException($"Type {responseType.Name} does not implement interface {nameof(IHttpResponse)}.");
			}
		}
	}
}