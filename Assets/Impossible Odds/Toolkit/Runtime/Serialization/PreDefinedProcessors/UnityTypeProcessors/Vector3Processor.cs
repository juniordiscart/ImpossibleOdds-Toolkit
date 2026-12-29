using System.Collections;
using UnityEngine;

namespace ImpossibleOdds.Serialization.Processors
{

	public class Vector3SequenceProcessor : UnityPrimitiveSequenceProcessor<Vector3>
	{
		public Vector3SequenceProcessor(ISequenceSerializationConfiguration configuration)
		: base(configuration)
		{ }

		public override int Size => 3;

		protected override Vector3 Deserialize(IList sequenceData)
		{
			return new Vector3(
				SerializationUtilities.ConvertToPrimitive<float>(sequenceData[0]),
				SerializationUtilities.ConvertToPrimitive<float>(sequenceData[1]),
				SerializationUtilities.ConvertToPrimitive<float>(sequenceData[2]));
		}

		protected override IList Serialize(Vector3 value, in SerializationContext context)
		{
			IList result = Configuration.CreateSequenceInstance(Size);
			SetElement(result, 0, Serializer.Serialize(value.x, context), context);
			SetElement(result, 1, Serializer.Serialize(value.y, context), context);
			SetElement(result, 2, Serializer.Serialize(value.z, context), context);
			return result;
		}
	}

	public class Vector3LookupProcessor : UnityPrimitiveLookupProcessor<Vector3>
	{
		private static readonly string[] XYZ = { "x", "y", "z" };

		public Vector3LookupProcessor(ILookupSerializationConfiguration configuration)
		: base(configuration)
		{ }

		public override string[] Keys => XYZ;

		protected override IDictionary Serialize(Vector3 value, in SerializationContext context)
		{
			IDictionary result = Configuration.CreateLookupInstance(3);
			SetEntry(result, Serializer.Serialize(XYZ[0], context), Serializer.Serialize(value.x, context), context);
			SetEntry(result, Serializer.Serialize(XYZ[1], context), Serializer.Serialize(value.y, context), context);
			SetEntry(result, Serializer.Serialize(XYZ[2], context), Serializer.Serialize(value.z, context), context);
			return result;
		}

		protected override Vector3 Deserialize(IDictionary lookupData)
		{
			return new Vector3(
				SerializationUtilities.ConvertToPrimitive<float>(lookupData[XYZ[0]]),
				SerializationUtilities.ConvertToPrimitive<float>(lookupData[XYZ[1]]),
				SerializationUtilities.ConvertToPrimitive<float>(lookupData[XYZ[2]]));
		}
	}

	public class Vector3Processor : UnityPrimitiveSwitchProcessor<Vector3SequenceProcessor, Vector3LookupProcessor, Vector3>
	{
		public Vector3Processor(ISequenceSerializationConfiguration sequenceConfiguration, ILookupSerializationConfiguration lookupConfiguration, PrimitiveProcessingMethod preferredProcessingMethod)
		: this(new Vector3SequenceProcessor(sequenceConfiguration), new Vector3LookupProcessor(lookupConfiguration), preferredProcessingMethod)
		{ }

		public Vector3Processor(Vector3SequenceProcessor sequenceProcessor, Vector3LookupProcessor lookupProcessor, PrimitiveProcessingMethod preferredProcessingMethod)
		: base(sequenceProcessor, lookupProcessor, preferredProcessingMethod)
		{ }
	}
}