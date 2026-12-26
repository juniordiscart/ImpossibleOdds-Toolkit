using System;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;

namespace ImpossibleOdds.Xml.Processors
{
	public abstract class UnityPrimitiveXmlSwitchProcessor<TAttributesProcessor, TElementsProcessor, TPrimitive> : IUnityPrimitiveXmlSwitchProcessor, ISerializationProcessor, IDeserializationProcessor
	where TAttributesProcessor : UnityPrimitiveXmlAttributesProcessor<TPrimitive>
	where TElementsProcessor : UnityPrimitiveXmlElementsProcessor<TPrimitive>
	{
		public TAttributesProcessor AttributesProcessor { get; }

		public TElementsProcessor ElementsProcessor { get; }

		public XmlPrimitiveProcessingMethod ProcessingMethod { get; set; }

		public UnityPrimitiveXmlSwitchProcessor(TAttributesProcessor attributesProcessor, TElementsProcessor elementsProcessor, XmlPrimitiveProcessingMethod preferredProcessingMethod)
		{
			attributesProcessor.ThrowIfNull(nameof(attributesProcessor));
			elementsProcessor.ThrowIfNull(nameof(elementsProcessor));

			AttributesProcessor = attributesProcessor;
			ElementsProcessor = elementsProcessor;
			ProcessingMethod = preferredProcessingMethod;
		}

		/// <inheritdoc />
		public bool TrySerialize(object objectToSerialize, in SerializationContext context, out object result)
		{
			switch (ProcessingMethod)
			{
				case XmlPrimitiveProcessingMethod.Attributes:
					return AttributesProcessor.TrySerialize(objectToSerialize, context, out result);
				case XmlPrimitiveProcessingMethod.Elements:
					return ElementsProcessor.TrySerialize(objectToSerialize, context, out result);
				default:
					// An unknown processing method handles nothing, so that the next processor is tried.
					result = null;
					return false;
			}
		}

		/// <inheritdoc />
		public bool TryDeserialize(Type targetType, object dataToDeserialize, in SerializationContext context, out object result)
		{
			switch (ProcessingMethod)
			{
				case XmlPrimitiveProcessingMethod.Attributes:
					return AttributesProcessor.TryDeserialize(targetType, dataToDeserialize, context, out result);
				case XmlPrimitiveProcessingMethod.Elements:
					return ElementsProcessor.TryDeserialize(targetType, dataToDeserialize, context, out result);
				default:
					// An unknown processing method handles nothing, so that the next processor is tried.
					result = null;
					return false;
			}
		}

		/// <summary>
		/// Does the processor of the current processing method accept the object to serialize?
		/// </summary>
		public virtual bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			return ProcessingMethod switch
			{
				XmlPrimitiveProcessingMethod.Attributes => AttributesProcessor.CanSerialize(objectToSerialize, definition),
				XmlPrimitiveProcessingMethod.Elements => ElementsProcessor.CanSerialize(objectToSerialize, definition),
				_ => false
			};
		}

		/// <summary>
		/// Does the processor of the current processing method accept the data to deserialize to the target type?
		/// </summary>
		public virtual bool CanDeserialize(Type targetType, object dataToDeserialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			return ProcessingMethod switch
			{
				XmlPrimitiveProcessingMethod.Attributes => AttributesProcessor.CanDeserialize(targetType, dataToDeserialize, definition),
				XmlPrimitiveProcessingMethod.Elements => ElementsProcessor.CanDeserialize(targetType, dataToDeserialize, definition),
				_ => false
			};
		}
	}
}