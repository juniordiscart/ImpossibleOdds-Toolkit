---
name: impossible-odds-toolkit
description: How to write correct code against the Impossible Odds C# Toolkit 2.0 for Unity (package com.impossibleodds.toolkit, namespaces ImpossibleOdds.*). Use it whenever project code uses or should use the toolkit: dependency injection ([Injectable], [Inject], containers, scopes, installers), Runnables (GlobalRunner, SceneRunner), StateMachine<TStateKey>, Weblink messengers, HttpMessenger and HTTP requests ([HttpBodyObject], [HttpUrlField], [HttpResponseType]), Photon WebRPC (WebRpcMessenger, [WebRpcObject]), Addressables loading handles (AssetLoadingHandle, ComponentLoadingHandle, ComponentReference), JSON and XML serialization (JsonProcessor, XmlProcessor, [JsonObject], [XmlObject], custom processors), Log, ThrowIfNull/InvokeIfNotNull/PurgeDelegatesOf, enum DisplayName, or ExecuteAt/ExecuteBefore/ExecuteAfter. Also use it to debug why something wasn't injected, serialized, sent, loaded, updated or ordered as expected, and when migrating from toolkit 1.x, even if the user doesn't name the toolkit.
---

# Impossible Odds C# Toolkit 2.0

The Impossible Odds C# Toolkit is a Unity package (`com.impossibleodds.toolkit`) with dependency injection, update runners for plain C# objects, state machines, a request/response messaging framework, JSON/XML serialization, HTTP and Photon WebRPC messengers, Addressables loading handles and core utilities. Version 2.0 requires **Unity 6.0 or newer**.

Version 2.0 has many breaking changes compared to 1.x, and most code you may have seen for this toolkit is 1.x. Don't fill gaps from memory: check the reference file for the module, and when something isn't covered there, read the toolkit's source in the project (the package is usually under `Packages/com.impossibleodds.toolkit/` or `Assets/Impossible Odds/Toolkit/`) rather than guessing a signature.

## Which reference to read

Read only the file for the module you're working with:

| Working with | Namespace | Assembly to reference | Read |
|---|---|---|---|
| `[Injectable]`, `[Inject]`, containers, bindings, scopes, installers, injection tracing | `ImpossibleOdds.DependencyInjection` | `ImpossibleOdds.DependencyInjection` | `references/dependency-injection.md` |
| `IRunnable`, `GlobalRunner`, `SceneRunner` | `ImpossibleOdds.Runnables` | `ImpossibleOdds.Runnables` | `references/runnables.md` |
| `StateMachine<TStateKey>`, `IState`, `IStateTransition<TStateKey>` | `ImpossibleOdds.StateMachines` | `ImpossibleOdds.StateMachines` | `references/state-machines.md` |
| `WeblinkMessenger`, request/response matching, response callbacks, building a messenger | `ImpossibleOdds.Weblink` | `ImpossibleOdds.Weblink` | `references/weblink.md` |
| `HttpMessenger`, `IHttpGetRequest`/`IHttpPostRequest`/..., `[HttpBodyObject]`, `[HttpUrlField]`, `[HttpHeaderField]`, `[HttpResponseType]` | `ImpossibleOdds.Http` | `ImpossibleOdds.Http` (+ `ImpossibleOdds.Weblink`, `ImpossibleOdds.Serialization`) | `references/http.md` |
| `WebRpcMessenger`, `IWebRpcRequest`, `[WebRpcObject]`, `[WebRpcField]`, `[WebRpcResponseType]` | `ImpossibleOdds.Photon.WebRpc` | `ImpossibleOdds.Photon.WebRpc` (+ `ImpossibleOdds.Weblink`, `ImpossibleOdds.Serialization`, `PhotonRealtime`) | `references/photon-webrpc.md` |
| `AssetLoadingHandle<T>`, `GameObjectLoadingHandle`, `ComponentLoadingHandle<T>`, multi-asset handles, `ComponentReference<T>` | `ImpossibleOdds.Addressables` | `ImpossibleOdds.Addressables` (+ `Unity.Addressables`, `Unity.ResourceManager`) | `references/addressables.md` |
| `JsonProcessor`, `[JsonObject]`, `[JsonField]`, `[JsonArray]`, `[JsonType]`, `JsonOptions` | `ImpossibleOdds.Json` | `ImpossibleOdds.Json` (+ `ImpossibleOdds.Serialization`) | `references/json.md` |
| `XmlProcessor`, `[XmlObject]`, `[XmlElement]`, `[XmlAttribute]`, `[XmlListElement]`, `[XmlType]`, `XmlOptions` | `ImpossibleOdds.Xml` | `ImpossibleOdds.Xml` (+ `ImpossibleOdds.Serialization`) | `references/xml.md` |
| `Serializer`, `SerializationContext`, custom processors and definitions, support for extra types | `ImpossibleOdds.Serialization`, `ImpossibleOdds.Serialization.Processors` | `ImpossibleOdds.Serialization` | `references/serialization.md` |
| `Log`, `ThrowIfNull`, `InvokeIfNotNull`, `PurgeDelegatesOf`, enum `DisplayName`, list extensions, `ExecuteAt`/`ExecuteBefore`/`ExecuteAfter` | `ImpossibleOdds` | `ImpossibleOdds.Core` | `references/core-utilities.md` |

Every module also depends on `ImpossibleOdds.Core`. If the project uses assembly definitions, add the toolkit assemblies to the `references` of the user's `.asmdef`. Without that, the code won't compile even though the `using` is correct.

Photon WebRPC only compiles when PUN 2 is in the project (`PHOTON_UNITY_NETWORKING`), and Addressables only with `com.unity.addressables` 1.18 or newer. When their types seem missing, check for the package instead of writing replacements.

## Conventions that apply everywhere

- **Log through `Log`, with string interpolation.** `Log.Info`, `Log.Warning` and `Log.Error` are `[Conditional]`: a disabled log level removes the whole call, including the building of the message. The `{0}`-style format overloads were removed in 2.0 and no longer compile. Never put side effects inside a log call. Pass a Unity object first to give the message a context: `Log.Warning(this, $"{name} has no target.")`. `Log.Exception` is always logged.
- **Toolkit exceptions** take an interpolated message, optionally with an inner exception: `new DependencyInjectionException($"...", innerException)`. There are no `params object[]` format constructors anymore.
- **Argument checks** read well with the core extensions: `this.target = target.ThrowIfNull(nameof(target));`. They return the checked value.
- **Raise events** with `onSomething.InvokeIfNotNull(arg)` instead of a manual null check.
- **Match the project's code style.** The toolkit's own code uses tabs, Allman braces and braces on every block.

## Moving code from 1.x to 2.0

Changes for the modules covered here that make old code fail to compile or behave differently:

- `DependencyInjector.Inject(container, collection)` now injects the collection object itself. Use `DependencyInjector.InjectAll(container, targets)` to inject each element.
- `InjectAttribute.InjectionIds` is now `InjectionNames`.
- Custom `IDependencyContainer` implementations must add `Name` and `TryGetBindingOrigin`.
- `RunnableStateMachine` was removed. Use `StateMachine<TStateKey>`, which is an `IRunnable`, and register it with a runner.
- Runners can't be created outside Play Mode or while the application quits. Use `GlobalRunner.Exists` before unregistering in `OnDestroy`.
- `Log.Info("x = {0}", x)` style calls no longer compile. Use `Log.Info($"x = {x}")`.
- Removing a state machine's current state now exits it and resets the machine (`IsStarted == false`).
- `Serializer.Serialize`/`Deserialize` take a `SerializationContext` instead of a definition, and processors implement only `TrySerialize`/`TryDeserialize`. Several serialization interfaces were renamed (see the serialization reference).
- The JSON reader is strict RFC 8259 (no comments or trailing commas), and untyped JSON arrays become `List<object>` instead of `ArrayList`. `TypeResolveKey` is now `TypeResolutionKey`.
- The `XmlPrimitiveProcessingMethod` values are now `Attributes` and `Elements`, and the `PrimitiveProcessingMethod` values are `Sequence` and `Lookup`.
- HTTP: `HttpURLField` is now `HttpUrlField`, `HttpURLSerializationDefinition` is `HttpUrlSerializationDefinition`, and `IHttpJsonResponse` was removed (use `IHttpStructuredResponse`). POST bodies are sent as `application/json` instead of URL-encoded form data, which changes what the server receives. The messenger disposes the `UnityWebRequest` after the callbacks, so `handle.WebRequest` is `null` afterwards.
- `TypeResolveKey` on `HttpBodySerializationDefinition` and `WebRpcBodySerializationDefinition` is now `TypeResolutionKey`.
- Weblink requests are matched by reference instead of `Equals`/`GetHashCode`, and custom message handles must implement `IsStopped`. `Stop`/`StopAll` no longer invoke callbacks.
- `ComponentReference<T>` moved into the `ImpossibleOdds.Addressables` namespace.

## When something doesn't work

- **A member wasn't injected:** turn on injection tracing (see the dependency injection reference), or ask the user to open _Window > Impossible Odds > Injection Recorder_ and record. The usual causes are: the class lacks `[Injectable]`, the binding was registered under the concrete type while the member asks for an interface, or the member has an injection name the injection didn't pass.
- **A value doesn't round-trip through JSON or XML:** check that its type has `[JsonObject]`/`[XmlObject]` and the member is marked. Deserialized objects are created with their parameterless constructor (public or not), so field initializers give missing members their default; a class without one is created uninitialized and missing members are `null`/`0`.
- **A runnable isn't updated:** check that it was added with the method for the update kind it implements, and that the runner's scene is still loaded.
- **An HTTP or WebRPC call failed:** check `handle.ProcessingException` first (the response arrived but didn't fit the response class), then `IsError`/`ResponseCode` (HTTP) or `ResultCode`/`DebugMessage` (WebRPC). A WebRPC call that never finishes usually means the server doesn't echo the request id under `ResponseId`, or Photon reported an error that can't be matched to a call: set a `Timeout`.
- **An Addressables asset goes missing:** a disposed loading handle releases its asset, also while instances of a loaded prefab are still alive.
- **Script execution order not applied:** the editor logs an error naming the scripts when the rules conflict or form a cycle, and then changes nothing.
