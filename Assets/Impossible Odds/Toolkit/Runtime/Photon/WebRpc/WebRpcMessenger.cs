using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Concurrent;
using ExitGames.Client.Photon;
using ImpossibleOdds.Http;
using ImpossibleOdds.Runnables;
using ImpossibleOdds.Weblink;
using ImpossibleOdds.Serialization;
using Photon.Realtime;

namespace ImpossibleOdds.Photon.WebRpc
{

	/// <summary>
	/// A messenger for WebRPC calls sent over the Photon multiplayer package.
	/// Implements the IWebRpcCallback interface so that it can be registered in the Photon callback targets.
	/// </summary>
	public class WebRpcMessenger : WeblinkMessenger<IWebRpcRequest, IWebRpcResponse, WebRpcMessageHandle, WebRpcResponseTypeAttribute, WebRpcResponseCallbackAttribute>,
		IWebRpcCallback,
		IDisposable
	{
		private IWebRpcMessageConfigurator messageConfigurator;
		private readonly LoadBalancingClient photonClient;
		private readonly ConcurrentDictionary<object, WebRpcMessageHandle> pendingCalls;
		private readonly TimeoutRunnable timeoutRunnable;
		private TimeSpan timeout = TimeSpan.Zero;
		private Runner timeoutRunner = null;

		/// <summary>
		/// Raised when Photon reports that a WebRPC call failed without identifying which call it was,
		/// e.g. because the application isn't configured for WebRPC, too many requests are sent, or the web service failed.
		/// The pending call can't be matched to this error, so it only completes when its <see cref="Timeout"/> expires, or when it is stopped.
		/// </summary>
		public event Action<OperationResponse> onWebRpcError;

		/// <summary>
		/// How long to wait for a response before the call fails with its handle marked as timed out.
		/// Zero, the default, disables the timeout. When enabled, pending calls are checked every frame using the global runner.
		/// Note: Photon doesn't identify the call when it reports some errors. Without a timeout, those calls remain pending until stopped.
		/// </summary>
		public TimeSpan Timeout
		{
			get => timeout;
			set
			{
				if (value < TimeSpan.Zero)
				{
					throw new ArgumentOutOfRangeException(nameof(value), "The timeout cannot be negative.");
				}

				if (value > TimeSpan.Zero)
				{
					// Get the runner first: it can't be created outside Play Mode, and the timeout should only change when it can be ticked.
					if (timeoutRunner == null)
					{
						Runner runner = GlobalRunner.Get;
						runner.AddUpdate(timeoutRunnable);
						timeoutRunner = runner;
					}
				}
				else
				{
					RemoveTimeoutRunnable();
				}

				timeout = value;
			}
		}

		/// <summary>
		/// The configurator used by the messenger for handling the URL and body of the requests and incoming responses.
		/// Note: before switching the configurator, make sure all pending requests receive a response, or stop them.
		/// </summary>
		public IWebRpcMessageConfigurator MessageConfigurator
		{
			get => messageConfigurator;
			set
			{
				value.ThrowIfNull(nameof(value));
				if ((value != messageConfigurator) && (Count > 0))
				{
					throw new WebRpcException("Switching configurators while requests are still pending a response may cause requests to never complete. Stop all requests first before assigning a new configurator.");
				}

				messageConfigurator = value;
			}
		}

		public WebRpcMessenger(LoadBalancingClient photonClient)
		: this(photonClient, new DefaultMessageConfigurator())
		{ }

		public WebRpcMessenger(LoadBalancingClient photonClient, IWebRpcMessageConfigurator configurator)
		{
			photonClient.ThrowIfNull(nameof(photonClient));
			configurator.ThrowIfNull(nameof(configurator));

			this.photonClient = photonClient;
			this.messageConfigurator = configurator;
			this.pendingCalls = new ConcurrentDictionary<object, WebRpcMessageHandle>();
			this.timeoutRunnable = new TimeoutRunnable(this);

			photonClient.AddCallbackTarget(this);
		}

		/// <summary>
		/// Clears the messenger from the photon client. Pending calls are stopped, since they can't receive a response anymore.
		/// </summary>
		public void Dispose()
		{
			photonClient.RemoveCallbackTarget(this);
			RemoveTimeoutRunnable();
			StopAll();
		}

		/// <summary>
		/// Fails the calls that have been pending for longer than the timeout. Called every frame while a timeout is set.
		/// </summary>
		protected virtual void ExpireTimedOutCalls()
		{
			if (timeout <= TimeSpan.Zero)
			{
				return;
			}

			foreach (WebRpcMessageHandle handle in GetPendingRequestsOlderThan(timeout))
			{
				RemovePendingRequest(handle);
				handle.MarkTimedOut();
				HandleFailed(handle);
			}
		}

		private void RemoveTimeoutRunnable()
		{
			// The runner may already be destroyed, e.g. when the application quits.
			if (timeoutRunner != null)
			{
				timeoutRunner.RemoveUpdate(timeoutRunnable);
			}

			timeoutRunner = null;
		}

		/// <inheritdoc />
		public override WebRpcMessageHandle SendRequest(IWebRpcRequest request)
		{
			request.ThrowIfNull(nameof(request));

			// If the request is already pending, just return the existing handle. Nothing is sent, so the connection doesn't matter.
			if (TryGetMessageHandle(request, out WebRpcMessageHandle pendingHandle))
			{
				return pendingHandle;
			}

			if (!photonClient.IsConnectedAndReady)
			{
				throw new WebRpcException("Photon isn't connected. Cannot send out any requests.");
			}

			// WebRPC calls are only accepted by the Master Server and Game Server.
			if (photonClient.Server == ServerConnection.NameServer)
			{
				throw new WebRpcException("Photon is connected to the Name Server, which doesn't accept WebRPC calls. Wait until connected to the Master Server or Game Server.");
			}

			// Fail before anything is sent, rather than when the response arrives.
			ValidateRequest(request);

			return CustomOpWebRPC(request, messageConfigurator.GenerateRequestUri(request), messageConfigurator.GenerateRequestBody(request));
		}

		/// <inheritdoc />
		protected override void HandleStopped(WebRpcMessageHandle handle)
		{
			handle.ThrowIfNull(nameof(handle));
			handle.MarkStopped();
		}

		/// <inheritdoc />
		protected override void AddPendingRequest(WebRpcMessageHandle handle)
		{
			handle.ThrowIfNull(nameof(handle));

			base.AddPendingRequest(handle);
			pendingCalls[handle.RequestId] = handle;
		}

		/// <inheritdoc />
		protected override void RemovePendingRequest(IWebRpcRequest request)
		{
			request.ThrowIfNull(nameof(request));

			if (TryGetMessageHandle(request, out WebRpcMessageHandle handle))
			{
				pendingCalls.TryRemove(handle.RequestId, out _);
			}

			base.RemovePendingRequest(request);
		}

		/// <summary>
		/// Send a WebRPC operation through Photon. Since not all features are exposed through the
		/// Photon API, a custom send operation is created that applies missing features (e.g. encryption).
		/// </summary>
		/// <param name="request">The request to be sent.</param>
		/// <param name="uri">The request to be sent.</param>
		/// <param name="webRpcParams">The request to be sent.</param>
		/// <returns>A message handle when the request was delivered successfully to the Photon network.</returns>
		private WebRpcMessageHandle CustomOpWebRPC(IWebRpcRequest request, string uri, IDictionary webRpcParams)
		{
			request.ThrowIfNull(nameof(request));
			webRpcParams.ThrowIfNull(nameof(webRpcParams));
			uri.ThrowIfNullOrWhitespace(nameof(uri));

			// Generate the request identifier to identify the response.
			object requestId;
			do
			{
				requestId = messageConfigurator.GenerateAndApplyId(webRpcParams);
			} while (pendingCalls.ContainsKey(requestId));

			Dictionary<byte, object> opParameters = new Dictionary<byte, object>
			{
				{ ParameterCode.UriPath, uri },
				{ ParameterCode.WebRpcParameters, webRpcParams }
			};

			if (request.UseAuthCookie)
			{
				opParameters.Add(ParameterCode.EventForward, WebFlags.SendAuthCookieConst);
			}

			SendOptions options = SendOptions.SendReliable;
			options.Encrypt = request.UseEncryption;
			if (photonClient.LoadBalancingPeer.SendOperation(OperationCode.WebRpc, opParameters, options))
			{
				WebRpcMessageHandle messageHandle = new WebRpcMessageHandle(request, requestId);
				AddPendingRequest(messageHandle);
				return messageHandle;
			}
			else
			{
				throw new WebRpcException($"Failed to send request of type {request.GetType().Name} to {request.UriPath}.");
			}
		}

		/// <inheritdoc />
		void IWebRpcCallback.OnWebRpcResponse(OperationResponse rawResponse)
		{
			// Photon doesn't isolate its callback targets: an exception escaping here would skip the other targets.
			try
			{
				ProcessWebRpcResponse(rawResponse);
			}
			catch (Exception e)
			{
				Log.Exception(e);
			}
		}

		private void ProcessWebRpcResponse(OperationResponse rawResponse)
		{
			if (rawResponse == null)
			{
				return;
			}

			if (rawResponse.ReturnCode != ErrorCode.Ok)
			{
				HandleWebRpcError(rawResponse);
				return;
			}

			WebRpcResponse webRpcResponse = new WebRpcResponse(rawResponse);

			// Check whether the response Id can be found and matched to a pending call.
			if (webRpcResponse.Parameters == null)
			{
				return;
			}

			object responseId = messageConfigurator.GetResponseId(webRpcResponse.Parameters);
			if ((responseId == null) || !pendingCalls.TryGetValue(responseId, out WebRpcMessageHandle handle))
			{
				return;
			}

			RemovePendingRequest(handle);

			// A response that can't be processed fails the call, rather than leaving it pending forever.
			IWebRpcResponse response;
			try
			{
				response = InstantiateResponse(handle);
				messageConfigurator.ProcessResponseBody(response, webRpcResponse.Parameters);
			}
			catch (Exception e)
			{
				Log.Exception(e);
				handle.MarkProcessingFailed(e, webRpcResponse.Message, webRpcResponse.ResultCode);
				HandleFailed(handle);
				return;
			}

			handle.SetResponse(response, webRpcResponse.Message, webRpcResponse.ResultCode);

			if (response.IsSuccess)
			{
				HandleCompleted(handle);
			}
			else
			{
				HandleFailed(handle);
			}
		}

		/// <summary>
		/// Photon reports these errors without identifying the call, so they can't be matched to a pending call.
		/// </summary>
		private void HandleWebRpcError(OperationResponse rawResponse)
		{
			string reason;
			switch (rawResponse.ReturnCode)
			{
				case ErrorCode.InvalidOperation:
					reason = "Is the Photon application configured correctly?";
					break;
				case ErrorCode.HttpLimitReached:
					reason = "Too many requests/second are being sent out.";
					break;
				case ErrorCode.ExternalHttpCallFailed:
					reason = "Something went wrong on the web service.";
					break;
				default:
					reason = $"Photon returned error code {rawResponse.ReturnCode}.";
					break;
			}

			Log.Error($"A WebRPC call failed. {reason}\n{rawResponse.DebugMessage}");

			if (onWebRpcError == null)
			{
				return;
			}

			foreach (Delegate listener in onWebRpcError.GetInvocationList())
			{
				try
				{
					((Action<OperationResponse>)listener)(rawResponse);
				}
				catch (Exception e)
				{
					Log.Exception(e);
				}
			}
		}

		/// <summary>
		/// Checks for timed out calls every frame. Kept separate, so that the messenger doesn't expose a public Update method.
		/// </summary>
		private sealed class TimeoutRunnable : IRunnable
		{
			private readonly WebRpcMessenger messenger;

			public TimeoutRunnable(WebRpcMessenger messenger)
			{
				this.messenger = messenger;
			}

			public void Update()
			{
				messenger.ExpireTimedOutCalls();
			}
		}

		/// <summary>
		/// Default configurator for preparing and configuring WebRPC requests and responses.
		/// </summary>
		public class DefaultMessageConfigurator : IWebRpcMessageConfigurator
		{
			public const ushort MinimumIdLength = 4;
			public const ushort DefaultIdLength = 8;
			public const string DefaultRequestIdKey = "RequestId";
			public const string DefaultResponseIdKey = "ResponseId";
			protected const string IdGenerationPool = "ABCDEFGHIJKLMNPQRSTUVWXYabcdefghjklmnopqrstuvwxyz0123456789_-";

			protected readonly ISerializationDefinition bodyDefinition;
			protected readonly ISerializationDefinition urlDefinition;
			protected readonly string requestIdKey;
			protected readonly string responseIdKey;
			// Kept separate from UnityEngine.Random, so that generating identifiers doesn't change the game's random sequence.
			private readonly System.Random idRandom = new System.Random();
			private int generatedIdLength = DefaultIdLength;

			/// <summary>
			/// The length of generated identifiers.
			/// Must be at least 4 characters, or more.
			/// </summary>
			public virtual int GeneratedIdLength
			{
				get => generatedIdLength;
				set
				{
					if (value < MinimumIdLength)
					{
						throw new ArgumentOutOfRangeException($"The length of identifiers should at least be {MinimumIdLength} long as to prevent collision.");
					}

					generatedIdLength = value;
				}
			}

			/// <summary>
			/// Configurator with default options for serialization definitions used and the request and response identifier keys.
			/// </summary>
			public DefaultMessageConfigurator()
			: this(new WebRpcBodySerializationDefinition(), new WebRpcUrlSerializationDefinition(), DefaultRequestIdKey, DefaultResponseIdKey)
			{ }

			/// <summary>
			/// Configurator with default serialization definitions, but with customized request and response identifier keys.
			/// </summary>
			/// <param name="requestIdKey">The identifier key used for setting the identifier in outgoing requests.</param>
			/// <param name="responseIdKey">The identifier key used for searching in incoming response data.</param>
			public DefaultMessageConfigurator(string requestIdKey, string responseIdKey)
			: this(new WebRpcBodySerializationDefinition(), new WebRpcUrlSerializationDefinition(), requestIdKey, responseIdKey)
			{ }

			/// <summary>
			/// Configurator with customized serialization definitions and request and response identifier keys.
			/// </summary>
			/// <param name="bodyDefinition">The serialization definition used for processing the body of the requests and responses.</param>
			/// <param name="urlDefinition">The serialization definition used for processing the URI parameters of the request.</param>
			/// <param name="requestIdKey">The identifier key used for setting the identifier in outgoing requests.</param>
			/// <param name="responseIdKey">The identifier key used for searching in incoming response data.</param>
			public DefaultMessageConfigurator(ISerializationDefinition bodyDefinition, ISerializationDefinition urlDefinition, string requestIdKey = DefaultRequestIdKey, string responseIdKey = DefaultResponseIdKey)
			{
				bodyDefinition.ThrowIfNull(nameof(bodyDefinition));
				urlDefinition.ThrowIfNull(nameof(urlDefinition));
				requestIdKey.ThrowIfNullOrWhitespace(nameof(requestIdKey));
				responseIdKey.ThrowIfNullOrWhitespace(nameof(responseIdKey));

				this.bodyDefinition = bodyDefinition;
				this.urlDefinition = urlDefinition;
				this.requestIdKey = requestIdKey;
				this.responseIdKey = responseIdKey;
			}

			/// <inheritdoc />
			public virtual string GenerateRequestUri(IWebRpcRequest request)
			{
				request.ThrowIfNull(nameof(request));

				string requestUri = request.UriPath;
				if (string.IsNullOrEmpty(requestUri))
				{
					throw new WebRpcException("The path of the request is null or empty.");
				}

				// Append parameters, if any.
				IDictionary urlParams = Serializer.Serialize<IDictionary>(request, new SerializationContext(urlDefinition));
				if (urlParams != null)
				{
					requestUri = UrlUtilities.BuildUrlQuery(requestUri, urlParams);
				}

				return requestUri;
			}

			/// <inheritdoc />
			public virtual IDictionary GenerateRequestBody(IWebRpcRequest request)
			{
				request.ThrowIfNull(nameof(request));

				// Generate the WebRPC parameters, and if none were generated, create one.
				IDictionary webRpcParams = Serializer.Serialize<IDictionary>(request, new SerializationContext(bodyDefinition)) ?? new Dictionary<string, object>(1); // At least one, because the request ID will be appended still.

				return webRpcParams;
			}

			/// <inheritdoc />
			public virtual object GenerateAndApplyId(IDictionary requestBodyData)
			{
				requestBodyData.ThrowIfNull(nameof(requestBodyData));

				string requestId = GenerateRequestId();
				requestBodyData[requestIdKey] = requestId;
				return requestId;
			}

			/// <inheritdoc />
			public virtual object GetResponseId(IDictionary responseData)
			{
				responseData.ThrowIfNull(nameof(responseData));
				return responseData.Contains(responseIdKey) ? responseData[responseIdKey] : null;
			}

			/// <inheritdoc />
			public virtual void ProcessResponseBody(IWebRpcResponse response, IDictionary responseData)
			{
				response.ThrowIfNull(nameof(response));
				responseData.ThrowIfNull(nameof(responseData));
				Serializer.Deserialize(response, responseData, new SerializationContext(bodyDefinition));
			}

			/// <summary>
			/// Generates an identifier of the desired length and based on a pool of characters.
			/// Source; https://github.com/bolorundurowb/shortid
			/// </summary>
			/// <returns>An identifier composed of the characters in the character pool.</returns>
			private string GenerateRequestId()
			{
				char[] requestIdChars = new char[generatedIdLength];

				lock (idRandom)
				{
					for (int i = 0; i < requestIdChars.Length; ++i)
					{
						requestIdChars[i] = IdGenerationPool[idRandom.Next(IdGenerationPool.Length)];
					}
				}

				return new string(requestIdChars);
			}
		}
	}
}