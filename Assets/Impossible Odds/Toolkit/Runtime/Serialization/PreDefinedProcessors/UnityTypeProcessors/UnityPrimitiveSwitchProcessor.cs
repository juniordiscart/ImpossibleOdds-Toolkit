using System;
using System.Collections;

namespace ImpossibleOdds.Serialization.Processors
{
	public abstract class UnityPrimitiveSwitchProcessor<TSequenceProcessor, TLookupProcessor, TPrimitive> : IUnityPrimitiveSwitchProcessor, ISerializationProcessor, IDeserializationProcessor
		where TSequenceProcessor : UnityPrimitiveSequenceProcessor<TPrimitive>
		where TLookupProcessor : UnityPrimitiveLookupProcessor<TPrimitive>
	{
		public TSequenceProcessor SequenceProcessor { get; }

		public TLookupProcessor LookupProcessor { get; }

		public PrimitiveProcessingMethod ProcessingMethod { get; set; }

		public UnityPrimitiveSwitchProcessor(TSequenceProcessor sequenceProcessor, TLookupProcessor lookupProcessor, PrimitiveProcessingMethod preferredProcessingMethod)
		{
			sequenceProcessor.ThrowIfNull(nameof(sequenceProcessor));
			lookupProcessor.ThrowIfNull(nameof(lookupProcessor));

			SequenceProcessor = sequenceProcessor;
			LookupProcessor = lookupProcessor;
			ProcessingMethod = preferredProcessingMethod;
		}

		/// <inheritdoc />
		public bool TrySerialize(object objectToSerialize, in SerializationContext context, out object result)
		{
			switch (ProcessingMethod)
			{
				case PrimitiveProcessingMethod.Sequence:
					return SequenceProcessor.TrySerialize(objectToSerialize, context, out result);
				case PrimitiveProcessingMethod.Lookup:
					return LookupProcessor.TrySerialize(objectToSerialize, context, out result);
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
				case PrimitiveProcessingMethod.Sequence:
					return SequenceProcessor.TryDeserialize(targetType, dataToDeserialize, context, out result);
				case PrimitiveProcessingMethod.Lookup:
					return LookupProcessor.TryDeserialize(targetType, dataToDeserialize, context, out result);
				default:
					// An unknown processing method handles nothing, so that the next processor is tried.
					result = null;
					return false;
			}
		}

		/// <summary>
		/// Does the processor of the current processing method accept the object to serialize?
		/// </summary>
		public bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			return ProcessingMethod switch
			{
				PrimitiveProcessingMethod.Sequence => SequenceProcessor.CanSerialize(objectToSerialize, definition),
				PrimitiveProcessingMethod.Lookup => LookupProcessor.CanSerialize(objectToSerialize, definition),
				_ => false
			};
		}

		/// <summary>
		/// Does the processor of the current processing method accept the data to deserialize to the target type?
		/// </summary>
		public bool CanDeserialize(Type targetType, object dataToDeserialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			return ProcessingMethod switch
			{
				PrimitiveProcessingMethod.Sequence => SequenceProcessor.CanDeserialize(targetType, dataToDeserialize, definition),
				PrimitiveProcessingMethod.Lookup => LookupProcessor.CanDeserialize(targetType, dataToDeserialize, definition),
				_ => false
			};
		}
	}
}