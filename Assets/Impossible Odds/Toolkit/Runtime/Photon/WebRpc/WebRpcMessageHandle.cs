using System;
using ImpossibleOdds.Weblink;

namespace ImpossibleOdds.Photon.WebRpc
{
	public class WebRpcMessageHandle : IWeblinkMessageHandle<IWebRpcRequest, IWebRpcResponse>
	{
		/// <summary>
		/// The ID given by the WebRpcMessenger to uniquely identify a returned response by the server.
		/// </summary>
		public object RequestId { get; }

		/// <inheritdoc />
		public IWebRpcRequest Request { get; }

		/// <inheritdoc />
		public IWebRpcResponse Response { get; private set; }

		/// <summary>
		/// The debug message returned by the server, if any.
		/// </summary>
		public string DebugMessage { get; private set; }

		/// <summary>
		/// The result code returned by the web service, available once a response is received.
		/// 0 means OK, -1 means the web service didn't return a result code. Other values are defined by the web service.
		/// </summary>
		public int ResultCode { get; private set; } = -1;

		/// <summary>
		/// The exception thrown while processing the response, if any. The call is considered failed in that case,
		/// and the response is null.
		/// </summary>
		public Exception ProcessingException { get; private set; }

		/// <inheritdoc />
		public bool IsDone => (Response != null) || IsStopped || IsTimedOut || (ProcessingException != null);

		/// <inheritdoc />
		public bool IsStopped { get; private set; }

		/// <summary>
		/// True when no response was received within the messenger's timeout. The response is null in that case.
		/// </summary>
		public bool IsTimedOut { get; private set; }

		/// <inheritdoc />
		public object Current => null;

		/// <inheritdoc />
		IWeblinkRequest IWeblinkMessageHandle.Request => Request;

		/// <inheritdoc />
		IWeblinkResponse IWeblinkMessageHandle.Response => Response;

		public WebRpcMessageHandle(IWebRpcRequest request, object requestId)
		{
			request.ThrowIfNull(nameof(request));
			requestId.ThrowIfNull(nameof(requestId));
			Request = request;
			RequestId = requestId;
		}

		/// <inheritdoc />
		public bool MoveNext()
		{
			return !IsDone;
		}

		/// <summary>
		/// Not implemented.
		/// </summary>
		public void Reset()
		{ }

		/// <summary>
		/// Set the returned response, its debug message and result code.
		/// </summary>
		/// <param name="response">The processed response.</param>
		/// <param name="debugMessage">The debug message attached by the server.</param>
		/// <param name="resultCode">The result code returned by the web service.</param>
		internal void SetResponse(IWebRpcResponse response, string debugMessage, int resultCode)
		{
			response.ThrowIfNull(nameof(response));

			Response = response;
			DebugMessage = debugMessage;
			ResultCode = resultCode;
		}

		/// <summary>
		/// Marks the handle as failed, because its response could not be processed.
		/// </summary>
		/// <param name="exception">The exception thrown while processing the response.</param>
		/// <param name="debugMessage">The debug message attached by the server.</param>
		/// <param name="resultCode">The result code returned by the web service.</param>
		internal void MarkProcessingFailed(Exception exception, string debugMessage, int resultCode)
		{
			exception.ThrowIfNull(nameof(exception));

			if (!IsDone)
			{
				ProcessingException = exception;
				DebugMessage = debugMessage;
				ResultCode = resultCode;
			}
		}

		/// <summary>
		/// Marks the handle as stopped, so that anything waiting on it can continue.
		/// </summary>
		internal void MarkStopped()
		{
			if (!IsDone)
			{
				IsStopped = true;
			}
		}

		/// <summary>
		/// Marks the handle as timed out, so that anything waiting on it can continue.
		/// </summary>
		internal void MarkTimedOut()
		{
			if (!IsDone)
			{
				IsTimedOut = true;
			}
		}
	}
}