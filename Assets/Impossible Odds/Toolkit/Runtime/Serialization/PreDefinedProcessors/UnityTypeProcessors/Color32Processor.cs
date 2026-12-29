using System.Collections;
using UnityEngine;

namespace ImpossibleOdds.Serialization.Processors
{
	public class Color32SequenceProcessor : UnityPrimitiveSequenceProcessor<Color32>
	{
		public Color32SequenceProcessor(ISequenceSerializationConfiguration configuration)
		: base(configuration)
		{ }
		
		public override int Size => 4;

		protected override IList Serialize(Color32 value, in SerializationContext context)
		{
			IList result = Configuration.CreateSequenceInstance(Size);
			SetElement(result, 0, Serializer.Serialize(value.r, context), context);
			SetElement(result, 1, Serializer.Serialize(value.g, context), context);
			SetElement(result, 2, Serializer.Serialize(value.b, context), context);
			SetElement(result, 3, Serializer.Serialize(value.a, context), context);
			return result;
		}

		protected override Color32 Deserialize(IList sequenceData)
		{
			return new Color32(
				SerializationUtilities.ConvertToPrimitive<byte>(sequenceData[0]),
				SerializationUtilities.ConvertToPrimitive<byte>(sequenceData[1]),
				SerializationUtilities.ConvertToPrimitive<byte>(sequenceData[2]),
				SerializationUtilities.ConvertToPrimitive<byte>(sequenceData[3]));
		}
	}

	public class Color32LookupProcessor : UnityPrimitiveLookupProcessor<Color32>
	{
		private static readonly string[] RGBA = { "r", "g", "b", "a" };

		public Color32LookupProcessor(ILookupSerializationConfiguration configuration)
		: base(configuration)
		{ }

		public override string[] Keys => RGBA;

		protected override IDictionary Serialize(Color32 value, in SerializationContext context)
		{
			IDictionary result = Configuration.CreateLookupInstance(4);
			SetEntry(result, Serializer.Serialize(RGBA[0], context), Serializer.Serialize(value.r, context), context);
			SetEntry(result, Serializer.Serialize(RGBA[1], context), Serializer.Serialize(value.g, context), context);
			SetEntry(result, Serializer.Serialize(RGBA[2], context), Serializer.Serialize(value.b, context), context);
			SetEntry(result, Serializer.Serialize(RGBA[3], context), Serializer.Serialize(value.a, context), context);

			return result;
		}

		protected override Color32 Deserialize(IDictionary lookupData)
		{
			return new Color32(
				SerializationUtilities.ConvertToPrimitive<byte>(lookupData[RGBA[0]]),
				SerializationUtilities.ConvertToPrimitive<byte>(lookupData[RGBA[1]]),
				SerializationUtilities.ConvertToPrimitive<byte>(lookupData[RGBA[2]]),
				SerializationUtilities.ConvertToPrimitive<byte>(lookupData[RGBA[3]]));
		}
	}

	public class Color32Processor : UnityPrimitiveSwitchProcessor<Color32SequenceProcessor, Color32LookupProcessor, Color32>
	{
		public Color32Processor(ISequenceSerializationConfiguration sequenceConfiguration, ILookupSerializationConfiguration lookupConfiguration, PrimitiveProcessingMethod preferredProcessingMethod)
		: this(new Color32SequenceProcessor(sequenceConfiguration), new Color32LookupProcessor(lookupConfiguration), preferredProcessingMethod)
		{ }

		public Color32Processor(Color32SequenceProcessor sequenceProcessor, Color32LookupProcessor lookupProcessor, PrimitiveProcessingMethod preferredProcessingMethod)
		: base(sequenceProcessor, lookupProcessor, preferredProcessingMethod)
		{ }
	}
}