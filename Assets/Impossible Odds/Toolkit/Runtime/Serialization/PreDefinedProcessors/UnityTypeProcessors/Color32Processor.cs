using System;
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
			result.Add(Serializer.Serialize(value.r, context));
			result.Add(Serializer.Serialize(value.g, context));
			result.Add(Serializer.Serialize(value.b, context));
			result.Add(Serializer.Serialize(value.a, context));
			return result;
		}

		protected override Color32 Deserialize(IList sequenceData)
		{
			return new Color32(
				Convert.ToByte(sequenceData[0]),
				Convert.ToByte(sequenceData[1]),
				Convert.ToByte(sequenceData[2]),
				Convert.ToByte(sequenceData[3]));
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
			result.Add(Serializer.Serialize(RGBA[0], context), Serializer.Serialize(value.r, context));
			result.Add(Serializer.Serialize(RGBA[1], context), Serializer.Serialize(value.g, context));
			result.Add(Serializer.Serialize(RGBA[2], context), Serializer.Serialize(value.b, context));
			result.Add(Serializer.Serialize(RGBA[3], context), Serializer.Serialize(value.a, context));

			return result;
		}

		protected override Color32 Deserialize(IDictionary lookupData)
		{
			return new Color32(
				Convert.ToByte(lookupData[RGBA[0]]),
				Convert.ToByte(lookupData[RGBA[1]]),
				Convert.ToByte(lookupData[RGBA[2]]),
				Convert.ToByte(lookupData[RGBA[3]]));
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