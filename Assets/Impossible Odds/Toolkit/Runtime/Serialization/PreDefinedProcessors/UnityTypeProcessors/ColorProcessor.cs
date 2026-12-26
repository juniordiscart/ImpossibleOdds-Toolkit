using System;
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
			result.Add(Serializer.Serialize(value.r, context));
			result.Add(Serializer.Serialize(value.g, context));
			result.Add(Serializer.Serialize(value.b, context));
			result.Add(Serializer.Serialize(value.a, context));
			return result;
		}

		protected override Color Deserialize(IList sequenceData)
		{
			return new Color(
				Convert.ToSingle(sequenceData[0]),
				Convert.ToSingle(sequenceData[1]),
				Convert.ToSingle(sequenceData[2]),
				Convert.ToSingle(sequenceData[3]));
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
			result.Add(Serializer.Serialize(RGBA[0], context), Serializer.Serialize(value.r, context));
			result.Add(Serializer.Serialize(RGBA[1], context), Serializer.Serialize(value.g, context));
			result.Add(Serializer.Serialize(RGBA[2], context), Serializer.Serialize(value.b, context));
			result.Add(Serializer.Serialize(RGBA[3], context), Serializer.Serialize(value.a, context));
			return result;
		}

		protected override Color Deserialize(IDictionary lookupData)
		{
			return new Color(
				Convert.ToSingle(lookupData[RGBA[0]]),
				Convert.ToSingle(lookupData[RGBA[1]]),
				Convert.ToSingle(lookupData[RGBA[2]]),
				Convert.ToSingle(lookupData[RGBA[3]]));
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