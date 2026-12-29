# Weblink

Namespace and assembly: `ImpossibleOdds.Weblink`.

Weblink is an abstract request/response framework. A messenger sends request objects, keeps track of the ones awaiting a response, matches incoming responses to them, and notifies callbacks and listeners. The toolkit's HTTP messenger (`ImpossibleOdds.Http`) and Photon WebRPC messenger are built on it.

**Most projects use the HTTP messenger (`references/http.md`) or the Photon WebRPC messenger (`references/photon-webrpc.md`) rather than Weblink directly.** This reference covers the shared concepts (handles, response types, callbacks) and building a messenger of your own.

## Requests, responses and the response type

A request implements `IWeblinkRequest`, a response `IWeblinkResponse`. Each messenger defines an attribute deriving from `WeblinkResponseAttribute`, placed on the request class to name its response type:

```cs
public sealed class SocketResponseTypeAttribute : WeblinkResponseAttribute
{
	public SocketResponseTypeAttribute(Type responseType)
	: base(responseType)
	{ }
}

[SocketResponseType(typeof(LoginResponse))]
public class LoginRequest : SocketRequest
{
	public string UserName { get; set; }
}

public class LoginResponse : SocketResponse
{
	public string SessionToken { get; set; }
}
```

- The response type must implement `IWeblinkResponse`, and can't be abstract or an interface.
- The attribute is class-only, and is also picked up from base classes: the closest one to the request type wins.
- `WeblinkUtilities.GetResponseType<TAttribute>(requestType)` returns the response type, or `null`.

## Message handles

`SendRequest` returns a handle (`IWeblinkMessageHandle`, or the generic `IWeblinkMessageHandle<TRequest, TResponse>`) with `Request`, `Response`, `IsDone` and `IsStopped`.

- `IsDone` is true when the message completed, failed or was stopped.
- A handle is an `IEnumerator`, so a coroutine can `yield return handle;` and continue once `IsDone`.
- After a stop, `Response` stays `null`. Check `IsStopped` before using it.

```cs
private IEnumerator Login(LoginRequest request)
{
	THandle handle = messenger.SendRequest(request);
	yield return handle;

	if (handle.IsStopped)
	{
		yield break;
	}

	// Inspect handle.Response here. It can be null for a failed message.
}
```

## Getting notified

Three ways, all invoked for both completed and failed messages, except where noted:

1. Yield or poll the handle, as above.
2. Subscribe to the messenger's `onMessageCompleted` / `onMessageFailed` events.
3. Register an object with `messenger.RegisterCallback(obj)` (and `RemoveCallback(obj)` when done). Its methods marked with the messenger's callback attribute (deriving from `WeblinkResponseCallbackAttribute`) are invoked for that response type and its subtypes. Parameters are optional and in any order: the request, the response and/or the handle, with their concrete types.

```cs
[SocketResponseCallback(typeof(LoginResponse))]
private void OnLogin(LoginRequest request, LoginResponse response)
{
	// response is null when the message failed.
}
```

An exception thrown by a callback or listener is logged, and doesn't stop the others from being notified. Stopped messages notify nobody.

## Pending requests

- Requests are matched **by reference**. Two request objects are two messages, even with equal data. One request object can only be pending once at a time: send a new instance for a second, parallel request.
- `IsPending(request)`, `TryGetMessageHandle(request, out handle)`. `GetMessageHandle` throws a `WeblinkException` when the request isn't pending.
- `Stop(request)` and `StopAll()` remove the requests and mark their handles stopped. No callbacks or events follow.

## Building a messenger

Derive from `WeblinkMessenger<TRequest, TResponse, THandle, TResponseAssoc, TResponseCallback>` and implement `SendRequest`. The base class tracks pending requests and dispatches notifications. The flow its HTTP implementation follows:

```cs
public override SocketMessageHandle SendRequest(SocketRequest request)
{
	// Already pending: hand back the existing handle.
	if (TryGetMessageHandle(request, out SocketMessageHandle pending))
	{
		return pending;
	}

	ValidateRequest(request);	// Fails now, not when the response arrives, if no valid response type is defined.

	SocketMessageHandle handle = new SocketMessageHandle(request);
	AddPendingRequest(handle);

	try
	{
		connection.Send(Serialize(request));
	}
	catch
	{
		RemovePendingRequest(handle);	// Don't leave a pending handle behind.
		throw;
	}

	return handle;
}

private void OnResponseReceived(SocketRequest request, string data, bool isError)
{
	if (!TryGetMessageHandle(request, out SocketMessageHandle handle))
	{
		return;	// Stopped in the meantime.
	}

	RemovePendingRequest(handle);
	handle.MarkDone();	// Your handle's own state: IsDone must be true before anyone is notified.

	if (isError)
	{
		HandleFailed(handle);
		return;
	}

	handle.Response = InstantiateResponse(handle);	// Creates the response type defined on the request.
	Deserialize(data, handle.Response);
	HandleCompleted(handle);
}

protected override void HandleStopped(SocketMessageHandle handle)
{
	handle.MarkStopped();	// Set IsStopped and IsDone, so a coroutine waiting on it continues.
	// Cancel the underlying operation and release its resources here.
}
```

- `GetPendingRequestsOlderThan(TimeSpan)` with an overridable `GetTime()` helps to implement timeouts.
- `WeblinkUtilities.InvokeResponseCallback(target, handle)` does the attribute-based callback dispatch for one target, if you need it outside the base class.
- The handle's `IEnumerator.MoveNext` should return `!IsDone`, so a stopped message doesn't keep a coroutine waiting forever.
