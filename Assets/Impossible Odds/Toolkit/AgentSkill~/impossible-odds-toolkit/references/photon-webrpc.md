# Photon WebRPC

Namespace and assembly: `ImpossibleOdds.Photon.WebRpc`. Built on Weblink (see `weblink.md` for handles, pending requests and targeted callbacks), and reuses the HTTP module's URL handling. An `.asmdef` that uses it needs `ImpossibleOdds.Photon.WebRpc`, `ImpossibleOdds.Weblink`, `ImpossibleOdds.Serialization`, `ImpossibleOdds.Core` and Photon's `PhotonRealtime` (plus `PhotonUnityNetworking` to use `PhotonNetwork`). Photon's types come from `using Photon.Realtime;` (`LoadBalancingClient`), `using Photon.Pun;` (`PhotonNetwork`) and `using ExitGames.Client.Photon;` (`OperationResponse`).

**The assembly only compiles when `PHOTON_UNITY_NETWORKING` is defined**, which PUN 2 does once it's imported. Without Photon in the project, none of these types exist. Install PUN 2 rather than writing stubs.

A WebRPC call goes through Photon to the web service configured in the Photon dashboard. It's always a POST with a JSON body. Photon can forward the player's auth cookie, so the server knows which authenticated player made the call.

## Contents

- Requests
- Responses and request ids
- The messenger
- Waiting and results
- Timeouts and errors
- Custom serialization
- Pitfalls

## Requests

A request implements `IWebRpcRequest`:

- `string UriPath { get; }`: the path relative to the base URL set in the Photon dashboard, e.g. `"leaderboard/update"`. Not a full URL.
- `bool UseAuthCookie { get; }`: forward Photon's auth cookie to the server.
- `bool UseEncryption { get; }`: encrypt the call on the wire.

**The request class must be marked `[WebRpcObject]`**, because the messenger adds a request id to the body object. A `[WebRpcArray]` root can't hold it. Without the attribute, `SendRequest` throws a `SerializationException`.

```cs
[WebRpcObject, WebRpcResponseType(typeof(UpdateScoreResponse))]
public class UpdateScoreRequest : IWebRpcRequest
{
	[WebRpcUrlField("v")]
	private int apiVersion = 2;	// Appended to UriPath: leaderboard/update?v=2

	[WebRpcField("lbId")]
	private string leaderboardId;
	[WebRpcField("entry")]
	private ScoreEntry entry;

	public UpdateScoreRequest(string leaderboardId, ScoreEntry entry)
	{
		this.leaderboardId = leaderboardId;
		this.entry = entry;
	}

	public string UriPath => "leaderboard/update";
	public bool UseAuthCookie => true;
	public bool UseEncryption => true;
}

[WebRpcArray]
public class ScoreEntry
{
	[WebRpcIndex(0)]
	private int score;
	[WebRpcIndex(1)]
	private float[] checkpoints;
}
```

- `[WebRpcField]` takes an optional key: `[WebRpcField("lbId")]`. Without one, the member's name is used.
- `[WebRpcField]` works on fields and properties. `[WebRpcIndex]` and `[WebRpcUrlField]` are **fields only**: putting them on a property is a compile error.
- `[WebRpcUrlField]` values must be writable as text: primitives, `decimal`, `string`, enums, `DateTime`, `TimeSpan`, `Version`, `Guid`, `IPAddress`, `IPEndPoint`. Anything else throws a `SerializationException`. A `null` value is left out, and `bool` is written as `True`/`False`.
- Nested custom types need their own `[WebRpcObject]`/`[WebRpcArray]`.
- Null members are written as `null`. `NullValueHandling = NullValueHandling.Ignore` on a `[WebRpcField]`, or on the `WebRpcBodySerializationDefinition`, leaves them out. `[WebRpcRequired]` members are always written, and reading fails when they're missing. `[WebRpcUrlRequired]` does the same for URL parameters.
- Enums: `[WebRpcEnumString]` on the enum writes names instead of numbers, and `[WebRpcEnumAlias("...")]` renames a value.
- Callbacks: `[OnWebRpcSerializing]`, `[OnWebRpcSerialized]`, `[OnWebRpcDeserializing]`, `[OnWebRpcDeserialized]`.
- Inheritance: `[WebRpcType(typeof(SubType), Value = "alias")]` on the base class or interface (`jsi:type` key by default), or `[WebRpcTypeIndex]` for array types. It works the same as `[JsonType]`, see `json.md`.

## Responses and request ids

The **request** names its response type with `[WebRpcResponseType(typeof(TResponse))]`. The response implements `IWebRpcResponse`, whose `bool IsSuccess { get; }` decides whether the call completed or failed. Mark it `[WebRpcObject]` (or `[WebRpcArray]`) and its fields as for requests. It needs a parameterless constructor, which may be private.

```cs
[WebRpcObject]
public class UpdateScoreResponse : IWebRpcResponse
{
	[WebRpcField("rank")]
	private int rank = -1;

	public bool IsSuccess => rank >= 0;
	public int Rank => rank;
}
```

Photon doesn't tell which call a response belongs to, so the messenger matches them itself:

- It adds a generated id to the request body under `RequestId`, e.g. `{"lbId":"weekly","entry":[...],"RequestId":"x7Gk2pQa"}`.
- **The server must send that value back under `ResponseId`**, at the root of its response. A response without it, or with an unknown id, is ignored, and the request stays pending until it's stopped or times out.

The key names and the id length (8 by default, at least 4) can be changed through the message configurator, see below. Tell the user about this server requirement when they write the server side.

## The messenger

```cs
public class ScoreService : MonoBehaviour
{
	private WebRpcMessenger messenger;

	private void Awake()
	{
		messenger = new WebRpcMessenger(PhotonNetwork.NetworkingClient);
		messenger.Timeout = TimeSpan.FromSeconds(10);	// Play Mode only, see below.
		messenger.RegisterCallback(this);
	}

	private void OnDestroy()
	{
		messenger.RemoveCallback(this);
		messenger.Dispose();	// Unhooks from Photon and stops pending requests.
	}

	[WebRpcResponseCallback(typeof(UpdateScoreResponse))]
	private void OnScoreUpdated(WebRpcMessageHandle handle, UpdateScoreResponse response)
	{
		if (response == null)
		{
			// Timed out, or the response couldn't be read: see handle.IsTimedOut and handle.ProcessingException.
			return;
		}

		if (response.IsSuccess)
		{
			Log.Info($"New rank: {response.Rank}");
		}
	}
}
```

- The messenger takes a `LoadBalancingClient`, usually `PhotonNetwork.NetworkingClient`, and registers itself as one of its callback targets. **Always `Dispose` it**, or the client keeps a reference to it.
- `SendRequest` throws a `WebRpcException` when Photon isn't connected and ready, or is connected only to the Name Server. WebRPC calls need the Master Server or a Game Server, e.g. after `OnConnectedToMaster`.
- Notifications work as in Weblink: the `onMessageCompleted`/`onMessageFailed` events, targeted callbacks with `[WebRpcResponseCallback(typeof(TResponse))]` (parameters optional, in any order: handle, request, response), or yielding the handle. A call completes when its response's `IsSuccess` is true, and fails otherwise.
- Sending the same request object while it's pending returns the pending handle.

## Waiting and results

```cs
private IEnumerator UpdateScore(UpdateScoreRequest request)
{
	WebRpcMessageHandle handle = messenger.SendRequest(request);
	yield return handle;

	// Response is null when the call was stopped, timed out, or its response couldn't be read.
	if (handle.Response == null)
	{
		yield break;
	}

	if (!handle.Response.IsSuccess)
	{
		Log.Error($"The server rejected the update (result code {handle.ResultCode}): {handle.DebugMessage}");
		yield break;
	}

	UpdateScoreResponse response = (UpdateScoreResponse)handle.Response;
}
```

`WebRpcMessageHandle`:

- `IsDone`: a response arrived, or the call was stopped, timed out, or failed processing.
- `IsStopped`, `IsTimedOut`.
- `ProcessingException`: what went wrong while reading the response, e.g. data that doesn't fit the response class. `Response` is `null` then.
- `Response`: `null` unless a response was read. **Check it for `null` before using `IsSuccess`**: checking only `IsStopped` and `IsTimedOut` misses a processing failure.
- `ResultCode`: the web service's result code (0 is OK, -1 if none was returned). `DebugMessage`: the server's debug message, if any.
- `RequestId`: the generated id.

## Timeouts and errors

- By default a call waits forever. Set `messenger.Timeout` to a positive `TimeSpan` to fail calls without a response in time: they're reported as failed with `IsTimedOut` set and a `null` response. Set `TimeSpan.Zero` to turn it off again.
- **The timeout is checked every frame by the toolkit's `GlobalRunner`, so it can only be set in Play Mode.** Setting it outside Play Mode or while the application quits throws a `RunnablesException`, and a negative value throws an `ArgumentOutOfRangeException`.
- When Photon reports a failed WebRPC call (a misconfigured app, too many calls, an error on the web service), it doesn't say which call. The messenger logs the error and raises `onWebRpcError(OperationResponse)`, but can't match it to a request, so that request only ends by timing out or being stopped. This is the main reason to set a timeout.
- `Stop(request)` / `StopAll()` end calls without notifying anyone. A late response for them is ignored.

| When | What |
|---|---|
| Photon not connected, or only connected to the Name Server; empty `UriPath`; Photon refuses to send | `WebRpcException` from `SendRequest` |
| No `[WebRpcResponseType]`, or the type isn't an `IWebRpcResponse` | `WeblinkException` from `SendRequest` |
| Request not marked `[WebRpcObject]`, or a URL/body value that can't be serialized | `SerializationException` from `SendRequest` |
| The response data doesn't fit the response class | Logged: the call fails with `ProcessingException` set |
| Photon reports an error code | Logged plus `onWebRpcError`. The request stays pending. |

## Custom serialization

```cs
WebRpcMessenger.DefaultMessageConfigurator configurator = new WebRpcMessenger.DefaultMessageConfigurator(
	new WebRpcBodySerializationDefinition { NullValueHandling = NullValueHandling.Ignore },	// Body
	new WebRpcUrlSerializationDefinition(),	// URL parameters
	"requestId",	// Key the messenger writes the id under.
	"responseId");	// Key it expects the id back under.
configurator.GeneratedIdLength = 12;

WebRpcMessenger messenger = new WebRpcMessenger(PhotonNetwork.NetworkingClient, configurator);
```

- Passing `new JsonSerializationDefinition()` as the body definition lets request and response bodies use the JSON attributes instead.
- Don't pass the same definition for body and URL: the same fields would be written into both.
- `XmlSerializationDefinition` doesn't work here: Photon needs dictionaries and lists.
- Setting `MessageConfigurator` while calls are pending throws a `WebRpcException`.

## Pitfalls

- Forgetting `[WebRpcObject]` on the request: there's nowhere to put the request id, and `SendRequest` throws.
- `[WebRpcIndex]` or `[WebRpcUrlField]` on a property doesn't compile. Use a backing field.
- A server that doesn't echo the id under `ResponseId`: every call hangs until it times out.
- Using `handle.Response.IsSuccess` after checking only `IsStopped`/`IsTimedOut`: `Response` is also `null` when processing failed.
- Setting `Timeout` in edit-mode code or tests: it needs Play Mode.
- Sending before Photon reaches the Master Server, e.g. right after `ConnectUsingSettings`.
- Not disposing the messenger: it stays registered with the `LoadBalancingClient`.
