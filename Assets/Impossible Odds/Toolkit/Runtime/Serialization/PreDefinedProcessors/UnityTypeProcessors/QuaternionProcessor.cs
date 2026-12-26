using System;
using System.Collections;
using UnityEngine;

namespace ImpossibleOdds.Serialization.Processors
{
	public class QuaternionSequenceProcessor : UnityPrimitiveSequenceProcessor<Quaternion>
	{
		public QuaternionSequenceProcessor(ISequenceSerializationConfiguration configuration)
		: base(configuration)
		{ }

		public override int Size => 4;

		protected override Quaternion Deserialize(IList sequenceData)
		{
			return new Quaternion(
				Convert.ToSingle(sequenceData[0]),
				Convert.ToSingle(sequenceData[1]),
				Convert.ToSingle(sequenceData[2]),
				Convert.ToSingle(sequenceData[3]));
		}

		protected override IList Serialize(Quaternion value, in SerializationContext context)
		{
			IList result = Configuration.CreateSequenceInstance(Size);
			result.Add(Serializer.Serialize(value.x, context));
			result.Add(Serializer.Serialize(value.y, context));
			result.Add(Serializer.Serialize(value.z, context));
			result.Add(Serializer.Serialize(value.w, context));
			return result;
		}
	}

	public class QuaternionLookupProcessor : UnityPrimitiveLookupProcessor<Quaternion>
	{
		private static readonly string[] XYZW = { "x", "y", "z", "w" };

		public QuaternionLookupProcessor(ILookupSerializationConfiguration configuration)
		: base(configuration)
		{ }

		public override string[] Keys => XYZW;

		protected override IDictionary Serialize(Quaternion value, in SerializationContext context)
		{
			IDictionary result = Configuration.CreateLookupInstance(4);
			result.Add(Serializer.Serialize(XYZW[0], context), Serializer.Serialize(value.x, context));
			result.Add(Serializer.Serialize(XYZW[1], context), Serializer.Serialize(value.y, context));
			result.Add(Serializer.Serialize(XYZW[2], context), Serializer.Serialize(value.z, context));
			result.Add(Serializer.Serialize(XYZW[3], context), Serializer.Serialize(value.w, context));
			return result;
		}

		protected override Quaternion Deserialize(IDictionary lookupData)
		{
			return new Quaternion(
				Convert.ToSingle(lookupData[XYZW[0]]),
				Convert.ToSingle(lookupData[XYZW[1]]),
				Convert.ToSingle(lookupData[XYZW[2]]),
				Convert.ToSingle(lookupData[XYZW[3]]));
		}
	}

	public class QuaternionProcessor : UnityPrimitiveSwitchProcessor<QuaternionSequenceProcessor, QuaternionLookupProcessor, Quaternion>
	{
		public QuaternionProcessor(ISequenceSerializationConfiguration sequenceConfiguration, ILookupSerializationConfiguration lookupConfiguration, PrimitiveProcessingMethod preferredProcessingMethod)
		: this(new QuaternionSequenceProcessor(sequenceConfiguration), new QuaternionLookupProcessor(lookupConfiguration), preferredProcessingMethod)
		{ }

		public QuaternionProcessor(QuaternionSequenceProcessor sequenceProcessor, QuaternionLookupProcessor lookupProcessor, PrimitiveProcessingMethod preferredProcessingMethod)
		: base(sequenceProcessor, lookupProcessor, preferredProcessingMethod)
		{ }
	}
}