using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using ImpossibleOdds.Xml.Processors;

namespace ImpossibleOdds.Xml
{
	public class XmlSerializationDefinition : IXmlSerializationDefinition
	{
		public const string XmlSchemaURL = "http://www.w3.org/2001/XMLSchema-instance";
		public const string XmlSchemaPrefix = "xsi";
		public const string XmlTypeKey = "type";

		private readonly ISerializationProcessor[] serializationProcessors;
		private readonly IDeserializationProcessor[] deserializationProcessors;
		private readonly ParallelProcessingFeature parallelProcessingFeature;

		/// <inheritdoc />
		public IReadOnlyList<ISerializationProcessor> SerializationProcessors => serializationProcessors;

		/// <inheritdoc />
		public IReadOnlyList<IDeserializationProcessor> DeserializationProcessors => deserializationProcessors;

		/// <inheritdoc />
		public IFormatProvider FormatProvider { get; set; } = CultureInfo.InvariantCulture;

		/// <inheritdoc />
		public HashSet<Type> SupportedTypes { get; }

		/// <inheritdoc />
		public ISerializationDefinition AttributeSerializationDefinition { get; set; }

		/// <inheritdoc />
		public ISerializationDefinition CDataSerializationDefinition { get; set; }

		/// <summary>
		/// The feature that resolves and inserts type information for custom objects.
		/// </summary>
		public IXmlTypeResolutionFeature TypeResolutionFeature { get; }

		public bool ParallelProcessingEnabled
		{
			get => parallelProcessingFeature.Enabled;
			set => parallelProcessingFeature.Enabled = value;
		}

		public XmlSerializationDefinition()
		: this(false)
		{ }

		public XmlSerializationDefinition(bool enableParallelProcessing)
		{
			parallelProcessingFeature = new ParallelProcessingFeature()
			{
				Enabled = enableParallelProcessing
			};

			TypeResolutionFeature = new XmlTypeResolutionFeature();

			XmlPrimitiveProcessingMethod defaultProcessingMethod =
#if IMPOSSIBLE_ODDS_XML_UNITY_TYPES_AS_ATTRIBUTES
				XmlPrimitiveProcessingMethod.Attributes;
#else
				XmlPrimitiveProcessingMethod.Elements;
#endif

			SupportedTypes = new HashSet<Type>()
			{
				typeof(byte),
				typeof(short),
				typeof(int),
				typeof(long),
				typeof(double),
				typeof(bool),
				typeof(string),
				typeof(char),
				typeof(XElement)
			};

			List<IProcessor> processors = new List<IProcessor>()
			{
				new NullValueProcessor(),
				new ExactMatchProcessor(),
				new XmlEnumProcessor()
				{
					AliasFeature = new EnumAliasFeature<XmlEnumStringAttribute, XmlEnumAliasAttribute>()
				},
				new PrimitiveTypeProcessor(),
				new DecimalProcessor(),
				new DateTimeProcessor(),
				new VersionProcessor(),
				new GuidProcessor(),
				new StringProcessor(),
				new XmlVector2Processor(defaultProcessingMethod),
				new XmlVector2IntProcessor(defaultProcessingMethod),
				new XmlVector3Processor(defaultProcessingMethod),
				new XmlVector3IntProcessor(defaultProcessingMethod),
				new XmlVector4Processor(defaultProcessingMethod),
				new XmlQuaternionProcessor(defaultProcessingMethod),
				new XmlColorProcessor(defaultProcessingMethod),
				new XmlColor32Processor(defaultProcessingMethod),
				new XmlLookupProcessor()
				{
					ParallelProcessingFeature = parallelProcessingFeature
				},
				new XmlSequenceProcessor()
				{
					ParallelProcessingFeature = parallelProcessingFeature
				},
				new XmlCustomObjectProcessor(TypeResolutionFeature)
				{
					CallbackFeature = new CallBackFeature<OnXmlSerializingAttribute, OnXmlSerializedAttribute, OnXmlDeserializingAttribute, OnXmlDeserializedAttribute>(),
					RequiredValueFeature = new RequiredValueFeature<XmlRequiredAttribute>(),
					ParallelProcessingFeature = parallelProcessingFeature
				},
			};

			serializationProcessors = processors.Where(p => p is ISerializationProcessor).Cast<ISerializationProcessor>().ToArray();
			deserializationProcessors = processors.Where(p => p is IDeserializationProcessor).Cast<IDeserializationProcessor>().ToArray();

			AttributeSerializationDefinition = new XmlAttributeSerializationDefinition();
			CDataSerializationDefinition = new XmlCDataSerializationDefinition();
		}

		/// <summary>
		/// Update the registered processors that handle Unity primitive types to switch to a different (de)serialization style.
		/// </summary>
		/// <param name="preferredProcessingMethod">The preferred processing method.</param>
		public void UpdateUnityPrimitiveRepresentation(XmlPrimitiveProcessingMethod preferredProcessingMethod)
		{
			foreach (ISerializationProcessor processor in serializationProcessors)
			{
				if (processor is IUnityPrimitiveXmlSwitchProcessor switchProcessor)
				{
					switchProcessor.ProcessingMethod = preferredProcessingMethod;
				}
			}

			foreach (IDeserializationProcessor processor in deserializationProcessors)
			{
				if (processor is IUnityPrimitiveXmlSwitchProcessor switchProcessor)
				{
					switchProcessor.ProcessingMethod = preferredProcessingMethod;
				}
			}
		}
	}
}