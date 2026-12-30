using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace ImpossibleOdds.Weblink
{
	/// <summary>
	/// Compares requests by reference. Requests are always classes, since a response type can only be defined on a class.
	/// </summary>
#if UNITY_6000_5_OR_NEWER
	// Not reset when entering Play Mode without a domain reload: constant data, the same in every Play session.
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	internal sealed class RequestIdentityComparer<T> : IEqualityComparer<T>
	{
		public static readonly RequestIdentityComparer<T> Instance = new RequestIdentityComparer<T>();

		public bool Equals(T x, T y)
		{
			return ReferenceEquals(x, y);
		}

		public int GetHashCode(T obj)
		{
			return RuntimeHelpers.GetHashCode(obj);
		}
	}

	/// <summary>
	/// An abstract messenger framework for matching outgoing requests with a single incoming response.
	/// </summary>
	/// <typeparam name="TRequest">Type of requests.</typeparam>
	/// <typeparam name="TResponse">Type of responses.</typeparam>
	/// <typeparam name="THandle">Type of handles.</typeparam>
	/// <typeparam name="TResponseAssoc">Type of the attribute that associates a request type with a response type.</typeparam>
	/// <typeparam name="TResponseCallback">Type of the attribute for invoking targeted callbacks.</typeparam>
#if UNITY_6000_5_OR_NEWER
	// Not reset when entering Play Mode without a domain reload: a monotonic clock for timeouts; only differences between its readings matter.
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	public abstract class WeblinkMessenger<TRequest, TResponse, THandle, TResponseAssoc, TResponseCallback> : IWeblinkMessenger<TRequest, TResponse, THandle>
	where TRequest : IWeblinkRequest
	where TResponse : IWeblinkResponse
	where THandle : IWeblinkMessageHandle<TRequest, TResponse>
	where TResponseAssoc : WeblinkResponseAttribute
	where TResponseCallback : WeblinkResponseCallbackAttribute
	{
		/// <inheritdoc />
		public event Action<THandle> onMessageCompleted;
		/// <inheritdoc />
		public event Action<THandle> onMessageFailed;

		// Requests are matched by identity: two distinct request objects are separate messages, even when they're equal,
		// and a request whose hash code changes while it is pending can still be found.
		private readonly ConcurrentDictionary<TRequest, PendingRequest> pendingRequests = new ConcurrentDictionary<TRequest, PendingRequest>(RequestIdentityComparer<TRequest>.Instance);
		private static readonly Stopwatch Clock = Stopwatch.StartNew();
		private readonly List<object> responseCallbacks = new List<object>();

		// Listeners subscribed through the non-generic interface are kept apart from the typed ones.
		// A variant delegate (e.g. Action<IWeblinkMessageHandle> assigned to Action<THandle>) cannot be
		// combined with delegates of the exact type, so mixing both in a single event would throw.
		private event Action<IWeblinkMessageHandle> onUntypedMessageCompleted;
		private event Action<IWeblinkMessageHandle> onUntypedMessageFailed;

		/// <inheritdoc />
		event Action<IWeblinkMessageHandle> IWeblinkMessenger.onMessageCompleted
		{
			add
			{
				value.ThrowIfNull(nameof(value));
				onUntypedMessageCompleted += value;
			}
			remove
			{
				value.ThrowIfNull(nameof(value));
				onUntypedMessageCompleted -= value;
			}
		}

		/// <inheritdoc />
		event Action<IWeblinkMessageHandle> IWeblinkMessenger.onMessageFailed
		{
			add
			{
				value.ThrowIfNull(nameof(value));
				onUntypedMessageFailed += value;
			}
			remove
			{
				value.ThrowIfNull(nameof(value));
				onUntypedMessageFailed -= value;
			}
		}

		/// <summary>
		/// The amount of pending registered requests.
		/// </summary>
		public int Count => pendingRequests.Count;

		/// <inheritdoc />
		public abstract THandle SendRequest(TRequest request);

		/// <inheritdoc />
		public void RegisterCallback(object callback)
		{
			callback.ThrowIfNull(nameof(callback));
			lock (responseCallbacks)
			{
				if (!responseCallbacks.Contains(callback))
				{
					responseCallbacks.Add(callback);
				}
			}
		}

		/// <inheritdoc />
		public void RemoveCallback(object callback)
		{
			callback.ThrowIfNull(nameof(callback));
			lock (responseCallbacks)
			{
				responseCallbacks.Remove(callback);
			}
		}

		/// <inheritdoc />
		public THandle GetMessageHandle(TRequest request)
		{
			request.ThrowIfNull(nameof(request));

			if (!pendingRequests.TryGetValue(request, out PendingRequest pending))
			{
				throw new WeblinkException("The request could not be found.");
			}

			return pending.handle;
		}

		/// <summary>
		/// Get the message handle for the request, if it is pending.
		/// </summary>
		/// <param name="request">The request for which to get the message handle.</param>
		/// <param name="handle">The message handle of the pending request, if found.</param>
		/// <returns>True if the request is pending, false otherwise.</returns>
		public bool TryGetMessageHandle(TRequest request, out THandle handle)
		{
			request.ThrowIfNull(nameof(request));
			bool found = pendingRequests.TryGetValue(request, out PendingRequest pending);
			handle = pending.handle;
			return found;
		}

		/// <inheritdoc />
		public bool IsPending(TRequest request)
		{
			request.ThrowIfNull(nameof(request));
			return pendingRequests.ContainsKey(request);
		}

		/// <inheritdoc />
		public virtual void Stop(TRequest request)
		{
			request.ThrowIfNull(nameof(request));

			if (pendingRequests.TryGetValue(request, out PendingRequest pending))
			{
				RemovePendingRequest(pending.handle);
				HandleStopped(pending.handle);
			}
		}

		/// <inheritdoc />
		public virtual void StopAll()
		{
			// The values are a snapshot, so removing pending requests while iterating is safe.
			foreach (PendingRequest pending in pendingRequests.Values)
			{
				RemovePendingRequest(pending.handle);
				HandleStopped(pending.handle);
			}
		}

		/// <summary>
		/// Adds the handle to the set of requests still pending a response.
		/// </summary>
		/// <param name="handle">The handle to add to the set of pending requests.</param>
		protected virtual void AddPendingRequest(THandle handle)
		{
			handle.ThrowIfNull(nameof(handle));
			ValidateRequest(handle.Request);

			if (!pendingRequests.TryAdd(handle.Request, new PendingRequest(handle, GetTime())))
			{
				throw new WeblinkException("A handle with the same request is already pending.");
			}
		}

		/// <summary>
		/// Get the handles that have been pending for at least the given amount of time.
		/// </summary>
		/// <param name="age">The minimum amount of time the handles should have been pending.</param>
		/// <returns>The handles pending for at least the given amount of time.</returns>
		protected List<THandle> GetPendingRequestsOlderThan(TimeSpan age)
		{
			TimeSpan now = GetTime();
			List<THandle> result = new List<THandle>();
			foreach (PendingRequest pending in pendingRequests.Values)
			{
				if ((now - pending.addedAt) >= age)
				{
					result.Add(pending.handle);
				}
			}

			return result;
		}

		/// <summary>
		/// The current time on a monotonic clock, used to keep track of how long requests have been pending.
		/// </summary>
		/// <returns>The current time.</returns>
		protected virtual TimeSpan GetTime()
		{
			return Clock.Elapsed;
		}

		/// <summary>
		/// Checks whether the request can be sent by this messenger, i.e. it has a response type defined.
		/// Implementations should call this before sending out the request, so that it fails before anything is sent,
		/// rather than when the response arrives. It is also checked when adding a pending request.
		/// </summary>
		/// <param name="request">The request to validate.</param>
		/// <exception cref="WeblinkException">Thrown when the request has no valid response type defined.</exception>
		protected virtual void ValidateRequest(TRequest request)
		{
			request.ThrowIfNull(nameof(request));

			Type requestType = request.GetType();
			Type responseType = WeblinkUtilities.GetResponseType<TResponseAssoc>(requestType);
			if (responseType == null)
			{
				throw new WeblinkException($"The request of type {requestType.Name} does not have a response type defined using {typeof(TResponseAssoc).Name}.");
			}

			if (!typeof(TResponse).IsAssignableFrom(responseType))
			{
				throw new WeblinkException($"The response type {responseType.Name} defined on request type {requestType.Name} does not implement {typeof(TResponse).Name}.");
			}
		}

		/// <summary>
		/// Removes the handle from the set of pending requests.
		/// </summary>
		/// <param name="handle">The handle to remove from the pending requests.</param>
		protected virtual void RemovePendingRequest(THandle handle)
		{
			handle.ThrowIfNull(nameof(handle));
			RemovePendingRequest(handle.Request);
		}

		/// <summary>
		/// Removes the pending handle associated with the given request.
		/// </summary>
		/// <param name="request">The request associated with the handle to be removed.</param>
		protected virtual void RemovePendingRequest(TRequest request)
		{
			request.ThrowIfNull(nameof(request));
			pendingRequests.TryRemove(request, out _);
		}

		/// <summary>
		/// Notifies interested parties the message is completed.
		/// An exception thrown by a callback or listener is logged, and doesn't prevent the others from being notified.
		/// </summary>
		/// <param name="handle">The handle that is completed.</param>
		protected virtual void HandleCompleted(THandle handle)
		{
			handle.ThrowIfNull(nameof(handle));
			InvokeResponseCallbacks(handle);
			InvokeListeners(onMessageCompleted, handle);
			InvokeListeners(onUntypedMessageCompleted, handle);
		}

		/// <summary>
		/// Notifies interested parties the message had an error.
		/// An exception thrown by a callback or listener is logged, and doesn't prevent the others from being notified.
		/// </summary>
		/// <param name="handle">The handle that failed.</param>
		protected virtual void HandleFailed(THandle handle)
		{
			handle.ThrowIfNull(nameof(handle));
			InvokeResponseCallbacks(handle);
			InvokeListeners(onMessageFailed, handle);
			InvokeListeners(onUntypedMessageFailed, handle);
		}

		/// <summary>
		/// Called when a pending handle got stopped, after it is removed from the pending requests.
		/// Implementations should cancel the underlying operation, release its resources and mark the handle as stopped,
		/// so that anything waiting on it can continue. No callbacks or events are invoked for stopped handles.
		/// </summary>
		/// <param name="handle">The handle that got stopped.</param>
		protected virtual void HandleStopped(THandle handle)
		{ }

		/// <summary>
		/// Creates a response instance of type associated with the request.
		/// </summary>
		/// <param name="handle">The handle for which a response should be instantiated.</param>
		/// <returns>A matching response object that can be used to apply the response values to.</returns>
		protected virtual TResponse InstantiateResponse(THandle handle)
		{
			handle.ThrowIfNull(nameof(handle));

			if (!WeblinkUtilities.IsResponseTypeDefined<TResponseAssoc>(handle.Request.GetType()))
			{
				throw new WeblinkException($"The request of type {handle.Request.GetType().Name} does not have a response type defined using {typeof(TResponseAssoc).Name}.");
			}

			Type responseType = WeblinkUtilities.GetResponseType<TResponseAssoc>(handle.Request.GetType());

			if (responseType.IsAbstract || responseType.IsInterface)
			{
				throw new WeblinkException($"Cannot create a response instance of type {responseType.Name} because it is abstract or an interface.");
			}

			// Instantiate a response
			return (TResponse)Activator.CreateInstance(responseType, true);
		}

		/// <summary>
		/// Invokes callback methods on registered callback objects.
		/// </summary>
		/// <param name="handle">The handle for which to invoke registered callbs.</param>
		protected virtual void InvokeResponseCallbacks(THandle handle)
		{
			handle.ThrowIfNull(nameof(handle));

			// Iterate over a snapshot, so that callbacks can register or remove callback objects
			// (including themselves) while being invoked, and other threads can do so safely too.
			object[] callbacks;
			lock (responseCallbacks)
			{
				callbacks = responseCallbacks.ToArray();
			}

			foreach (object callback in callbacks)
			{
				if (callback == null)
				{
					continue;
				}

				// Skip callback objects that were removed while iterating, e.g. by an earlier callback.
				lock (responseCallbacks)
				{
					if (!responseCallbacks.Contains(callback))
					{
						continue;
					}
				}

				// Exceptions thrown by the callback methods themselves are already isolated and logged per method.
				try
				{
					WeblinkUtilities.InvokeResponseCallback<TResponseCallback, TResponseAssoc>(callback, handle);
				}
				catch (Exception e)
				{
					Log.Exception(e);
				}
			}
		}

		private readonly struct PendingRequest
		{
			public readonly THandle handle;
			public readonly TimeSpan addedAt;

			public PendingRequest(THandle handle, TimeSpan addedAt)
			{
				this.handle = handle;
				this.addedAt = addedAt;
			}
		}

		private static void InvokeListeners<T>(Action<T> listeners, T handle)
		{
			if (listeners == null)
			{
				return;
			}

			foreach (Delegate listener in listeners.GetInvocationList())
			{
				try
				{
					((Action<T>)listener)(handle);
				}
				catch (Exception e)
				{
					Log.Exception(e);
				}
			}
		}

		/// <inheritdoc />
		IWeblinkMessageHandle IWeblinkMessenger.GetMessageHandle(IWeblinkRequest request)
		{
			request.ThrowIfNull(nameof(request));
			if (request is TRequest r)
			{
				return GetMessageHandle(r);
			}

			throw new ArgumentException(nameof(request));
		}

		/// <inheritdoc />
		bool IWeblinkMessenger.IsPending(IWeblinkRequest request)
		{
			request.ThrowIfNull(nameof(request));
			if (request is TRequest r)
			{
				return IsPending(r);
			}

			throw new ArgumentException(nameof(request));
		}

		/// <inheritdoc />
		IWeblinkMessageHandle IWeblinkMessenger.SendRequest(IWeblinkRequest request)
		{
			request.ThrowIfNull(nameof(request));
			if (request is TRequest r)
			{
				return SendRequest(r);
			}

			throw new ArgumentException(nameof(request));
		}

		/// <inheritdoc />
		void IWeblinkMessenger.Stop(IWeblinkRequest request)
		{
			request.ThrowIfNull(nameof(request));
			if (request is TRequest r)
			{
				Stop(r);
				return;
			}

			throw new ArgumentException(nameof(request));
		}
	}
}