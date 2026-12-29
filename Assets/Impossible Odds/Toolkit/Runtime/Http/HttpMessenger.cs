using System;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Networking;
using ImpossibleOdds.Weblink;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Json;

namespace ImpossibleOdds.Http
{
	public class HttpMessenger : WeblinkMessenger<IHttpRequest, IHttpResponse, HttpMessageHandle, HttpResponseTypeAttribute, HttpResponseCallbackAttribute>
	{
		/// <summary>
		/// The content type of the body of POST requests.
		/// </summary>
		public const string JsonContentType = "application/json";

		private IHttpMessageConfigurator messageConfigurator;

		/// <summary>
		/// The configurator being used for handling the URL, header and POST-body data.
		/// Note: before switching the configurator, make sure all pending requests receive a response, or stop them.
		/// </summary>
		public IHttpMessageConfigurator MessageConfigurator
		{
			get => messageConfigurator;
			set
			{
				value.ThrowIfNull(nameof(value));
				if ((value != messageConfigurator) && (Count > 0))
				{
					throw new HttpException("Switching configurators while requests are still pending a response may cause requests to never complete. Stop all requests first before assigning a new configurator.");
				}

				messageConfigurator = value;
			}
		}

		public HttpMessenger()
		: this(new DefaultMessageConfigurator())
		{ }

		public HttpMessenger(IHttpMessageConfigurator configurator)
		{
			configurator.ThrowIfNull(nameof(configurator));
			messageConfigurator = configurator;
		}

		/// <inheritdoc />
		public override HttpMessageHandle SendRequest(IHttpRequest request)
		{
			request.ThrowIfNull(nameof(request));

			// If it's already pending, then just return the existing handle.
			if (TryGetMessageHandle(request, out HttpMessageHandle pendingHandle))
			{
				return pendingHandle;
			}

			// Fail before anything is created or sent, rather than when the response arrives.
			ValidateRequest(request);

			UnityWebRequest unityRequest = GenerateWebRequest(request);
			HttpMessageHandle messageHandle = new HttpMessageHandle(request, unityRequest);
			AddPendingRequest(messageHandle);

			UnityWebRequestAsyncOperation webOp;
			try
			{
				webOp = unityRequest.SendWebRequest();
			}
			catch
			{
				// Don't leave a pending handle or an undisposed web request behind if sending fails.
				RemovePendingRequest(messageHandle);
				messageHandle.Dispose();
				throw;
			}

			if (!webOp.isDone)
			{
				webOp.completed += (op) => OnRequestCompleted(messageHandle);
			}
			else
			{
				// In case the operation completes immediately
				OnRequestCompleted(messageHandle);
			}

			return messageHandle;
		}

		private UnityWebRequest GenerateWebRequest(IHttpRequest request)
		{
			string url = messageConfigurator.GenerateRequestUrl(request);
			UnityWebRequest unityWebRequest;

			switch (request)
			{
				// Check whether the get request has a further specified type, e.g. texture or audio clip.
				case IHttpGetRequest getRequest when getRequest is IHttpGetAudioClipRequest audioClipRequest:
					unityWebRequest = UnityWebRequestMultimedia.GetAudioClip(url, audioClipRequest.AudioType);
					break;
				case IHttpGetRequest getRequest when getRequest is IHttpGetTextureRequest:
					unityWebRequest = UnityWebRequestTexture.GetTexture(url);
					break;
				case IHttpGetRequest getRequest when getRequest is IHttpGetAssetBundleRequest:
					unityWebRequest = UnityWebRequestAssetBundle.GetAssetBundle(url);
					break;
				case IHttpGetRequest _:
					unityWebRequest = UnityWebRequest.Get(url);
					break;
				case IHttpMultiPartPostRequest multiPartPostRequest:
					unityWebRequest = CreateMultiPartPostRequest(url, multiPartPostRequest);
					break;
				case IHttpPostRequest postRequest:
					unityWebRequest = CreatePostRequest(url, messageConfigurator.GenerateRequestPostBody(postRequest));
					break;
				case IHttpPutStringRequest putStringRequest:
					unityWebRequest = UnityWebRequest.Put(url, putStringRequest.PutData);
					break;
				case IHttpPutBinaryRequest putBinaryRequest:
					unityWebRequest = UnityWebRequest.Put(url, putBinaryRequest.PutData);
					break;
				case IHttpDeleteRequest _:
					// Unity's DELETE request has no download handler, so a response body would be lost.
					unityWebRequest = UnityWebRequest.Delete(url);
					unityWebRequest.downloadHandler = new DownloadHandlerBuffer();
					break;
				default:
					throw new HttpException($"Request of type {request.GetType().Name} could not be mapped to a supported type of {nameof(UnityWebRequest)}.");
			}

			// Don't leave an undisposed web request behind when generating the headers fails.
			try
			{
				ApplyRequestHeaders(unityWebRequest, messageConfigurator.GenerateRequestHeaders(request));
			}
			catch
			{
				unityWebRequest.Dispose();
				throw;
			}

			return unityWebRequest;
		}

		/// <summary>
		/// Creates a POST request that sends the body as-is, encoded as UTF-8 and with a JSON content type.
		/// </summary>
		private static UnityWebRequest CreatePostRequest(string url, string body)
		{
			UnityWebRequest unityWebRequest = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST)
			{
				downloadHandler = new DownloadHandlerBuffer()
			};

			if (!string.IsNullOrEmpty(body))
			{
				unityWebRequest.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body))
				{
					contentType = JsonContentType
				};
			}

			return unityWebRequest;
		}

		/// <summary>
		/// Creates a POST request that sends the form sections as multipart/form-data.
		/// </summary>
		private static UnityWebRequest CreateMultiPartPostRequest(string url, IHttpMultiPartPostRequest request)
		{
			if (request.FormSections == null)
			{
				throw new HttpException($"The multipart request of type {request.GetType().Name} has no form sections.");
			}

			return UnityWebRequest.Post(url, new List<IMultipartFormSection>(request.FormSections));
		}

		private static void ApplyRequestHeaders(UnityWebRequest unityWebRequest, IDictionary headerData)
		{
			if (headerData == null)
			{
				return;
			}

			foreach (DictionaryEntry header in headerData)
			{
				// Headers without a name or value are skipped, the same as URL parameters.
				string key = SerializationUtilities.PostProcessValue<string>(header.Key);
				string value = SerializationUtilities.PostProcessValue<string>(header.Value);
				if (string.IsNullOrEmpty(key) || (value == null))
				{
					continue;
				}

				unityWebRequest.SetRequestHeader(key, value);
			}
		}

		private void OnRequestCompleted(HttpMessageHandle handle)
		{
			// Ignore the completion when the handle was stopped. The same request may have been sent again
			// since then, so only proceed when this exact handle is the pending one.
			if (!TryGetMessageHandle(handle.Request, out HttpMessageHandle pendingHandle) || !ReferenceEquals(pendingHandle, handle))
			{
				return;
			}

			RemovePendingRequest(handle);
			handle.MarkCompleted();

			// The web request stays alive while callbacks and events are invoked, so they can still inspect it,
			// and is always disposed afterwards, also when processing the response or a listener throws.
			try
			{
				if (handle.IsError)
				{
					HandleFailed(handle);
					return;
				}

				// A response that can't be processed fails the request, rather than leaving it without notifications.
				IHttpResponse response;
				try
				{
					response = ProcessResponse(handle);
				}
				catch (Exception e)
				{
					Log.Exception(e);
					handle.MarkProcessingFailed(e);
					HandleFailed(handle);
					return;
				}

				handle.Response = response;
				HandleCompleted(handle);
			}
			finally
			{
				handle.Dispose();
			}
		}

		private IHttpResponse ProcessResponse(HttpMessageHandle handle)
		{
			UnityWebRequest webOp = handle.WebRequest;
			IHttpResponse response = InstantiateResponse(handle);
			messageConfigurator.ProcessResponseHeaders(response, webOp.GetResponseHeaders());

			switch (response)
			{
				// If the response expects structured data to be returned,
				case IHttpStructuredResponse structuredResponse when !string.IsNullOrWhiteSpace(webOp.downloadHandler.text):
					messageConfigurator.ProcessResponsePostBody(structuredResponse, webOp.downloadHandler.text);
					break;
				case IHttpAudioClipResponse audioClipResponse:
					audioClipResponse.AudioClip = DownloadHandlerAudioClip.GetContent(webOp);
					break;
				case IHttpTextureResponse textureResponse:
					textureResponse.Texture = DownloadHandlerTexture.GetContent(webOp);
					break;
				case IHttpAssetBundleResponse assetBundleResponse:
					assetBundleResponse.AssetBundle = DownloadHandlerAssetBundle.GetContent(webOp);
					break;
				case IHttpCustomResponse customResponse:
					customResponse.ProcessResponse(webOp);
					break;
			}

			return response;
		}

		/// <summary>
		/// Aborts the web request of the stopped handle and disposes it.
		/// </summary>
		/// <param name="handle">The handle that got stopped.</param>
		protected override void HandleStopped(HttpMessageHandle handle)
		{
			handle.ThrowIfNull(nameof(handle));
			handle.MarkStopped();
			handle.Dispose();
		}

		/// <summary>
		/// Default configurator for preparing and configuring Http requests and responses.
		/// This configurator will use the JsonProcessor to transform the data for POST-type requests and responses.
		/// </summary>
		public class DefaultMessageConfigurator : IHttpMessageConfigurator
		{
			protected readonly ISerializationDefinition urlDefinition;
			protected readonly ISerializationDefinition headerDefinition;
			protected readonly ISerializationDefinition bodyDefinition;
			protected readonly StringBuilder processingCache = new StringBuilder();
			protected readonly JsonOptions jsonOptions;

			/// <summary>
			/// Configurator with default serialization definitions for the URL, headers and body of the requests and responses.
			/// </summary>
			public DefaultMessageConfigurator()
			: this(new HttpBodySerializationDefinition(), new HttpUrlSerializationDefinition(), new HttpHeaderSerializationDefinition())
			{ }

			/// <summary>
			/// Configurator with customized serialization definitions for the URL, headers and body of the requests and responses.
			/// </summary>
			/// <param name="bodyDefinition"></param>
			/// <param name="urlDefinition"></param>
			/// <param name="headerDefinition"></param>
			public DefaultMessageConfigurator(ISerializationDefinition bodyDefinition, ISerializationDefinition urlDefinition, ISerializationDefinition headerDefinition)
			{
				bodyDefinition.ThrowIfNull(nameof(bodyDefinition));
				urlDefinition.ThrowIfNull(nameof(urlDefinition));
				headerDefinition.ThrowIfNull(nameof(headerDefinition));

				this.bodyDefinition = bodyDefinition;
				this.urlDefinition = urlDefinition;
				this.headerDefinition = headerDefinition;

				// Configure the JSON processing to use the Http Body serialization definition
				// instead of the default JSON serialization definition.
				jsonOptions = new JsonOptions
				{
					CompactOutput = true,
					SerializationDefinition = bodyDefinition
				};
			}

			/// <inheritdoc />
			public virtual string GenerateRequestUrl(IHttpRequest request)
			{
				request.ThrowIfNull(nameof(request));
				IDictionary urlParams = Serializer.Serialize<IDictionary>(request, new SerializationContext(urlDefinition));

				if ((urlParams == null) || (urlParams.Count == 0))
				{
					return request.URL;
				}

				return UrlUtilities.BuildUrlQuery(request.URL, urlParams);
			}

			/// <inheritdoc />
			public virtual IDictionary GenerateRequestHeaders(IHttpRequest request)
			{
				request.ThrowIfNull(nameof(request));
				return Serializer.Serialize<IDictionary>(request, new SerializationContext(headerDefinition));
			}

			/// <inheritdoc />
			public virtual string GenerateRequestPostBody(IHttpPostRequest request)
			{
				request.ThrowIfNull(nameof(request));

				JsonProcessor.Serialize(request, processingCache, jsonOptions);
				string result = processingCache.ToString();
				processingCache.Clear();

				return result;
			}

			/// <inheritdoc />
			public virtual void ProcessResponseHeaders(IHttpResponse response, IDictionary headers)
			{
				response.ThrowIfNull(nameof(response));

				if ((headers != null) && (headers.Count > 0))
				{
					Serializer.Deserialize(response, headers, new SerializationContext(headerDefinition));
				}
			}

			/// <inheritdoc />
			public virtual void ProcessResponsePostBody(IHttpStructuredResponse response, string postBodyData)
			{
				response.ThrowIfNull(nameof(response));
				postBodyData.ThrowIfNullOrWhitespace(nameof(postBodyData));
				JsonProcessor.Deserialize(response, postBodyData, jsonOptions);
			}
		}
	}
}