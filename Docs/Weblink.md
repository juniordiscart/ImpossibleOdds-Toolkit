# ![Impossible Odds Logo][Logo] C# Toolkit - Weblink

The `ImpossibleOdds.Weblink` namespace contains a general purpose messaging framework. It packs request objects and waits for incoming responses. When a response is received, it matches it to the request it belongs to and lets you know new data is available.

**Note**: everything described below is implemented abstractly for which a custom and solid implementation should be provided based on the intended use case. For example, the [HTTP][Http] and [Photon WebRPC][PhotonWebRPC] tools in this toolkit are built on top of this framework. If you think these tools could be useful to you, you can check them out as a guide for implementation as well.

## Messenger

The _Messenger_ concept in this Weblink framework basically keeps a register of requests that have been sent out and are awaiting a response. When it receives response data it will look up the request it belongs to and hand it back over to the caller or any other interested party.

A complete custom messenger class can be created using the `IWeblinkMessenger` interface. There's also a generic variant of this interface that already places certain requirements on the type parameters. It requests that you implement the following functionality:

* Send out a request, depending on the intended use case of the custom implementation.
* Stop a request from processing a future incoming response.
* Check whether a request is still awaiting a response.
* Retrieve a message handle for a pending request.
* Implement a callback system.

The abstract `WeblinkMessenger` class provides a bare bones implementation of this interface already. It keeps track of the pending requests and notifies any interested parties when a message completes or fails. What's left for you is to implement the `SendRequest` method, and to call `HandleCompleted` or `HandleFailed` when the outcome of a request is known.

A few things to keep in mind when building on top of the `WeblinkMessenger` class:

* Requests are matched by reference. Two different request objects are always two separate messages, even when they hold the same data. The same request object can only be pending once at a time.
* Call `ValidateRequest` in your `SendRequest` implementation before sending anything out. It checks that the request has a valid response type defined, so that a faulty request fails right away rather than when its response arrives.
* `GetMessageHandle` throws a `WeblinkException` when the request isn't pending. Use `TryGetMessageHandle` when you're not sure.
* `Stop` and `StopAll` remove the requests from the set of pending requests and mark their handles as stopped. No callbacks or events are invoked for stopped requests. Override `HandleStopped` to cancel the underlying operation and mark your handle as stopped.
* An exception thrown by one of the callbacks or event listeners is logged, and doesn't prevent the others from being notified.

## Message Handles

A messenger is required to return a `IWeblinkMessageHandle` when a request is sent out. This message handle is a simple data structure that provides access to the request that was sent as well as the future incoming response. A generic variant of this interface is also available that restricts the types that can be used to those that implement the `IWeblinkRequest` and `IWeblinkResponse` interfaces.

Each handle has the following status properties:

* `IsDone` is true when the message has completed, failed, or was stopped.
* `IsStopped` is true when the message was stopped before it could complete.

The handle also implements the `IEnumerator` interface which should make it yieldable in coroutines. It should keep the coroutine waiting until `IsDone` is true, so that a stopped request doesn't keep it waiting forever.

## Response Mapping

One of the tasks the messenger also takes on is to map any request it sends out to any response data that comes in, and processes it to a usable object. A request class should be marked with a single attribute that defines the type of the response it is to be associated with. This attribute derives from the abstract `WeblinkResponseAttribute` class, and each messenger implementation defines its own, e.g. the `HttpResponseType` attribute of the [HTTP][Http] tool.

```cs
public sealed class MyResponseTypeAttribute : WeblinkResponseAttribute
{
	public MyResponseTypeAttribute(Type responseType)
	: base(responseType)
	{ }
}
```

```cs
[MyResponseType(typeof(MyResponse))]
public class MyRequest : IWeblinkRequest
{ }

public class MyResponse : IWeblinkResponse
{ }
```

The response type is required to implement the `IWeblinkResponse` interface, and can't be abstract or an interface. The attribute can only be placed on classes, and is also picked up from base classes of the request, where the one closest to the request's own type takes precedence.

Whenever a response comes in and it is successfully mapped to a registered request, it will instantiate such a response object and attempt to unwrap the incoming data to the structure of the response object.

The `GetResponseType` method found in the static `WeblinkUtilities` class can be of help with this. Given the type of the request object, it will look for the attribute and return the type of the response that should get instantiated, or `null` when none is defined.

## Callbacks

The messenger class provides several ways to get notified when a response comes in. The most advanced of these notification systems is the custom callback system. Any object can register itself with the messenger. These objects can mark their methods with a callback attribute, which defines that a method is interested in processing a specific kind of response. Just like the response type attribute, this attribute derives from the abstract `WeblinkResponseCallbackAttribute` class, and each messenger implementation defines its own.

The list of parameters of such a method can contain the fully type-qualified request and/or response as well as the message handle. Each parameter is optional and may appear in any order.

```cs
[MyResponseCallback(typeof(MyResponse))]
private void MyResponseHandle(MyRequest request, MyResponse response, IWeblinkMessageHandle messageHandle)
{
	// Handle response of type MyResponse.
}
```

A callback method is also invoked for responses that derive from the type it's interested in. Callbacks are invoked for failed messages as well, in which case the response may be `null`.

Callback objects can register or remove other callback objects, or themselves, while being invoked. An object registered while the callbacks are invoked is only notified of later messages, and an object removed while the callbacks are invoked isn't notified anymore, also when it was still to be notified of the current message.

This callback mechanism can easily be implemented using the `InvokeResponseCallback` method found in the static `WeblinkUtilities` class. It takes a target object (the object interested in receiving a callback) and the completed message handle. It will scan the target object for methods marked with the callback attribute and invoke any for which the response type matches. An exception thrown by one of these methods is logged, and doesn't prevent the remaining ones from being invoked.

[Logo]: ./Images/ImpossibleOddsLogo.png
[Http]: ./Http.md
[PhotonWebRPC]: ./PhotonWebRPC.md
