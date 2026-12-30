using System;
using ImpossibleOdds.Weblink;

namespace ImpossibleOdds.Http
{
	[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public sealed class HttpResponseCallbackAttribute : WeblinkResponseCallbackAttribute
	{
		public HttpResponseCallbackAttribute(Type responseType)
		: base(responseType)
		{
			if (!typeof(IHttpResponse).IsAssignableFrom(responseType))
			{
				throw new HttpException($"The type {responseType.Name} does not implement the {nameof(IHttpResponse)} interface. This type cannot be used as a response callback type.");
			}
		}
	}
}