using System;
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
				Convert.ToSingle(sequenceData[0]),
				Convert.ToSingle(sequenceData[1]),
				Convert.ToSingle(sequenceData[2]));
		}

		protected override IList Serialize(Vector3 value, in SerializationContext context)
		{
			IList result = Configuration.CreateSequenceInstance(Size);
			result.Add(Serializer.Serialize(value.x, context));
			result.Add(Serializer.Serialize(value.y, context));
			result.Add(Serializer.Serialize(value.z, context));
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
			result.Add(Serializer.Serialize(XYZ[0], context), Serializer.Serialize(value.x, context));
			result.Add(Serializer.Serialize(XYZ[1], context), Serializer.Serialize(value.y, context));
			result.Add(Serializer.Serialize(XYZ[2], context), Serializer.Serialize(value.z, context));
			return result;
		}

		protected override Vector3 Deserialize(IDictionary lookupData)
		{
			return new Vector3(
				Convert.ToSingle(lookupData[XYZ[0]]),
				Convert.ToSingle(lookupData[XYZ[1]]),
				Convert.ToSingle(lookupData[XYZ[2]]));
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