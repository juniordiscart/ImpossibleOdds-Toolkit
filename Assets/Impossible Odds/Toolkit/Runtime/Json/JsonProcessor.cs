using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Caching;

namespace ImpossibleOdds.Json
{
#if UNITY_6000_5_OR_NEWER
	// Not reset when entering Play Mode without a domain reload: constant data, the same in every Play session.
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	public static class JsonProcessor
	{
		private const int DefaultResultsCacheCapacity = 1024;
		private const string NullStr = "null";
		private const string TrueStr = "true";
		private const string FalseStr = "false";

		/// <summary>
		/// Booleans that are read are returned as these, rather than boxing them again for each value.
		/// </summary>
		private static readonly object BoxedTrue = true;
		private static readonly object BoxedFalse = false;

		private static readonly JsonSerializationDefinition DefaultSerializationDefinition = new JsonSerializationDefinition();
		private static readonly ILookupSerializationConfiguration DefaultLookupConfiguration = new JsonLookupConfiguration();
		private static readonly ISequenceSerializationConfiguration DefaultSequenceConfiguration = new JsonSequenceConfiguration();

		/// <summary>
		/// Enable the parallel processing of the default serialization definition being used.
		/// </summary>
		public static bool ParallelProcessingEnabled
		{
			get => DefaultSerializationDefinition.ParallelProcessingEnabled;
			set => DefaultSerializationDefinition.ParallelProcessingEnabled = value;
		}

		/// <summary>
		/// Serialize the object to a JSON-string.
		/// </summary>
		/// <param name="obj">Object to serialize.</param>
		/// <param name="options">Options to modify the string output behaviour.</param>
		/// <returns>A JSON representation of the given object.</returns>
		public static string Serialize(object obj, JsonOptions options = null)
		{
			return SerializeToString(obj, options, CancellationToken.None);
		}

		/// <summary>
		/// Serialize the object to a JSON string and store the result directly in the result store.
		/// </summary>
		/// <param name="obj">Object to serialize.</param>
		/// <param name="resultStore">Write cache for the JSON result.</param>
		/// <param name="options">Options to modify the string output behaviour.</param>
		public static void Serialize(object obj, StringBuilder resultStore, JsonOptions options = null)
		{
			SerializeToBuilder(obj, resultStore, options, CancellationToken.None);
		}

		/// <summary>
		/// Serialize the object to a JSON string and write the result directly to the writer.
		/// </summary>
		/// <param name="obj">Object to serialize.</param>
		/// <param name="writer">Write stream for the JSON result.</param>
		/// <param name="options">Options to modify the string output behaviour.</param>
		public static void Serialize(object obj, TextWriter writer, JsonOptions options = null)
		{
			SerializeToWriter(obj, writer, options, CancellationToken.None);
		}

		/// <summary>
		/// Process a JSON string to a data structure.
		/// </summary>
		/// <param name="jsonStr">JSON representation of an object.</param>
		/// <param name="options">Additional options to customize the deserialization behaviour.</param>
		public static object Deserialize(string jsonStr, JsonOptions options = null)
		{
			return ReadData(jsonStr, options, CancellationToken.None);
		}

		/// <summary>
		/// Process a JSON string to a data structure.
		/// </summary>
		/// <param name="jsonReader">JSON representation of an object.</param>
		/// <param name="options">Additional options to customize the deserialization behaviour.</param>
		public static object Deserialize(TextReader jsonReader, JsonOptions options = null)
		{
			return ReadData(jsonReader, options, CancellationToken.None);
		}

		/// <summary>
		/// Process a JSON string value and attempt to deserialize it to an instance of the target type.
		/// </summary>
		/// <param name="jsonStr">JSON representation of an object.</param>
		/// <param name="options">Additional options to customize the deserialization behaviour.</param>
		/// <typeparam name="TTarget">Target type.</typeparam>
		public static TTarget Deserialize<TTarget>(string jsonStr, JsonOptions options = null)
		{
			return (TTarget)ReadAs(typeof(TTarget), jsonStr, options, CancellationToken.None);
		}

		/// <summary>
		/// Process a JSON string value and attempt to deserialize it to an instance of the target type.
		/// </summary>
		/// <param name="jsonReader">JSON representation of an object.</param>
		/// <param name="options">Additional options to customize the deserialization behaviour.</param>
		/// <typeparam name="TTarget">Target type.</typeparam>
		public static TTarget Deserialize<TTarget>(TextReader jsonReader, JsonOptions options = null)
		{
			return (TTarget)ReadAs(typeof(TTarget), jsonReader, options, CancellationToken.None);
		}

		/// <summary>
		/// Process a JSON string value and attempt to deserialize it to an instance of the target type.
		/// </summary>
		/// <param name="targetType">Target type.</param>
		/// <param name="jsonStr">JSON representation of an object.</param>
		/// <param name="options">Additional options to customize the deserialization behaviour.</param>
		public static object Deserialize(Type targetType, string jsonStr, JsonOptions options = null)
		{
			return ReadAs(targetType, jsonStr, options, CancellationToken.None);
		}

		/// <summary>
		/// Process a JSON string value and attempt to deserialize it to an instance of the target type.
		/// </summary>
		/// <param name="targetType">Target type.</param>
		/// <param name="jsonReader">JSON representation of an object.</param>
		/// <param name="options">Additional options to customize the deserialization behaviour.</param>
		public static object Deserialize(Type targetType, TextReader jsonReader, JsonOptions options = null)
		{
			return ReadAs(targetType, jsonReader, options, CancellationToken.None);
		}

		/// <summary>
		/// Process a JSON string value and attempt to deserialize it to the given target object.
		/// </summary>
		/// <param name="target">Object to which the JSON data is applied to.</param>
		/// <param name="jsonStr">JSON representation of an object.</param>
		/// <param name="options">Additional options to customize the deserialization behaviour.</param>
		public static void Deserialize(object target, string jsonStr, JsonOptions options = null)
		{
			ReadInto(target, jsonStr, options, CancellationToken.None);
		}

		/// <summary>
		/// Process a JSON string value and attempt to deserialize it to the given target object.
		/// </summary>
		/// <param name="target">Object to which the JSON data is applied to.</param>
		/// <param name="jsonReader">JSON representation of an object.</param>
		/// <param name="options">Additional options to customize the deserialization behaviour.</param>
		public static void Deserialize(object target, TextReader jsonReader, JsonOptions options = null)
		{
			ReadInto(target, jsonReader, options, CancellationToken.None);
		}

		#region Async
		/// <summary>
		/// Serialize the object async to a JSON-string.
		/// </summary>
		/// <param name="obj">Object to serialize.</param>
		/// <param name="options">Options to modify the string output behaviour.</param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		/// <returns>A JSON representation of the given object.</returns>
		public static Task<string> SerializeAsync(object obj, JsonOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => SerializeToString(obj, options, cancellationToken), cancellationToken);
		}

		/// <summary>
		/// Serialize the object async to a JSON string and store the result directly in the result store.
		/// </summary>
		/// <param name="obj">Object to serialize.</param>
		/// <param name="resultStore">Write cache for the JSON result.</param>
		/// <param name="options">Options to modify the string output behaviour.</param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		public static Task SerializeAsync(object obj, StringBuilder resultStore, JsonOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => SerializeToBuilder(obj, resultStore, options, cancellationToken), cancellationToken);
		}

		/// <summary>
		/// Serialize the object async to a JSON string and write the result directly to the writer.
		/// </summary>
		/// <param name="obj">Object to serialize.</param>
		/// <param name="writer">Write stream for the JSON result.</param>
		/// <param name="options">Options to modify the string output behaviour.</param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		public static Task SerializeAsync(object obj, TextWriter writer, JsonOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => SerializeToWriter(obj, writer, options, cancellationToken), cancellationToken);
		}

		/// <summary>
		/// Process a JSON string async to a data structure.
		/// </summary>
		/// <param name="jsonStr">JSON representation of an object.</param>
		/// <param name="options">Additional options to customize the deserialization behaviour.</param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		public static Task<object> DeserializeAsync(string jsonStr, JsonOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => ReadData(jsonStr, options, cancellationToken), cancellationToken);
		}

		/// <summary>
		/// Process a JSON string async to a data structure.
		/// </summary>
		/// <param name="jsonReader">JSON representation of an object.</param>
		/// <param name="options">Additional options to customize the deserialization behaviour.</param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		public static Task<object> DeserializeAsync(TextReader jsonReader, JsonOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => ReadData(jsonReader, options, cancellationToken), cancellationToken);
		}

		/// <summary>
		/// Process a JSON string value async and attempt to deserialize it to an instance of the target type.
		/// </summary>
		/// <param name="jsonStr">JSON representation of an object.</param>
		/// <param name="options">Additional options to customize the deserialization behaviour.</param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		/// <typeparam name="TTarget">Target type.</typeparam>
		public static Task<TTarget> DeserializeAsync<TTarget>(string jsonStr, JsonOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => (TTarget)ReadAs(typeof(TTarget), jsonStr, options, cancellationToken), cancellationToken);
		}

		/// <summary>
		/// Process a JSON string value async and attempt to deserialize it to an instance of the target type.
		/// </summary>
		/// <param name="jsonReader">JSON representation of an object.</param>
		/// <param name="options">Additional options to customize the deserialization behaviour.</param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		/// <typeparam name="TTarget">Target type.</typeparam>
		public static Task<TTarget> DeserializeAsync<TTarget>(TextReader jsonReader, JsonOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => (TTarget)ReadAs(typeof(TTarget), jsonReader, options, cancellationToken), cancellationToken);
		}

		/// <summary>
		/// Process a JSON string value async and attempt to deserialize it to an instance of the target type.
		/// </summary>
		/// <param name="targetType">Target type.</param>
		/// <param name="jsonStr">JSON representation of an object.</param>
		/// <param name="options">Additional options to customize the deserialization behaviour.</param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		public static Task<object> DeserializeAsync(Type targetType, string jsonStr, JsonOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => ReadAs(targetType, jsonStr, options, cancellationToken), cancellationToken);
		}

		/// <summary>
		/// Process a JSON string value async and attempt to deserialize it to an instance of the target type.
		/// </summary>
		/// <param name="targetType">Target type.</param>
		/// <param name="jsonReader">JSON representation of an object.</param>
		/// <param name="options">Additional options to customize the deserialization behaviour.</param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		public static Task<object> DeserializeAsync(Type targetType, TextReader jsonReader, JsonOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => ReadAs(targetType, jsonReader, options, cancellationToken), cancellationToken);
		}

		/// <summary>
		/// Process a JSON string value async and attempt to deserialize it to the given target object.
		/// </summary>
		/// <param name="target">Object to which the JSON data is applied to.</param>
		/// <param name="jsonStr">JSON representation of an object.</param>
		/// <param name="options">Additional options to customize the deserialization behaviour.</param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		public static Task DeserializeAsync(object target, string jsonStr, JsonOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => ReadInto(target, jsonStr, options, cancellationToken), cancellationToken);
		}

		/// <summary>
		/// Process a JSON string value async and attempt to deserialize it to the given target object.
		/// </summary>
		/// <param name="target">Object to which the JSON data is applied to.</param>
		/// <param name="jsonReader">JSON representation of an object.</param>
		/// <param name="options">Additional options to customize the deserialization behaviour.</param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		public static Task DeserializeAsync(object target, TextReader jsonReader, JsonOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => ReadInto(target, jsonReader, options, cancellationToken), cancellationToken);
		}
		#endregion

		#region Root
		/// <summary>
		/// The context at the root of a (de)serialization, which the serializer and the processors pass on to the values nested in it.
		/// </summary>
		private static SerializationContext CreateRootContext(JsonOptions options, CancellationToken cancellationToken)
		{
			return new SerializationContext(options?.SerializationDefinition ?? DefaultSerializationDefinition, cancellationToken);
		}

		private static string SerializeToString(object obj, JsonOptions options, CancellationToken cancellationToken)
		{
			StringBuilder resultStore = new StringBuilder(DefaultResultsCacheCapacity);
			SerializeToBuilder(obj, resultStore, options, cancellationToken);
			return resultStore.ToString();
		}

		private static void SerializeToBuilder(object obj, StringBuilder resultStore, JsonOptions options, CancellationToken cancellationToken)
		{
			resultStore.ThrowIfNull(nameof(resultStore));
			using StringWriter writer = new StringWriter(resultStore);
			SerializeToWriter(obj, writer, options, cancellationToken);
		}

		private static void SerializeToWriter(object obj, TextWriter writer, JsonOptions options, CancellationToken cancellationToken)
		{
			writer.ThrowIfNull(nameof(writer));

			SerializationState state = new SerializationState
			{
				escapeSlashChar = true,
				compactOutput = true,
				IndentationLevel = 0,
				maxDepth = JsonOptions.DefaultMaxDepth,
			};

			if (options != null)
			{
				state.ApplyOptions(options);
			}

			state.context = CreateRootContext(options, cancellationToken);
			state.writer = writer;
			ToJson(obj, state);
		}

		private static object ReadData(string jsonStr, JsonOptions options, CancellationToken cancellationToken)
		{
			jsonStr.ThrowIfNull(nameof(jsonStr));

			using StringReader reader = new StringReader(jsonStr);
			return ReadData(reader, options, cancellationToken);
		}

		private static object ReadData(TextReader jsonReader, JsonOptions options, CancellationToken cancellationToken)
		{
			jsonReader.ThrowIfNull(nameof(jsonReader));

			return ReadDocument(CreateDeserializationState(jsonReader, options, CreateRootContext(options, cancellationToken)));
		}

		private static object ReadAs(Type targetType, string jsonStr, JsonOptions options, CancellationToken cancellationToken)
		{
			targetType.ThrowIfNull(nameof(targetType));
			jsonStr.ThrowIfNull(nameof(jsonStr));

			using StringReader reader = new StringReader(jsonStr);
			return ReadAs(targetType, reader, options, cancellationToken);
		}

		private static object ReadAs(Type targetType, TextReader jsonReader, JsonOptions options, CancellationToken cancellationToken)
		{
			targetType.ThrowIfNull(nameof(targetType));
			jsonReader.ThrowIfNull(nameof(jsonReader));

			SerializationContext context = CreateRootContext(options, cancellationToken);
			object result = ReadDocument(CreateDeserializationState(jsonReader, options, context));
			return Serializer.Deserialize(targetType, result, context);
		}

		private static void ReadInto(object target, string jsonStr, JsonOptions options, CancellationToken cancellationToken)
		{
			target.ThrowIfNull(nameof(target));
			jsonStr.ThrowIfNull(nameof(jsonStr));

			using StringReader reader = new StringReader(jsonStr);
			ReadInto(target, reader, options, cancellationToken);
		}

		private static void ReadInto(object target, TextReader jsonReader, JsonOptions options, CancellationToken cancellationToken)
		{
			target.ThrowIfNull(nameof(target));
			jsonReader.ThrowIfNull(nameof(jsonReader));

			// Only custom objects define which members to read. Collections need all of the data.
			// Members are found using the attributes of the definition's lookup and sequence configurations.
			// A definition that doesn't provide them can't tell which members are consumed, so all data is read.
			SerializationContext context = CreateRootContext(options, cancellationToken);
			DeserializationState state = CreateDeserializationState(jsonReader, options, context);
			ISerializationConfigurationProvider configurationProvider = context.Definition as ISerializationConfigurationProvider;
			bool canFilter =
				!(target is IDictionary) &&
				!(target is IList) &&
				(configurationProvider?.LookupConfiguration != null) &&
				(configurationProvider.SequenceConfiguration != null);
			object result = canFilter ?
				ReadDocument(state, DataFilterMode.Filter, SerializationUtilities.GetTypeMap(target.GetType())) :
				ReadDocument(state);

			Serializer.Deserialize(target, result, context);
		}

		private static DeserializationState CreateDeserializationState(TextReader jsonReader, JsonOptions options, in SerializationContext context)
		{
			return new DeserializationState()
			{
				context = context,
				lookupConfiguration = (context.Definition as ISerializationConfigurationProvider)?.LookupConfiguration ?? DefaultLookupConfiguration,
				sequenceConfiguration = (context.Definition as ISerializationConfigurationProvider)?.SequenceConfiguration ?? DefaultSequenceConfiguration,
				reader = jsonReader,
				buffer = new StringBuilder(),
				maxDepth = options?.MaxDepth ?? JsonOptions.DefaultMaxDepth,
			};
		}
		#endregion


		#region To Json

		private static void ToJson(object obj, SerializationState writer)
		{
			// Stops here when the (de)serialization this call belongs to has been cancelled.
			writer.context.CancellationToken.ThrowIfCancellationRequested();

			switch (obj)
			{
				case null:
					writer.writer.Write(NullStr);
					break;
				case char c:
					writer.Write('"');
					CleanStringToJson(new string(c, 1), writer);
					writer.Write('"');
					break;
				case string s:
					writer.Write('"');
					CleanStringToJson(s, writer);
					writer.Write('"');
					break;
				case bool b:
					writer.Write(b ? TrueStr : FalseStr);
					break;
				case double d:
					writer.Write(FormatDouble(d));
					break;
				case float f:
					writer.Write(FormatFloat(f));
					break;
				default:
				{
					// JSON numbers are culture invariant.
					if (obj.GetType().IsPrimitive)
					{
						writer.Write(((IConvertible)obj).ToString(CultureInfo.InvariantCulture));
					}
					else switch (obj)
					{
						case IDictionary dictionary:
							FromLookupToJson(dictionary, writer);
							break;
						case IList list:
							FromSequenceToJson(list, writer);
							break;
						default:
							// If we can't directly process the object, we attempt to deconstruct it to blocks we can handle.
							// The serializer reports any failure of a processor with an exception of this toolkit, which passes through as is.
							object data = Serializer.Serialize(obj, writer.context);
							ToJson(data, writer);
							break;
					}

					break;
				}
			}
		}

		private static void FromLookupToJson(IDictionary obj, SerializationState writer)
		{
			writer.EnterNesting();
			writer.Write('{');
			writer.AdvanceLine();

			if (obj.Count > 0)
			{
				IDictionaryEnumerator iterator = obj.GetEnumerator();
				int count = 0;

				while (iterator.MoveNext())
				{
					if (count > 0)
					{
						writer.Write(',');
						writer.NewLine();
					}
					++count;

					// Key
					writer.Write('"');
					CleanStringToJson(iterator.Key.ToString(), writer);
					writer.Write("\":");

					if (!writer.compactOutput)
					{
						writer.Write(' ');
					}

					// Value
					ToJson(iterator.Value, writer);
				}
			}

			writer.ReturnLine();
			writer.Write('}');
		}

		private static void FromSequenceToJson(IList obj, SerializationState writer)
		{
			writer.EnterNesting();
			writer.Write('[');
			writer.AdvanceLine();

			// By index, as the enumerator of a list is boxed when accessed through the interface.
			for (int index = 0; index < obj.Count; ++index)
			{
				if (index > 0)
				{
					writer.Write(',');
					writer.NewLine();
				}

				ToJson(obj[index], writer);
			}

			writer.ReturnLine();
			writer.Write(']');
		}

		private static void CleanStringToJson(string str, SerializationState writer)
		{
			for (int i = 0; i < str.Length; ++i)
			{
				char c = str[i];
				if (char.IsSurrogate(c))
				{
					// A surrogate pair is written as is. A lone surrogate can't be encoded as UTF-8, so it is escaped.
					if (char.IsHighSurrogate(c) && ((i + 1) < str.Length) && char.IsLowSurrogate(str[i + 1]))
					{
						writer.Write(c);
						writer.Write(str[++i]);
					}
					else
					{
						writer.Write($"\\u{(int)c:X4}");
					}

					continue;
				}

				CleanCharToJson(c, writer);
			}
		}

		/// <summary>
		/// Formats the value with the fewest digits that read back to the same value.
		/// </summary>
		private static string FormatDouble(double value)
		{
			if (double.IsNaN(value) || double.IsInfinity(value))
			{
				throw new JsonException($"The value {value.ToString(CultureInfo.InvariantCulture)} can't be represented in JSON.");
			}

			string text = value.ToString("R", CultureInfo.InvariantCulture);

			// Not every runtime's "R" format reads back to the same value. 17 significant digits always do.
			if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double check) || (check != value))
			{
				text = value.ToString("G17", CultureInfo.InvariantCulture);
			}

			return text;
		}

		/// <summary>
		/// Formats the value with the fewest digits that read back to the same value.
		/// </summary>
		private static string FormatFloat(float value)
		{
			if (float.IsNaN(value) || float.IsInfinity(value))
			{
				throw new JsonException($"The value {value.ToString(CultureInfo.InvariantCulture)} can't be represented in JSON.");
			}

			string text = value.ToString("R", CultureInfo.InvariantCulture);

			// Not every runtime's "R" format reads back to the same value. 9 significant digits always do.
			if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float check) || (check != value))
			{
				text = value.ToString("G9", CultureInfo.InvariantCulture);
			}

			return text;
		}

		// Based on: https://stackoverflow.com/a/17691629
		private static void CleanCharToJson(char c, SerializationState writer)
		{
			switch (c)
			{
				case '\\':
				case '"':
					writer.Write('\\');
					writer.Write(c);
					break;
				case '/':
					if (writer.escapeSlashChar)
					{
						writer.Write('\\');
					}
					writer.Write(c);
					break;
				case '\b':
					writer.Write("\\b");
					break;
				case '\t':
					writer.Write("\\t");
					break;
				case '\n':
					writer.Write("\\n");
					break;
				case '\f':
					writer.Write("\\f");
					break;
				case '\r':
					writer.Write("\\r");
					break;
				default:
					if (('\x00' <= c) && (c <= '\x1f'))
					{
						writer.Write($"\\u{(int)c:X4}");
					}
					else
					{
						writer.writer.Write(c);
					}
					break;
			}
		}

		#endregion // To Json

		#region From Json
		/// <summary>
		/// Reads a complete JSON text: a single value, with nothing but whitespace around it.
		/// </summary>
		private static object ReadDocument(DeserializationState reader, DataFilterMode filterMode = DataFilterMode.ProcessAll, ISerializationReflectionMap reflectionMap = null)
		{
			SkipWhitespace(reader);
			if (reader.reader.Peek() < 0)
			{
				throw new JsonException("The JSON data is empty. Expected a value.");
			}

			object result = FromJson(reader, filterMode, reflectionMap);

			SkipWhitespace(reader);
			int next = reader.reader.Peek();
			if (next >= 0)
			{
				throw new JsonException($"Unexpected character {DescribeCharacter(next)} after the end of the JSON value.");
			}

			return result;
		}

		private static object FromJson(DeserializationState reader, DataFilterMode filterMode = DataFilterMode.ProcessAll, ISerializationReflectionMap reflectionMap = null)
		{
			// Stops here when the (de)serialization this call belongs to has been cancelled.
			reader.context.CancellationToken.ThrowIfCancellationRequested();

			SkipWhitespace(reader);
			int next = reader.reader.Peek();
			switch (next)
			{
				case 'n':
					ReadLiteral(reader, NullStr);
					return null;
				case 't':
					ReadLiteral(reader, TrueStr);
					return BoxedTrue;
				case 'f':
					ReadLiteral(reader, FalseStr);
					return BoxedFalse;
				case '"':
					if (filterMode == DataFilterMode.Skip)
					{
						SkipString(reader);
						return null;
					}

					return ReadString(reader);
				case '{':
					return ReadLookup(EnterNesting(reader), filterMode, reflectionMap);
				case '[':
					return ReadSequence(EnterNesting(reader), filterMode, reflectionMap);
				case '-':
				case >= '0' and <= '9':
					if (filterMode == DataFilterMode.Skip)
					{
						SkipNumber(reader);
						return null;
					}

					return ReadNumber(reader);
				default:
					throw UnexpectedCharacter(next, "a value");
			}
		}

		/// <summary>
		/// Reads a JSON object. Depending on the filter mode, all members are read, only those that the reflection map defines, or none at all.
		/// </summary>
		private static IDictionary ReadLookup(DeserializationState reader, DataFilterMode filterMode, ISerializationReflectionMap reflectionMap)
		{
			IDictionary lookup = null;
			ISerializableMember[] members = null;

			if (filterMode != DataFilterMode.Skip)
			{
				if (reader.lookupConfiguration is null)
				{
					throw new JsonException("The JSON data contains a JSON-object, but no lookup configuration has been provided.");
				}

				lookup = reader.lookupConfiguration.CreateLookupInstance(0);
			}

			if (filterMode == DataFilterMode.Filter)
			{
				reflectionMap.ThrowIfNull(nameof(reflectionMap));
				members = reflectionMap.GetUniqueSerializableMembers(reader.lookupConfiguration.MemberAttribute);
			}

			ExpectCharacter(reader, '{');
			SkipWhitespace(reader);
			if (TryReadCharacter(reader, '}'))
			{
				return lookup;
			}

			while (true)
			{
				SkipWhitespace(reader);
				if (reader.reader.Peek() != '"')
				{
					throw UnexpectedCharacter(reader.reader.Peek(), "a string as the key of an object member");
				}

				string key = null;
				if (filterMode == DataFilterMode.Skip)
				{
					SkipString(reader);
				}
				else
				{
					key = ReadString(reader);
				}

				SkipWhitespace(reader);
				ExpectCharacter(reader, ':');

				switch (filterMode)
				{
					case DataFilterMode.Skip:
						FromJson(reader, DataFilterMode.Skip);
						break;
					case DataFilterMode.Filter when !MemberKeyExists(members, key):
						// Members the target doesn't define are skipped, rather than read.
						FromJson(reader, DataFilterMode.Skip);
						break;
					default:
						if (lookup.Contains(key))
						{
							throw new JsonException($"The key '{key}' is present multiple times in the JSON object.");
						}

						lookup.Add(key, FromJson(reader));
						break;
				}

				SkipWhitespace(reader);
				int next = reader.reader.Read();
				if (next == '}')
				{
					return lookup;
				}

				if (next != ',')
				{
					throw UnexpectedCharacter(next, "',' or '}' after an object member");
				}
			}

			bool MemberKeyExists(ISerializableMember[] lookupMembers, string memberKey)
			{
				foreach (ISerializableMember member in lookupMembers)
				{
					if (!(member.Attribute is ILookupParameter lookupParameter))
					{
						continue;
					}

					string definedKey = lookupParameter.Key as string;
					if (definedKey.IsNullOrEmpty())
					{
						definedKey = member.Member.Name;
					}

					if (string.Equals(memberKey, definedKey))
					{
						return true;
					}
				}

				return false;
			}
		}

		/// <summary>
		/// Reads a JSON array. Depending on the filter mode, all elements are read, only those up to the highest index that the reflection map defines, or none at all.
		/// </summary>
		private static IList ReadSequence(DeserializationState reader, DataFilterMode filterMode, ISerializationReflectionMap reflectionMap)
		{
			IList sequence = null;
			int maxIndex = int.MaxValue;

			if (filterMode != DataFilterMode.Skip)
			{
				if (reader.sequenceConfiguration is null)
				{
					throw new JsonException("The JSON data contains a JSON-array, but no sequence configuration has been provided.");
				}

				sequence = reader.sequenceConfiguration.CreateSequenceInstance(0);
			}

			if (filterMode == DataFilterMode.Filter)
			{
				reflectionMap.ThrowIfNull(nameof(reflectionMap));
				maxIndex = reflectionMap
					.GetUniqueSerializableMembers(reader.sequenceConfiguration.MemberAttribute)
					.Where(m => m.Attribute is ISequenceParameter)
					.Select(m => ((ISequenceParameter)m.Attribute).Index)
					.DefaultIfEmpty(-1)
					.Max();
			}

			ExpectCharacter(reader, '[');
			SkipWhitespace(reader);
			if (TryReadCharacter(reader, ']'))
			{
				return sequence;
			}

			for (int index = 0; ; ++index)
			{
				if ((filterMode == DataFilterMode.Skip) || (index > maxIndex))
				{
					FromJson(reader, DataFilterMode.Skip);
				}
				else
				{
					sequence.Add(FromJson(reader));
				}

				SkipWhitespace(reader);
				int next = reader.reader.Read();
				if (next == ']')
				{
					return sequence;
				}

				if (next != ',')
				{
					throw UnexpectedCharacter(next, "',' or ']' after an array element");
				}
			}
		}

		private static string ReadString(DeserializationState reader)
		{
			reader.buffer.Clear();
			ReadStringContent(reader, reader.buffer);
			string value = reader.buffer.ToString();
			reader.buffer.Clear();
			return value;
		}

		private static void SkipString(DeserializationState reader)
		{
			ReadStringContent(reader, null);
		}

		/// <summary>
		/// Reads a string token, and appends its unescaped characters to the buffer, if one is given.
		/// A skipped string is checked just as strictly, so that its end is always found correctly.
		/// </summary>
		private static void ReadStringContent(DeserializationState reader, StringBuilder buffer)
		{
			TextReader textReader = reader.reader;
			ExpectCharacter(reader, '"');

			while (true)
			{
				int c = textReader.Read();
				switch (c)
				{
					case '"':
						return;
					case '\\':
					{
						int escaped = textReader.Read();
						char unescaped = escaped switch
						{
							'"' => '"',
							'\\' => '\\',
							'/' => '/',
							'b' => '\b',
							'f' => '\f',
							'n' => '\n',
							'r' => '\r',
							't' => '\t',
							'u' => ReadHexCharacter(textReader),
							-1 => throw new JsonException("Unexpected end of the JSON data in a string."),
							_ => throw new JsonException($"Invalid escape sequence '\\{(char)escaped}' in a string.")
						};

						buffer?.Append(unescaped);
						break;
					}
					case -1:
						throw new JsonException("Unexpected end of the JSON data in a string.");
					case < 0x20:
						throw new JsonException($"Unescaped control character U+{c:X4} in a string. Control characters must be escaped.");
					default:
						buffer?.Append((char)c);
						break;
				}
			}
		}

		/// <summary>
		/// Reads the four hexadecimal digits of a \u escape sequence.
		/// </summary>
		private static char ReadHexCharacter(TextReader textReader)
		{
			int value = 0;
			for (int i = 0; i < 4; ++i)
			{
				int c = textReader.Read();
				int digit = c switch
				{
					>= '0' and <= '9' => c - '0',
					>= 'a' and <= 'f' => c - 'a' + 10,
					>= 'A' and <= 'F' => c - 'A' + 10,
					_ => throw new JsonException("Invalid \\u escape sequence in a string. Expected four hexadecimal digits.")
				};

				value = (value << 4) | digit;
			}

			return (char)value;
		}

		/// <summary>
		/// Reads a number. Integers become an int, long or ulong, whichever is the smallest to hold them,
		/// and numbers with a fraction or exponent, or that are too large for a ulong, become a double.
		/// </summary>
		private static object ReadNumber(DeserializationState reader)
		{
			StringBuilder buffer = reader.buffer;
			buffer.Clear();
			bool isFloatingPoint = ReadNumberToken(reader.reader, buffer);

			// Integers are parsed from the buffer itself, so that they don't need a string. Only floating-point numbers do.
			if (!isFloatingPoint && TryParseInteger(buffer, out object integer))
			{
				buffer.Clear();
				return integer;
			}

			string token = buffer.ToString();
			buffer.Clear();

			double value;
			try
			{
				value = double.Parse(token, NumberStyles.Float, CultureInfo.InvariantCulture);
			}
			catch (OverflowException)
			{
				throw new JsonException($"The number {token} is outside the range of a double.");
			}

			if (double.IsInfinity(value))
			{
				throw new JsonException($"The number {token} is outside the range of a double.");
			}

			return value;
		}

		/// <summary>
		/// Parses the integer in the buffer as an int, long or ulong, whichever is the smallest to hold it.
		/// The buffer holds a valid JSON integer: an optional minus sign followed by digits.
		/// </summary>
		/// <returns>False if the integer is too large for any of these types.</returns>
		private static bool TryParseInteger(StringBuilder buffer, out object value)
		{
			value = null;
			bool isNegative = buffer[0] == '-';
			ulong magnitude = 0;

			for (int i = isNegative ? 1 : 0; i < buffer.Length; ++i)
			{
				ulong digit = (ulong)(buffer[i] - '0');
				if (magnitude > ((ulong.MaxValue - digit) / 10))
				{
					return false;
				}

				magnitude = (magnitude * 10) + digit;
			}

			long longValue;
			if (isNegative)
			{
				// The magnitude of long.MinValue is one more than long.MaxValue.
				const ulong MinValueMagnitude = (ulong)long.MaxValue + 1;
				if (magnitude > MinValueMagnitude)
				{
					return false;
				}

				longValue = (magnitude == MinValueMagnitude) ? long.MinValue : -(long)magnitude;
			}
			else if (magnitude > long.MaxValue)
			{
				value = magnitude;
				return true;
			}
			else
			{
				longValue = (long)magnitude;
			}

			value = ((longValue >= int.MinValue) && (longValue <= int.MaxValue)) ? (object)(int)longValue : longValue;
			return true;
		}

		private static void SkipNumber(DeserializationState reader)
		{
			ReadNumberToken(reader.reader, null);
		}

		/// <summary>
		/// Reads a number token following the JSON grammar: -? (0 | [1-9][0-9]*) (.[0-9]+)? ([eE][+-]?[0-9]+)?
		/// The characters are appended to the buffer, if one is given.
		/// </summary>
		/// <returns>True if the number has a fraction or exponent.</returns>
		private static bool ReadNumberToken(TextReader textReader, StringBuilder buffer)
		{
			bool isFloatingPoint = false;

			if (textReader.Peek() == '-')
			{
				ReadInto(textReader, buffer);
			}

			// A leading zero can't be followed by more digits.
			if (textReader.Peek() == '0')
			{
				ReadInto(textReader, buffer);
			}
			else
			{
				ReadDigits(textReader, buffer);
			}

			if (textReader.Peek() == '.')
			{
				isFloatingPoint = true;
				ReadInto(textReader, buffer);
				ReadDigits(textReader, buffer);
			}

			if (textReader.Peek() is 'e' or 'E')
			{
				isFloatingPoint = true;
				ReadInto(textReader, buffer);
				if (textReader.Peek() is '+' or '-')
				{
					ReadInto(textReader, buffer);
				}

				ReadDigits(textReader, buffer);
			}

			return isFloatingPoint;
		}

		/// <summary>
		/// Reads a single character, and appends it to the buffer, if one is given.
		/// The character is read either way, also when only skipping the data.
		/// </summary>
		private static void ReadInto(TextReader textReader, StringBuilder buffer)
		{
			char c = (char)textReader.Read();
			buffer?.Append(c);
		}

		/// <summary>
		/// Reads one or more decimal digits.
		/// </summary>
		private static void ReadDigits(TextReader textReader, StringBuilder buffer)
		{
			if (!IsDigit(textReader.Peek()))
			{
				throw UnexpectedCharacter(textReader.Peek(), "a digit in the number");
			}

			while (IsDigit(textReader.Peek()))
			{
				char digit = (char)textReader.Read();
				buffer?.Append(digit);
			}
		}

		private static bool IsDigit(int c)
		{
			return (c >= '0') && (c <= '9');
		}

		/// <summary>
		/// Skips the whitespace that JSON allows between tokens: spaces, tabs, line feeds and carriage returns.
		/// </summary>
		private static void SkipWhitespace(DeserializationState reader)
		{
			TextReader textReader = reader.reader;
			while (textReader.Peek() is ' ' or '\t' or '\n' or '\r')
			{
				textReader.Read();
			}
		}

		private static void ExpectCharacter(DeserializationState reader, char expected)
		{
			int c = reader.reader.Read();
			if (c != expected)
			{
				throw UnexpectedCharacter(c, $"'{expected}'");
			}
		}

		private static bool TryReadCharacter(DeserializationState reader, char expected)
		{
			if (reader.reader.Peek() != expected)
			{
				return false;
			}

			reader.reader.Read();
			return true;
		}

		/// <summary>
		/// Reads the literal, e.g. 'true', or throws if the data doesn't match it.
		/// </summary>
		private static void ReadLiteral(DeserializationState reader, string literal)
		{
			foreach (char c in literal)
			{
				if (reader.reader.Read() != c)
				{
					throw new JsonException($"Unexpected value. Expected to read '{literal}'.");
				}
			}
		}

		/// <summary>
		/// Enters an array or object, and throws when that is nested deeper than the maximum depth.
		/// The state is passed by value, so the returned copy holds the depth of the new level.
		/// </summary>
		private static DeserializationState EnterNesting(DeserializationState reader)
		{
			if (reader.depth >= reader.maxDepth)
			{
				throw new JsonException($"The JSON data is nested deeper than the maximum depth of {reader.maxDepth}.");
			}

			reader.depth++;
			return reader;
		}

		private static JsonException UnexpectedCharacter(int c, string expected)
		{
			return (c < 0) ?
				new JsonException($"Unexpected end of the JSON data. Expected {expected}.") :
				new JsonException($"Unexpected character {DescribeCharacter(c)}. Expected {expected}.");
		}

		private static string DescribeCharacter(int c)
		{
			return ((c < 0x20) || (c > 0x7E)) ? $"U+{c:X4}" : $"'{(char)c}'";
		}
		#endregion // From Json
	}
}