using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;

namespace ImpossibleOdds.Xml
{
#if UNITY_6000_5_OR_NEWER
	// Not reset when entering Play Mode without a domain reload: constant data, the same in every Play session.
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	public static class XmlProcessor
	{
		private static readonly XmlOptions defaultOptions;

		static XmlProcessor()
		{
			defaultOptions = new XmlOptions
			{
				SerializationDefinition = new XmlSerializationDefinition(),
				Encoding = Encoding.UTF8,
				CompactOutput = true
			};
		}

		/// <summary>
		/// Serialize the object to an XML-string.
		/// </summary>
		/// <param name="obj">Object to serialize.</param>
		/// <param name="options">Options to modify the string output behaviour.</param>
		/// <returns>An XML representation of the given object.</returns>
		public static string Serialize(object obj, XmlOptions options = null)
		{
			return SerializeToString(obj, options, CancellationToken.None);
		}

		/// <summary>
		/// Serialize the object to an XML string and write the result to the result store.
		/// </summary>
		/// <param name="obj">Object to serialize.</param>
		/// <param name="resultStore">Write cache for the XML result.</param>
		/// <param name="options">Options to modify the string output behaviour.</param>
		public static void Serialize(object obj, StringBuilder resultStore, XmlOptions options = null)
		{
			SerializeToBuilder(obj, resultStore, options, CancellationToken.None);
		}

		/// <summary>
		/// Serialize the object to an XML string and write the result to the text writer.
		/// </summary>
		/// <param name="obj">Object to serialize.</param>
		/// <param name="writer">Text writer for the XML result.</param>
		/// <param name="options">Options to modify the string output behaviour.</param>
		public static void Serialize(object obj, TextWriter writer, XmlOptions options = null)
		{
			SerializeToWriter(obj, writer, options, CancellationToken.None);
		}

		/// <summary>
		/// Obsolete. Use Serialize(object, StringBuilder, XmlOptions) instead.
		/// </summary>
		[Obsolete("Use Serialize(object, StringBuilder, XmlOptions) instead.")]
		public static void Serialize(object obj, XmlOptions options, StringBuilder resultStore)
		{
			Serialize(obj, resultStore, options);
		}

		/// <summary>
		/// Obsolete. Use Serialize(object, TextWriter, XmlOptions) instead.
		/// </summary>
		[Obsolete("Use Serialize(object, TextWriter, XmlOptions) instead.")]
		public static void Serialize(object obj, XmlOptions options, TextWriter resultStore)
		{
			Serialize(obj, resultStore, options);
		}

		/// <summary>
		/// Deserialize the XML string to an XDocument value which can be used to further process to a custom object.
		/// </summary>
		/// <param name="xmlStr">XML representation of an object.</param>
		/// <param name="options"></param>
		/// <returns>An XDocument representing the XML values found in the XML string.</returns>
		public static XDocument Deserialize(string xmlStr, XmlOptions options = null)
		{
			return Deserialize(new StringReader(xmlStr), options);
		}

		/// <summary>
		/// Deserialize the XML string to an XDocument value which can be used to further process to a custom object.
		/// </summary>
		/// <param name="reader">A reader that will read an XML string.</param>
		/// <param name="options"></param>
		/// <returns>An XDocument representing the XML values found in the XML string.</returns>
		public static XDocument Deserialize(TextReader reader, XmlOptions options = null)
		{
			XmlReader xmlReader = (options?.ReaderSettings != null) ? XmlReader.Create(reader, options.ReaderSettings) : XmlReader.Create(reader);
			using (xmlReader)
			{
				return TranslateXmlErrors(() => XDocument.Load(xmlReader));
			}
		}

		/// <summary>
		/// Deserialize the XML string to an instance of the target type.
		/// </summary>
		/// <param name="xmlStr">XML representation of an object.</param>
		/// <param name="options"></param>
		/// <typeparam name="TTarget">Target type of the instance.</typeparam>
		/// <returns>Instance of the target type with the values of the XML values applied.</returns>
		public static TTarget Deserialize<TTarget>(string xmlStr, XmlOptions options = null)
		{
			return (TTarget)ReadAs(typeof(TTarget), new StringReader(xmlStr), options, CancellationToken.None);
		}

		/// <summary>
		/// Deserialize the XML values to be read from the text reader to an instance of the target type.
		/// </summary>
		/// <param name="reader">Text reader from which to read the XML values.</param>
		/// <param name="options"></param>
		/// <typeparam name="TTarget">Target type of the instance.</typeparam>
		/// <returns>Instance of the target type with the values of the XML values applied.</returns>
		public static TTarget Deserialize<TTarget>(TextReader reader, XmlOptions options = null)
		{
			return (TTarget)ReadAs(typeof(TTarget), reader, options, CancellationToken.None);
		}

		/// <summary>
		/// Deserialize the XML values to be read from the XML document to an instance of the target type.
		/// </summary>
		/// <param name="document">XML document from which to read the XML values.</param>
		/// <param name="options"></param>
		/// <typeparam name="TTarget">Target type of the instance.</typeparam>
		/// <returns>Instance of the target type with the values of the XML values applied.</returns>
		public static TTarget Deserialize<TTarget>(XDocument document, XmlOptions options = null)
		{
			return (TTarget)ReadAs(typeof(TTarget), document, options, CancellationToken.None);
		}

		/// <summary>
		/// Deserialize the XML string to an instance of the target type.
		/// </summary>
		/// <param name="targetType">Target type of the instance.</param>
		/// <param name="xmlStr">XML representation of an object.</param>
		/// <param name="options"></param>
		/// <returns>Instance of the target type with the values of the XML values applied.</returns>
		public static object Deserialize(Type targetType, string xmlStr, XmlOptions options = null)
		{
			return ReadAs(targetType, new StringReader(xmlStr), options, CancellationToken.None);
		}

		/// <summary>
		/// Deserialize the XML values to be read from the text reader to an instance of the target type.
		/// </summary>
		/// <param name="targetType">Target type of the instance.</param>
		/// <param name="reader">Text reader from which to read the XML values.</param>
		/// <param name="options"></param>
		/// <returns>Instance of the target type with the values of the XML values applied.</returns>
		public static object Deserialize(Type targetType, TextReader reader, XmlOptions options = null)
		{
			return ReadAs(targetType, reader, options, CancellationToken.None);
		}

		/// <summary>
		/// Deserialize the XML values to be read from the XML document to an instance of the target type.
		/// </summary>
		/// <param name="targetType">Target type of the instance.</param>
		/// <param name="document">XML document from which to read the XML values.</param>
		/// <param name="options"></param>
		/// <returns>Instance of the target type with the values of the XML values applied.</returns>
		public static object Deserialize(Type targetType, XDocument document, XmlOptions options = null)
		{
			return ReadAs(targetType, document, options, CancellationToken.None);
		}

		/// <summary>
		/// Deserialize the XML string and apply the values to an existing target object.
		/// </summary>
		/// <param name="target">The target object onto which the XML values should be applied.</param>
		/// <param name="xmlStr">XML representation of an object.</param>
		/// <param name="options"></param>
		public static void Deserialize(object target, string xmlStr, XmlOptions options = null)
		{
			ReadInto(target, new StringReader(xmlStr), options, CancellationToken.None);
		}

		/// <summary>
		/// Deserialize the XML values to be read from the text reader to an existing target object.
		/// </summary>
		/// <param name="target">The target object onto which the XML values should be applied.</param>
		/// <param name="reader">Text reader from which to read the XML values.</param>
		/// <param name="options"></param>
		public static void Deserialize(object target, TextReader reader, XmlOptions options = null)
		{
			ReadInto(target, reader, options, CancellationToken.None);
		}

		/// <summary>
		/// Deserialize the XML values to be read from the XML document to an existing target object.
		/// </summary>
		/// <param name="target">The target object onto which the XML values should be applied.</param>
		/// <param name="document">XML document from which to read the XML values.</param>
		/// <param name="options"></param>
		public static void Deserialize(object target, XDocument document, XmlOptions options = null)
		{
			ReadInto(target, document, options, CancellationToken.None);
		}

		#region Async
		/// <summary>
		/// Serialize the object async to an XML-string.
		/// </summary>
		/// <param name="obj">Object to serialize.</param>
		/// <param name="options">Options to modify the string output behaviour.</param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		/// <returns>An XML representation of the given object.</returns>
		public static Task<string> SerializeAsync(object obj, XmlOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => SerializeToString(obj, options, cancellationToken), cancellationToken);
		}

		/// <summary>
		/// Serialize the object async to an XML string and write the result to the result store.
		/// </summary>
		/// <param name="obj">Object to serialize.</param>
		/// <param name="resultStore">Write cache for the XML result.</param>
		/// <param name="options">Options to modify the string output behaviour.</param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		public static Task SerializeAsync(object obj, StringBuilder resultStore, XmlOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => SerializeToBuilder(obj, resultStore, options, cancellationToken), cancellationToken);
		}

		/// <summary>
		/// Serialize the object async to an XML string and write the result to the text writer.
		/// </summary>
		/// <param name="obj">Object to serialize.</param>
		/// <param name="writer">Text writer for the XML result.</param>
		/// <param name="options">Options to modify the string output behaviour.</param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		public static Task SerializeAsync(object obj, TextWriter writer, XmlOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => SerializeToWriter(obj, writer, options, cancellationToken), cancellationToken);
		}

		/// <summary>
		/// Deserialize the XML string async to an XDocument value which can be used to further process to a custom object.
		/// </summary>
		/// <param name="xmlStr">XML representation of an object.</param>
		/// <param name="options"></param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		/// <returns>An XDocument representing the XML values found in the XML string.</returns>
		public static Task<XDocument> DeserializeAsync(string xmlStr, XmlOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => Deserialize(xmlStr, options), cancellationToken);
		}

		/// <summary>
		/// Deserialize the XML string async to an XDocument value which can be used to to further process to a custom object.
		/// </summary>
		/// <param name="reader">A reader that will read an XML string.</param>
		/// <param name="options"></param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		/// <returns>An XDocument representing the XML values found in the XML string.</returns>
		public static Task<XDocument> DeserializeAsync(TextReader reader, XmlOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => Deserialize(reader, options), cancellationToken);
		}

		/// <summary>
		/// Deserialize the XML string async to an instance of the target type.
		/// </summary>
		/// <param name="xmlStr">XML representation of an object.</param>
		/// <param name="options"></param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		/// <typeparam name="TTarget">Target type of the instance.</typeparam>
		/// <returns>Instance of the target type with the values of the XML values applied.</returns>
		public static Task<TTarget> DeserializeAsync<TTarget>(string xmlStr, XmlOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => (TTarget)ReadAs(typeof(TTarget), new StringReader(xmlStr), options, cancellationToken), cancellationToken);
		}

		/// <summary>
		/// Deserialize the XML values async to be read from the text reader to an instance of the target type.
		/// </summary>
		/// <param name="reader">Text reader from which to read the XML values.</param>
		/// <param name="options"></param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		/// <typeparam name="TTarget">Target type of the instance.</typeparam>
		/// <returns>Instance of the target type with the values of the XML values applied.</returns>
		public static Task<TTarget> DeserializeAsync<TTarget>(TextReader reader, XmlOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => (TTarget)ReadAs(typeof(TTarget), reader, options, cancellationToken), cancellationToken);
		}

		/// <summary>
		/// Deserialize the XML values async to be read from the XML document to an instance of the target type.
		/// </summary>
		/// <param name="document">XML document from which to read the XML values.</param>
		/// <param name="options"></param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		/// <typeparam name="TTarget">Target type of the instance.</typeparam>
		/// <returns>Instance of the target type with the values of the XML values applied.</returns>
		public static Task<TTarget> DeserializeAsync<TTarget>(XDocument document, XmlOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => (TTarget)ReadAs(typeof(TTarget), document, options, cancellationToken), cancellationToken);
		}

		/// <summary>
		/// Deserialize the XML string async to an instance of the target type.
		/// </summary>
		/// <param name="targetType">Target type of the instance.</param>
		/// <param name="xmlStr">XML representation of an object.</param>
		/// <param name="options"></param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		/// <returns>Instance of the target type with the values of the XML values applied.</returns>
		public static Task<object> DeserializeAsync(Type targetType, string xmlStr, XmlOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => ReadAs(targetType, new StringReader(xmlStr), options, cancellationToken), cancellationToken);
		}

		/// <summary>
		/// Deserialize the XML values async to be read from the text reader to an instance of the target type.
		/// </summary>
		/// <param name="targetType">Target type of the instance.</param>
		/// <param name="reader">Text reader from which to read the XML values.</param>
		/// <param name="options"></param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		/// <returns>Instance of the target type with the values of the XML values applied.</returns>
		public static Task<object> DeserializeAsync(Type targetType, TextReader reader, XmlOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => ReadAs(targetType, reader, options, cancellationToken), cancellationToken);
		}

		/// <summary>
		/// Deserialize the XML values async to be read from the XML document to an instance of the target type.
		/// </summary>
		/// <param name="targetType">Target type of the instance.</param>
		/// <param name="document">XML document from which to read the XML values.</param>
		/// <param name="options"></param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		/// <returns>Instance of the target type with the values of the XML values applied.</returns>
		public static Task<object> DeserializeAsync(Type targetType, XDocument document, XmlOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => ReadAs(targetType, document, options, cancellationToken), cancellationToken);
		}

		/// <summary>
		/// Deserialize the XML string async and apply the values to an existing target object.
		/// </summary>
		/// <param name="target">The target object onto which the XML values should be applied.</param>
		/// <param name="xmlStr">XML representation of an object.</param>
		/// <param name="options"></param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		public static Task DeserializeAsync(object target, string xmlStr, XmlOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => ReadInto(target, new StringReader(xmlStr), options, cancellationToken), cancellationToken);
		}

		/// <summary>
		/// Deserialize the XML values async to be read from the text reader to an existing target object.
		/// </summary>
		/// <param name="target">The target object onto which the XML values should be applied.</param>
		/// <param name="reader">Text reader from which to read the XML values.</param>
		/// <param name="options"></param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		public static Task DeserializeAsync(object target, TextReader reader, XmlOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => ReadInto(target, reader, options, cancellationToken), cancellationToken);
		}

		/// <summary>
		/// Deserialize the XML values async to be read from the XML document to an existing target object.
		/// </summary>
		/// <param name="target">The target object onto which the XML values should be applied.</param>
		/// <param name="document">XML document from which to read the XML values.</param>
		/// <param name="options"></param>
		/// <param name="cancellationToken">Stops the work at the next value when cancelled. The returned task is then cancelled.</param>
		/// <remarks>
		/// The work runs on a thread pool thread, including any serialization callbacks, so these must not use Unity APIs that only work on the main thread.
		/// Don't change the objects passed in until the task has completed. Platforms without thread support, such as WebGL, can't run this work in the background.
		/// </remarks>
		public static Task DeserializeAsync(object target, XDocument document, XmlOptions options = null, CancellationToken cancellationToken = default)
		{
			return Task.Run(() => ReadInto(target, document, options, cancellationToken), cancellationToken);
		}

		#endregion

		#region Root
		private static XmlSerializationDefinition GetDefinition(XmlOptions options)
		{
			return options?.SerializationDefinition ?? defaultOptions.SerializationDefinition;
		}

		/// <summary>
		/// The context at the root of a (de)serialization, which the serializer and the processors pass on to the values nested in it.
		/// </summary>
		private static SerializationContext CreateRootContext(XmlSerializationDefinition definition, CancellationToken cancellationToken)
		{
			return new SerializationContext(definition, cancellationToken);
		}

		private static string SerializeToString(object obj, XmlOptions options, CancellationToken cancellationToken)
		{
			using StringWriter resultStore = new StringWriter();
			SerializeToWriter(obj, resultStore, options, cancellationToken);
			return resultStore.ToString();
		}

		private static void SerializeToBuilder(object obj, StringBuilder resultStore, XmlOptions options, CancellationToken cancellationToken)
		{
			resultStore.ThrowIfNull(nameof(resultStore));

			using StringWriter writer = new StringWriter(resultStore);
			SerializeToWriter(obj, writer, options, cancellationToken);
		}

		private static void SerializeToWriter(object obj, TextWriter writer, XmlOptions options, CancellationToken cancellationToken)
		{
			writer.ThrowIfNull(nameof(writer));

			options ??= defaultOptions;

			XmlWriterSettings writerSettings = new XmlWriterSettings
			{
				Indent = !options.CompactOutput,
				OmitXmlDeclaration = options.HideHeader,
				Encoding = options.Encoding
			};

			TranslateXmlErrors(() =>
			{
				XDocument document = ToXml(obj, CreateRootContext(GetDefinition(options), cancellationToken));
				using XmlWriter xmlWriter = XmlWriter.Create(writer, writerSettings);
				document.Save(xmlWriter);
				return document;
			});
		}

		/// <summary>
		/// Performs the work, reporting what XML can't read or represent with this toolkit's own XmlException:
		/// text that isn't valid XML, a name that isn't valid in XML, or a character that XML can't hold.
		/// System.Xml reports these with its own XmlException or an ArgumentException.
		/// </summary>
		private static TResult TranslateXmlErrors<TResult>(Func<TResult> work)
		{
			try
			{
				return work();
			}
			catch (System.Xml.XmlException e)
			{
				throw new XmlException($"The XML data is invalid. {e.Message}", e);
			}
			catch (ArgumentException e) when (e is not ArgumentNullException)
			{
				throw new XmlException($"The data can't be represented in XML. {e.Message}", e);
			}
		}

		private static XmlReader CreateReader(TextReader reader, XmlOptions options)
		{
			return (options?.ReaderSettings != null) ?
				XmlReader.Create(reader, options.ReaderSettings) :
				XmlReader.Create(reader);
		}

		private static object ReadAs(Type targetType, TextReader reader, XmlOptions options, CancellationToken cancellationToken)
		{
			targetType.ThrowIfNull(nameof(targetType));
			reader.ThrowIfNull(nameof(reader));

			XmlSerializationDefinition definition = GetDefinition(options);
			return TranslateXmlErrors(() =>
			{
				using XmlReader xmlReader = CreateReader(reader, options);
				XDocument document = FromXml(new DeserializationState(definition, xmlReader), targetType);
				return FromXml(targetType, document, CreateRootContext(definition, cancellationToken));
			});
		}

		private static object ReadAs(Type targetType, XDocument document, XmlOptions options, CancellationToken cancellationToken)
		{
			targetType.ThrowIfNull(nameof(targetType));
			document.ThrowIfNull(nameof(document));

			return TranslateXmlErrors(() => FromXml(targetType, document, CreateRootContext(GetDefinition(options), cancellationToken)));
		}

		private static void ReadInto(object target, TextReader reader, XmlOptions options, CancellationToken cancellationToken)
		{
			target.ThrowIfNull(nameof(target));
			reader.ThrowIfNull(nameof(reader));

			XmlSerializationDefinition definition = GetDefinition(options);
			TranslateXmlErrors(() =>
			{
				using XmlReader xmlReader = CreateReader(reader, options);
				XDocument document = FromXml(new DeserializationState(definition, xmlReader), target.GetType());
				FromXml(target, document, CreateRootContext(definition, cancellationToken));
				return document;
			});
		}

		private static void ReadInto(object target, XDocument document, XmlOptions options, CancellationToken cancellationToken)
		{
			target.ThrowIfNull(nameof(target));
			document.ThrowIfNull(nameof(document));

			TranslateXmlErrors(() =>
			{
				FromXml(target, document, CreateRootContext(GetDefinition(options), cancellationToken));
				return document;
			});
		}
		#endregion

		#region To XML
		private static XDocument ToXml(object objectToSerialize, in SerializationContext context)
		{
			// If it's already a document, then don't bother.
			if (objectToSerialize is XDocument document)
			{
				return document;
			}

			// Create the document and add a declaration, if any.
			document = new XDocument();

			// Create the root element, if any.
			if (objectToSerialize == null)
			{
				return document;
			}

			// The type should define an XML root attribute.
			Type objectType = objectToSerialize.GetType();
			if (Attribute.GetCustomAttribute(objectType, typeof(XmlObjectAttribute), false) is not XmlObjectAttribute rootInfo)
			{
				throw new SerializationException($"The object to serialize of type {objectType.Name} has not defined an {nameof(XmlObjectAttribute)} attribute.");
			}

			// Serialize the object and define the name of the root element.
			XElement rootElement = Serializer.Serialize<XElement>(objectToSerialize, context);
			if (rootElement != null)
			{
				rootElement.Name = GetRootName(objectType, rootInfo);
				rootElement.Add(new XAttribute(XNamespace.Xmlns + XmlSerializationDefinition.XmlSchemaPrefix, XmlSerializationDefinition.XmlSchemaUrl));
			}
			document.Add(rootElement);

			return document;
		}
		#endregion

		#region From XML
		private static object FromXml(Type targetType, XDocument document, in SerializationContext context)
		{
			targetType.ThrowIfNull(nameof(targetType));
			document.ThrowIfNull(nameof(document));

			// If the root element is null, then don't bother and return the default type.
			if (document.Root == null)
			{
				return SerializationUtilities.GetDefaultValue(targetType);
			}

			ThrowIfRootNameDoesNotMatch(targetType, document.Root, context);
			return Serializer.Deserialize(targetType, document.Root, context);
		}

		private static void FromXml(object targetObject, XDocument document, in SerializationContext context)
		{
			targetObject.ThrowIfNull(nameof(targetObject));
			document.ThrowIfNull(nameof(document));

			if (document.Root != null)
			{
				ThrowIfRootNameDoesNotMatch(targetObject.GetType(), document.Root, context);
				Serializer.Deserialize(targetObject, document.Root, context);
			}
		}

		/// <summary>
		/// The root element must carry the name that serializing would give it: the root name of the type's XmlObject attribute, or the type's name.
		/// When the data holds type information for a sub-type, the name of that sub-type is expected instead, as it was written by an instance of it.
		/// </summary>
		/// <exception cref="SerializationException">The root element has a different name.</exception>
		private static void ThrowIfRootNameDoesNotMatch(Type targetType, XElement root, in SerializationContext context)
		{
			Type dataType = targetType;
			if ((context.Definition is XmlSerializationDefinition xmlDefinition) && (xmlDefinition.TypeResolutionFeature != null))
			{
				dataType = xmlDefinition.TypeResolutionFeature.FindTypeInSourceData(targetType, root, xmlDefinition, context);
			}

			XName expectedName = GetRootName(dataType, Attribute.GetCustomAttribute(dataType, typeof(XmlObjectAttribute), false) as XmlObjectAttribute);
			if (root.Name != expectedName)
			{
				string typeDescription = (dataType == targetType) ? $"type {targetType.Name}" : $"type {dataType.Name}, as found in the type information of the data for type {targetType.Name}";
				throw new SerializationException($"The root element of the XML data is named '{root.Name}', but '{expectedName}' is expected for {typeDescription}. The data is likely meant for a different type.");
			}
		}

		private static string GetRootName(Type type, XmlObjectAttribute rootInfo)
		{
			return !string.IsNullOrEmpty(rootInfo?.RootName) ? rootInfo.RootName : type.Name;
		}

		/// <summary>
		/// Read the XML data into a document, keeping only what can be deserialized into the root type.
		/// Elements and attributes the type can't consume are skipped while reading.
		/// </summary>
		private static XDocument FromXml(DeserializationState reader, Type rootType)
		{
			rootType.ThrowIfNull(nameof(rootType));

			XName typeResolutionKey = reader.definition.TypeResolutionFeature?.TypeResolutionKey ?? (XNamespace.Get(XmlTypeResolutionFeature.XmlSchemaUrl) + XmlTypeResolutionFeature.XmlTypeKey);
			XDocument document = new XDocument();

			while (reader.Read())
			{
				switch (reader.NodeType)
				{
					case XmlNodeType.XmlDeclaration:
						document.Declaration = ReadDeclaration(reader);
						break;
					case XmlNodeType.Element:
						document.Add(FilterElement(reader, rootType, typeResolutionKey));
						break;
					// Comments, processing instructions, document types and whitespace around the root element hold no data to deserialize.
				}
			}

			return document;
		}

		private static bool ReadNext(DeserializationState reader, out XNode node)
		{
			switch (reader.NodeType)
			{
				case XmlNodeType.Element:
					node = ReadElement(reader);
					break;
				case XmlNodeType.Text:
				case XmlNodeType.SignificantWhitespace:
				case XmlNodeType.Whitespace:
					node = ReadTextNode(reader);
					break;
				case XmlNodeType.CDATA:
					node = ReadCDataNode(reader);
					break;
				case XmlNodeType.Comment:
					node = ReadComment(reader);
					break;
				case XmlNodeType.ProcessingInstruction:
					node = ReadProcessingInstruction(reader);
					break;
				case XmlNodeType.EndElement:
					node = null;
					break;
				default:
					Log.Warning($"Xml node type {reader.NodeType.DisplayName()} is not supported.");
					node = null;
					break;
			}

			return node != null;
		}

		private static XDeclaration ReadDeclaration(DeserializationState reader)
		{
			if (reader.NodeType != XmlNodeType.XmlDeclaration)
			{
				throw new XmlException($"A declaration node is expected. Received: {reader.NodeType.DisplayName()}.");
			}

			string version = reader.MoveToAttribute("version") ? reader.Value : string.Empty;
			string encoding = reader.MoveToAttribute("encoding") ? reader.Value : string.Empty;
			string standalone = reader.MoveToAttribute("standalone") ? reader.Value : string.Empty;
			reader.MoveToElement();

			return new XDeclaration(version, encoding, standalone);
		}

		/// <summary>
		/// Read the element in full, with all of its attributes and child nodes.
		/// </summary>
		private static XElement ReadElement(DeserializationState reader)
		{
			if (reader.NodeType != XmlNodeType.Element)
			{
				throw new XmlException($"An element node is expected. Received: {reader.NodeType.DisplayName()}.");
			}

			XElement element = new XElement(reader.ElementName);
			if (reader.HasAttributes)
			{
				while (reader.MoveToNextAttribute())
				{
					element.Add(ReadAttribute(reader));
				}

				reader.MoveToElement();
			}

			// Return already if it's empty, e.g. <element />
			if (reader.IsEmptyElement)
			{
				return element;
			}

			// Keep reading until encountering the end element.
			while (reader.Read())
			{
				if (reader.NodeType == XmlNodeType.EndElement)
				{
					break;
				}

				if (ReadNext(reader, out XNode nextNode))
				{
					element.Add(nextNode);
				}
			}

			return element;
		}

		/// <summary>
		/// Read the element, keeping only the attributes and child elements that can be deserialized into the target type.
		/// </summary>
		/// <param name="reader">The reader, positioned on the element.</param>
		/// <param name="targetType">The type the element will be deserialized into.</param>
		/// <param name="typeResolutionKey">The default key under which type information is stored.</param>
		/// <param name="entryNames">For (nested) lists: the name the entries must have on each level of nesting, starting with the entries of this element. Empty, or a null name, when any name is accepted.</param>
		private static XElement FilterElement(DeserializationState reader, Type targetType, XName typeResolutionKey, ArraySegment<XName> entryNames = default)
		{
			if (reader.NodeType != XmlNodeType.Element)
			{
				throw new XmlException($"An element node is expected. Received: {reader.NodeType.DisplayName()}.");
			}

			XmlFilterSchema schema = XmlFilterSchema.Get(targetType, typeResolutionKey);
			if (schema.Kind == XmlFilterSchema.FilterKind.ReadAll)
			{
				return ReadElement(reader);
			}

			XElement element = new XElement(reader.ElementName);
			if (reader.HasAttributes)
			{
				while (reader.MoveToNextAttribute())
				{
					XName attributeName = reader.AttributeName;
					if (schema.IsAttributeSupported(attributeName))
					{
						element.Add(new XAttribute(attributeName, reader.Value));
					}
				}

				reader.MoveToElement();
			}

			// Return already if it's empty, e.g. <element />
			if (reader.IsEmptyElement)
			{
				return element;
			}

			// Keep reading until encountering the end element. Custom objects and collections
			// only consume child elements, so any other content is passed over.
			while (reader.Read())
			{
				if (reader.NodeType == XmlNodeType.EndElement)
				{
					break;
				}

				if (reader.NodeType != XmlNodeType.Element)
				{
					continue;
				}

				if (!schema.TryGetChildType(reader.ElementName, entryNames, out Type childType, out ArraySegment<XName> childEntryNames))
				{
					SkipElement(reader);
				}
				else if (childType != null)
				{
					element.Add(FilterElement(reader, childType, typeResolutionKey, childEntryNames));
				}
				else
				{
					element.Add(ReadElement(reader));
				}
			}

			return element;
		}

		/// <summary>
		/// Move the reader past the element without creating any nodes for it.
		/// </summary>
		private static void SkipElement(DeserializationState reader)
		{
			if (reader.NodeType != XmlNodeType.Element)
			{
				throw new XmlException($"An element node is expected. Received: {reader.NodeType.DisplayName()}.");
			}

			// Return already if it's empty, e.g. <element />
			if (reader.IsEmptyElement)
			{
				return;
			}

			// Keep reading until encountering the end element at the same depth.
			int depth = reader.Depth;
			while (reader.Read())
			{
				if ((reader.NodeType == XmlNodeType.EndElement) && (reader.Depth == depth))
				{
					break;
				}
			}
		}

		private static XText ReadTextNode(DeserializationState reader)
		{
			return new XText(reader.Value);
		}

		private static XCData ReadCDataNode(DeserializationState reader)
		{
			return new XCData(reader.Value);
		}

		private static XComment ReadComment(DeserializationState reader)
		{
			return new XComment(reader.Value);
		}

		private static XProcessingInstruction ReadProcessingInstruction(DeserializationState reader)
		{
			return new XProcessingInstruction(reader.Name, reader.Value);
		}

		private static XAttribute ReadAttribute(DeserializationState reader)
		{
			return new XAttribute(reader.AttributeName, reader.Value);
		}
		#endregion

	}
}