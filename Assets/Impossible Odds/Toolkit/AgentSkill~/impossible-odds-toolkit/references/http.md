# HTTP

Namespace and assembly: `ImpossibleOdds.Http`. Built on Weblink (see `weblink.md` for the shared concepts: handles, pending requests, targeted callbacks). An `.asmdef` that uses it needs `ImpossibleOdds.Http`, `ImpossibleOdds.Weblink` (the messenger's base class lives there) and `ImpossibleOdds.Serialization` (for `SerializationException` and `NullValueHandling`), plus `ImpossibleOdds.Core`.

Requests are plain classes that describe a call. `HttpMessenger` turns them into `UnityWebRequest`s, sends them, and fills in the response object the request names.

## Contents

- Request kinds
- URL parameters and headers
- POST body
- Responses
- Sending and waiting
- Errors
- Custom serialization
- Pitfalls

## Request kinds

Every request implements `IHttpRequest`, which has one member: `string URL { get; }`. Implement exactly one of these interfaces to choose the kind of call:

| Interface | Sends | Extra member |
|---|---|---|
| `IHttpGetRequest` | GET | - |
| `IHttpGetTextureRequest` | GET, downloads a texture | - |
| `IHttpGetAudioClipRequest` | GET, downloads an audio clip | `AudioType AudioType { get; }` |
| `IHttpGetAssetBundleRequest` | GET, downloads an asset bundle | - |
| `IHttpPostRequest` | POST, JSON body from the request's marked fields | - |
| `IHttpMultiPartPostRequest` | POST, `multipart/form-data` | `IEnumerable<IMultipartFormSection> FormSections { get; }` |
| `IHttpPutStringRequest` | PUT, the text as is | `string PutData { get; }` |
| `IHttpPutBinaryRequest` | PUT, the bytes as is | `byte[] PutData { get; }` |
| `IHttpDeleteRequest` | DELETE, the response body is kept | - |

Other HTTP verbs (PATCH, HEAD, ...) aren't supported.

## URL parameters and headers

Mark **fields** with `[HttpUrlField]` or `[HttpHeaderField]`. The name defaults to the field name. Pass one to change it. No class-level attribute is needed for these.

```cs
[HttpResponseType(typeof(LeaderboardResponse))]
public class GetLeaderboardRequest : IHttpGetRequest
{
	[HttpUrlField("debug")]
	private bool includeDebugInfo = false;
	[HttpUrlField]
	private string platform = "steam";
	[HttpHeaderField("X-Game-Version")]
	private string gameVersion = "1.0";

	public string URL => "https://example.com/leaderboard?page=2";
}
// GET https://example.com/leaderboard?page=2&debug=False&platform=steam
// with the header X-Game-Version: 1.0
```

- A query string already in `URL` is kept, and the parameters are appended and escaped.
- A parameter or header whose value is `null` is left out. An empty value is kept (`name=` in the URL).
- Values must be writable as text: primitives, `decimal`, `string`, enums, `DateTime`, `TimeSpan`, `Version`, `Guid`, `IPAddress`, `IPEndPoint`. Anything else (a `Vector3`, a list, your own class) throws a `SerializationException` from `SendRequest`.
- `bool` is written as `True`/`False`. If the server expects `true`/`1`, use a `string` or `int` field.
- `[HttpUrlRequired]` and `[HttpHeaderRequired]` make a parameter mandatory.
- **Response headers:** `[HttpHeaderField]` fields on the response class are filled from the response's headers.

## POST body

The request class of an `IHttpPostRequest` must be marked `[HttpBodyObject]` (JSON object) or `[HttpBodyArray]` (JSON array). Without it, `SendRequest` throws a `SerializationException`. The body is sent UTF-8 encoded as `application/json`.

```cs
[HttpBodyObject, HttpResponseType(typeof(SubmitScoreResponse))]
public class SubmitScoreRequest : IHttpPostRequest
{
	[HttpUrlField("v")]
	private int apiVersion = 2;	// URL and header fields work on POST requests too.

	[HttpBodyField("leaderboardId")]
	private string leaderboardId;
	[HttpBodyField]	// Key defaults to the field name: "entry".
	private ScoreEntry entry;

	public string URL => "https://example.com/scores";
}

[HttpBodyArray]
public class ScoreEntry
{
	[HttpBodyIndex(0)]
	private int score;
	[HttpBodyIndex(1)]
	private float time;
}
// {"leaderboardId":"weekly","entry":[1200,63.5]}
```

- **Fields only.** `[HttpBodyField]`, `[HttpBodyIndex]`, `[HttpUrlField]` and `[HttpHeaderField]` can't be placed on properties, unlike `[JsonField]`. Putting one on a property is a compile error.
- Nested custom types need their own `[HttpBodyObject]`/`[HttpBodyArray]`.
- The body supports the same values as the toolkit's JSON: primitives, strings, enums, lists, arrays, dictionaries, Unity vectors, quaternions and colors, `DateTime`, `Guid`, `IPAddress`, and anonymous types (`new { id = 5 }`, write-only).
- Null members are written as `null`. `NullValueHandling = NullValueHandling.Ignore` on a `[HttpBodyField]`, or on the `HttpBodySerializationDefinition`, leaves them out. `[HttpBodyRequired]` members are always written, and reading fails when they're missing.
- Enums: `[HttpEnumString]` on the enum writes names instead of numbers, and `[HttpEnumAlias("...")]` on a value renames it.
- Callbacks: `[OnHttpBodySerializing]`, `[OnHttpBodySerialized]`, `[OnHttpBodyDeserializing]`, `[OnHttpBodyDeserialized]` on methods.
- Inheritance: `[HttpType(typeof(SubType), Value = "alias")]` on the base class or interface adds the type under the `jsi:type` key. For `[HttpBodyArray]` types, use `[HttpTypeIndex(typeof(SubType), IndexOverride = n)]`. It works the same as `[JsonType]`, see `json.md`.

## Responses

The **request** names its response type with `[HttpResponseType(typeof(TResponse))]`. Without it, or when that type doesn't implement `IHttpResponse`, `SendRequest` throws a `WeblinkException` right away.

The response class needs a parameterless constructor, which may be private. The messenger creates it with that constructor, so field initializers run. What it receives depends on the interface it implements:

| Interface | What the messenger does on success |
|---|---|
| `IHttpResponse` | Nothing beyond creating it and filling `[HttpHeaderField]` fields from the response headers. |
| `IHttpStructuredResponse` | Reads the JSON body into its `[HttpBodyField]`/`[HttpBodyIndex]` fields. The class needs `[HttpBodyObject]` or `[HttpBodyArray]`. An empty body is skipped. |
| `IHttpTextureResponse` | Sets `Texture2D Texture { get; set; }`. Pair it with `IHttpGetTextureRequest`. |
| `IHttpAudioClipResponse` | Sets `AudioClip AudioClip { get; set; }`. Pair it with `IHttpGetAudioClipRequest`. |
| `IHttpAssetBundleResponse` | Sets `AssetBundle AssetBundle { get; set; }`. Pair it with `IHttpGetAssetBundleRequest`. |
| `IHttpCustomResponse` | Calls `ProcessResponse(UnityWebRequest request)`: decode the raw data yourself. Don't keep the web request: the messenger disposes it afterwards. |

```cs
[HttpBodyObject]
public class SubmitScoreResponse : IHttpStructuredResponse
{
	[HttpBodyField("rank")]
	private int rank;
	[HttpHeaderField("X-Request-Id")]
	private string requestId;	// Filled from the response headers.

	public int Rank => rank;
}
```

A response is only processed for a successful call: network errors and non-2xx status codes skip it.

## Sending and waiting

```cs
public class ScoreService : MonoBehaviour
{
	private readonly HttpMessenger messenger = new HttpMessenger();

	public IEnumerator Submit(SubmitScoreRequest request)
	{
		HttpMessageHandle handle = messenger.SendRequest(request);
		yield return handle;	// The handle is an IEnumerator.

		if (handle.IsStopped)
		{
			yield break;	// Stopped: no response, no callbacks.
		}

		if (handle.IsError)
		{
			Log.Error($"Submitting the score failed ({handle.ResponseCode}): {handle.Error}");
			yield break;
		}

		SubmitScoreResponse response = (SubmitScoreResponse)handle.Response;
		Log.Info($"New rank: {response.Rank}");
	}

	private void OnDestroy()
	{
		messenger.StopAll();	// Aborts the web requests. No callbacks follow.
	}
}
```

`HttpMessageHandle`:

- `IsDone`: completed, failed or stopped.
- `IsError`: a network error, a non-2xx status, or a response that couldn't be processed.
- `IsStopped`: stopped by `Stop`/`StopAll` before it finished.
- `ResponseCode`, `Error`: the HTTP status code and the error message.
- `ProcessingException`: what went wrong while reading the response, e.g. invalid JSON or data that doesn't fit. `IsError` is true then, and `Response` is `null`.
- `Response`: `null` unless the call succeeded.
- `WebRequest`: the `UnityWebRequest` while in flight, e.g. for `downloadProgress`. It's disposed once the callbacks have run, after which it's `null`.

Other ways to be notified, for both successful and failed calls:

- `messenger.onMessageCompleted` / `messenger.onMessageFailed` events, which receive the `HttpMessageHandle`.
- Targeted callbacks: `messenger.RegisterCallback(this)`, then methods marked `[HttpResponseCallback(typeof(SubmitScoreResponse))]`. Parameters are optional and in any order: the handle, the concrete request, the concrete response. The response parameter is `null` for a failed call, so check `handle.IsError` first. Call `RemoveCallback(this)` when done.

Sending the same request **object** again while it's pending returns the pending handle. Send a new instance for a second call. There's no built-in timeout: track the time yourself and call `messenger.Stop(request)`.

## Errors

| When | What |
|---|---|
| No `[HttpResponseType]`, or the type isn't an `IHttpResponse` | `WeblinkException` from `SendRequest` |
| A URL or header value of an unsupported type, a POST request without `[HttpBodyObject]`/`[HttpBodyArray]`, or body data that can't be serialized | `SerializationException` from `SendRequest` |
| `FormSections` returns `null`, the request implements none of the request interfaces, or the configurator is switched while requests are pending | `HttpException` |
| Network error or non-2xx status | No exception: `handle.IsError`, `ResponseCode`, `Error` |
| The response body can't be read (invalid JSON, wrong types, a missing required field) or `ProcessResponse` throws | Logged, no exception: the call fails with `handle.ProcessingException` set |

An exception thrown by one of your callbacks or event listeners is logged, and the others are still notified.

## Custom serialization

The body, URL and header serialization comes from the messenger's message configurator. To mark request and response bodies with the JSON attributes (`[JsonObject]`, `[JsonField]`) instead of the HTTP ones:

```cs
HttpMessenger messenger = new HttpMessenger(new HttpMessenger.DefaultMessageConfigurator(
	new JsonSerializationDefinition(),	// Body
	new HttpUrlSerializationDefinition(),	// URL parameters
	new HttpHeaderSerializationDefinition()));	// Headers
```

- The same way, a `new HttpBodySerializationDefinition { TypeResolutionKey = "$type", NullValueHandling = NullValueHandling.Ignore }` changes the body's type key or null handling. Configure a definition before it's used.
- Give each of the three slots a different definition. The same definition twice writes the same fields into both.
- Don't use `XmlSerializationDefinition`: it produces `XElement`s, not the dictionaries and lists the messenger sends. XML needs a custom `IHttpMessageConfigurator`.
- Setting `MessageConfigurator` while requests are pending throws an `HttpException`. Stop them first.

## Pitfalls

- Putting `[HttpBodyField]`, `[HttpUrlField]` or `[HttpHeaderField]` on a property doesn't compile. Use a backing field.
- Forgetting `[HttpBodyObject]` on the POST request class or on a structured response class.
- Forgetting `[HttpResponseType]` on the request: the call fails at `SendRequest`, not when the response arrives.
- Casting `handle.Response` without checking `IsStopped` and `IsError`: it's `null` for those.
- Keeping `handle.WebRequest` or the `UnityWebRequest` passed to `ProcessResponse`: they're disposed after the callbacks.
- Reusing one request object for parallel calls: the second `SendRequest` returns the first call's handle.
- Expecting `true`/`false` in the URL: `bool` is written as `True`/`False`.
- A response value that doesn't fit its field, e.g. `1.5` for an `int` or a number too large for it: the call fails with a `ProcessingException`, rather than the value being rounded or cut off.
