using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using ImpossibleOdds.Xml.Processors;

namespace ImpossibleOdds.Xml
{
	public class XmlSerializationDefinition : IXmlSerializationDefinition
	{
		public const string XmlSchemaUrl = "http://www.w3.org/2001/XMLSchema-instance";
		public const string XmlSchemaPrefix = "xsi";
		public const string XmlTypeKey = "type";

		private readonly ISerializationProcessor[] serializationProcessors;
		private readonly IDeserializationProcessor[] deserializationProcessors;
		private readonly ParallelProcessingFeature parallelProcessingFeature;
		private readonly NullValueHandlingFeature nullValueHandlingFeature = new NullValueHandlingFeature();

		/// <inheritdoc />
		public IReadOnlyList<ISerializationProcessor> SerializationProcessors => serializationProcessors;

		/// <inheritdoc />
		public IReadOnlyList<IDeserializationProcessor> DeserializationProcessors => deserializationProcessors;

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

		/// <summary>
		/// How members with a null value are written: <see cref="NullValueHandling.Include"/> (default) writes them as an element marked with <c>xsi:nil</c>,
		/// <see cref="NullValueHandling.Ignore"/> leaves them out. A member can override this on its attribute, and a member marked as required is always written.
		/// Members written as an XML attribute are always left out, as an attribute can't represent a null value. List entries and dictionary values are always written.
		/// </summary>
		public NullValueHandling NullValueHandling
		{
			get => nullValueHandlingFeature.DefaultHandling;
			set => nullValueHandlingFeature.DefaultHandling = value;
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
				typeof(float),
				typeof(double),
				typeof(bool),
				typeof(string),
				typeof(char),
				typeof(XElement)
			};

			XmlSequenceProcessor sequenceProcessor = new XmlSequenceProcessor()
			{
				ParallelProcessingFeature = parallelProcessingFeature
			};

			CallBackFeature<OnXmlSerializingAttribute, OnXmlSerializedAttribute, OnXmlDeserializingAttribute, OnXmlDeserializedAttribute> callbackFeature =
				new CallBackFeature<OnXmlSerializingAttribute, OnXmlSerializedAttribute, OnXmlDeserializingAttribute, OnXmlDeserializedAttribute>();
			RequiredValueFeature<XmlRequiredAttribute> requiredValueFeature = new RequiredValueFeature<XmlRequiredAttribute>();

			List<IProcessor> processors = new List<IProcessor>()
			{
				new NullValueProcessor(),
				new ExactMatchProcessor(),
				new XmlEnumProcessor()
				{
					AliasFeature = new EnumAliasFeature<XmlEnumStringAttribute, XmlEnumAliasAttribute>()
				},
				new XmlPrimitiveTypeProcessor(),
				new DecimalProcessor(),
				new DateTimeProcessor(),
				new TimeSpanProcessor(),
				new VersionProcessor(),
				new GuidProcessor(),
				new IPAddressProcessor(),
				new IPEndPointProcessor(),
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
				// Before the regular sequence processor, as both accept lists.
				new XmlCustomSequenceProcessor(TypeResolutionFeature, sequenceProcessor)
				{
					CallbackFeature = callbackFeature,
					RequiredValueFeature = requiredValueFeature
				},
				sequenceProcessor,
				new XmlCustomObjectProcessor(TypeResolutionFeature)
				{
					CallbackFeature = callbackFeature,
					RequiredValueFeature = requiredValueFeature,
					ParallelProcessingFeature = parallelProcessingFeature,
					NullValueHandlingFeature = nullValueHandlingFeature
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