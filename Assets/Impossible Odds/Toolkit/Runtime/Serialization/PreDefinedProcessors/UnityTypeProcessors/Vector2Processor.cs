using System.Collections;
using UnityEngine;

namespace ImpossibleOdds.Serialization.Processors
{
	public class Vector2SequenceProcessor : UnityPrimitiveSequenceProcessor<Vector2>
	{
		public Vector2SequenceProcessor(ISequenceSerializationConfiguration configuration)
		: base(configuration)
		{ }

		public override int Size => 2;

		protected override Vector2 Deserialize(IList sequenceData)
		{
			return new Vector2(
				SerializationUtilities.ConvertToPrimitive<float>(sequenceData[0]),
				SerializationUtilities.ConvertToPrimitive<float>(sequenceData[1]));
		}

		protected override IList Serialize(Vector2 value, in SerializationContext context)
		{
			IList result = Configuration.CreateSequenceInstance(Size);
			SetElement(result, 0, Serializer.Serialize(value.x, context), context);
			SetElement(result, 1, Serializer.Serialize(value.y, context), context);
			return result;
		}
	}

	public class Vector2LookupProcessor : UnityPrimitiveLookupProcessor<Vector2>
	{
		private static readonly string[] XY = { "x", "y" };

		public Vector2LookupProcessor(ILookupSerializationConfiguration configuration)
		: base(configuration)
		{ }

		public override string[] Keys => XY;

		protected override IDictionary Serialize(Vector2 value, in SerializationContext context)
		{
			IDictionary result = Configuration.CreateLookupInstance(2);
			SetEntry(result, Serializer.Serialize(XY[0], context), Serializer.Serialize(value.x, context), context);
			SetEntry(result, Serializer.Serialize(XY[1], context), Serializer.Serialize(value.y, context), context);
			return result;
		}

		protected override Vector2 Deserialize(IDictionary lookupData)
		{
			return new Vector2(
				SerializationUtilities.ConvertToPrimitive<float>(lookupData[XY[0]]),
				SerializationUtilities.ConvertToPrimitive<float>(lookupData[XY[1]]));
		}
	}

	public class Vector2Processor : UnityPrimitiveSwitchProcessor<Vector2SequenceProcessor, Vector2LookupProcessor, Vector2>
	{
		public Vector2Processor(ISequenceSerializationConfiguration sequenceConfiguration, ILookupSerializationConfiguration lookupConfiguration, PrimitiveProcessingMethod preferredProcessingMethod)
		: this(new Vector2SequenceProcessor(sequenceConfiguration), new Vector2LookupProcessor(lookupConfiguration), preferredProcessingMethod)
		{ }

		public Vector2Processor(Vector2SequenceProcessor sequenceProcessor, Vector2LookupProcessor lookupProcessor, PrimitiveProcessingMethod preferredProcessingMethod)
		: base(sequenceProcessor, lookupProcessor, preferredProcessingMethod)
		{ }
	}
}