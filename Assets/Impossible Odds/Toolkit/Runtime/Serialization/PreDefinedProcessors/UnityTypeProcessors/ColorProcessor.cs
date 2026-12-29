using System.Collections;
using UnityEngine;

namespace ImpossibleOdds.Serialization.Processors
{
	public class ColorSequenceProcessor : UnityPrimitiveSequenceProcessor<Color>
	{
		public ColorSequenceProcessor(ISequenceSerializationConfiguration configuration)
		: base(configuration)
		{ }
		
		public override int Size => 4;

		protected override IList Serialize(Color value, in SerializationContext context)
		{
			IList result = Configuration.CreateSequenceInstance(Size);
			SetElement(result, 0, Serializer.Serialize(value.r, context), context);
			SetElement(result, 1, Serializer.Serialize(value.g, context), context);
			SetElement(result, 2, Serializer.Serialize(value.b, context), context);
			SetElement(result, 3, Serializer.Serialize(value.a, context), context);
			return result;
		}

		protected override Color Deserialize(IList sequenceData)
		{
			return new Color(
				SerializationUtilities.ConvertToPrimitive<float>(sequenceData[0]),
				SerializationUtilities.ConvertToPrimitive<float>(sequenceData[1]),
				SerializationUtilities.ConvertToPrimitive<float>(sequenceData[2]),
				SerializationUtilities.ConvertToPrimitive<float>(sequenceData[3]));
		}
	}

	public class ColorLookupProcessor : UnityPrimitiveLookupProcessor<Color>
	{
		private static readonly string[] RGBA = { "r", "g", "b", "a" };

		public ColorLookupProcessor(ILookupSerializationConfiguration configuration)
		: base(configuration)
		{ }

		public override string[] Keys => RGBA;
		
		protected override IDictionary Serialize(Color value, in SerializationContext context)
		{
			IDictionary result = Configuration.CreateLookupInstance(4);
			SetEntry(result, Serializer.Serialize(RGBA[0], context), Serializer.Serialize(value.r, context), context);
			SetEntry(result, Serializer.Serialize(RGBA[1], context), Serializer.Serialize(value.g, context), context);
			SetEntry(result, Serializer.Serialize(RGBA[2], context), Serializer.Serialize(value.b, context), context);
			SetEntry(result, Serializer.Serialize(RGBA[3], context), Serializer.Serialize(value.a, context), context);
			return result;
		}

		protected override Color Deserialize(IDictionary lookupData)
		{
			return new Color(
				SerializationUtilities.ConvertToPrimitive<float>(lookupData[RGBA[0]]),
				SerializationUtilities.ConvertToPrimitive<float>(lookupData[RGBA[1]]),
				SerializationUtilities.ConvertToPrimitive<float>(lookupData[RGBA[2]]),
				SerializationUtilities.ConvertToPrimitive<float>(lookupData[RGBA[3]]));
		}
	}

	public class ColorProcessor : UnityPrimitiveSwitchProcessor<ColorSequenceProcessor, ColorLookupProcessor, Color>
	{
		public ColorProcessor(ISequenceSerializationConfiguration sequenceConfiguration, ILookupSerializationConfiguration lookupConfiguration, PrimitiveProcessingMethod preferredProcessingMethod)
		: this(new ColorSequenceProcessor(sequenceConfiguration), new ColorLookupProcessor(lookupConfiguration), preferredProcessingMethod)
		{ }

		public ColorProcessor(ColorSequenceProcessor sequenceProcessor, ColorLookupProcessor lookupProcessor, PrimitiveProcessingMethod preferredProcessingMethod)
		: base(sequenceProcessor, lookupProcessor, preferredProcessingMethod)
		{ }
	}
}