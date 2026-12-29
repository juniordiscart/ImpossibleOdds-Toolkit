using System;
using System.Collections;
using UnityEngine.Networking;
using ImpossibleOdds.Weblink;

namespace ImpossibleOdds.Http
{
	/// <summary>
	/// Handle for a HTTP request in transit.
	/// The underlying web request is owned by the messenger: it remains available while the response callbacks
	/// and events are being invoked, and is disposed afterwards. The outcome of the request (error state, response code
	/// and error message) is preserved on the handle, so it can still be inspected after the web request is disposed.
	/// </summary>
	public class HttpMessageHandle : IWeblinkMessageHandle<IHttpRequest, IHttpResponse>, IDisposable
	{
		private bool isCompleted = false;
		private bool isError = false;

		/// <summary>
		/// The request data.
		/// </summary>
		public IHttpRequest Request { get; }

		/// <summary>
		/// The actual web request that was sent out.
		/// Only available while the request is pending, and while the response callbacks and events are invoked.
		/// It is null once the handle is disposed, which happens after it has completed, failed or got stopped.
		/// </summary>
		public UnityWebRequest WebRequest { get; private set; }

		/// <summary>
		/// The response received.
		/// </summary>
		public IHttpResponse Response { get; set; }

		/// <summary>
		/// The HTTP response code, available once the handle is done.
		/// </summary>
		public long ResponseCode { get; private set; }

		/// <summary>
		/// The error message of the web request, if any, available once the handle is done.
		/// </summary>
		public string Error { get; private set; }

		/// <summary>
		/// The exception thrown while processing the response, if any. The request is considered failed in that case,
		/// and the response is null.
		/// </summary>
		public Exception ProcessingException { get; private set; }

		/// <summary>
		/// True when the request has completed, failed, or was stopped before receiving a response.
		/// </summary>
		public bool IsDone => isCompleted || IsStopped;

		/// <summary>
		/// True if the request was stopped before it could complete.
		/// </summary>
		public bool IsStopped { get; private set; }

		/// <summary>
		/// True if an error occurred while sending the request, or while processing its response.
		/// </summary>
		public bool IsError
		{
			get
			{
				if (isCompleted)
				{
					return isError;
				}
				else if (IsStopped || (WebRequest == null))
				{
					return false;
				}
				else
				{
					return IsWebRequestError(WebRequest);
				}
			}
		}

		/// <summary>
		/// Not implemented.
		/// </summary>
		object IEnumerator.Current => null;

		IWeblinkRequest IWeblinkMessageHandle.Request => Request;

		IWeblinkResponse IWeblinkMessageHandle.Response => Response;

		public HttpMessageHandle(IHttpRequest request, UnityWebRequest webRequest)
		{
			request.ThrowIfNull(nameof(request));
			webRequest.ThrowIfNull(nameof(webRequest));

			Request = request;
			WebRequest = webRequest;
		}

		/// <summary>
		/// Disposes the underlying web request, aborting it if it's still in progress.
		/// </summary>
		public void Dispose()
		{
			if (WebRequest != null)
			{
				WebRequest.Dispose();
				WebRequest = null;
			}
		}

		bool IEnumerator.MoveNext()
		{
			return !IsDone;
		}

		/// <summary>
		/// Not implemented.
		/// </summary>
		void IEnumerator.Reset()
		{ }

		/// <summary>
		/// Preserves the outcome of the finished web request on the handle and marks it as done.
		/// </summary>
		internal void MarkCompleted()
		{
			if (IsDone)
			{
				return;
			}

			if (WebRequest != null)
			{
				isError = IsWebRequestError(WebRequest);
				ResponseCode = WebRequest.responseCode;
				Error = WebRequest.error;
			}

			isCompleted = true;
		}

		/// <summary>
		/// Marks the completed handle as failed, because its response could not be processed.
		/// </summary>
		/// <param name="exception">The exception thrown while processing the response.</param>
		internal void MarkProcessingFailed(Exception exception)
		{
			exception.ThrowIfNull(nameof(exception));

			isError = true;
			ProcessingException = exception;
			Response = null;
			if (string.IsNullOrEmpty(Error))
			{
				Error = exception.Message;
			}
		}

		/// <summary>
		/// Aborts the web request, if it is still in progress, and marks the handle as stopped.
		/// </summary>
		internal void MarkStopped()
		{
			if (IsDone)
			{
				return;
			}

			if ((WebRequest != null) && !WebRequest.isDone)
			{
				WebRequest.Abort();
			}

			IsStopped = true;
		}

		private static bool IsWebRequestError(UnityWebRequest webRequest)
		{
#if UNITY_2020_2_OR_NEWER
			switch (webRequest.result)
			{
				case UnityWebRequest.Result.ConnectionError:
				case UnityWebRequest.Result.ProtocolError:
				case UnityWebRequest.Result.DataProcessingError:
					return true;
				default:
					return false;
			}
#else
			return webRequest.isNetworkError || webRequest.isHttpError;
#endif
		}
	}
}
