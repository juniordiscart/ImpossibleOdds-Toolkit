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
				SerializationUtilities.ConvertToPrimitive<float>(sequenceData[0]),
				SerializationUtilities.ConvertToPrimitive<float>(sequenceData[1]),
				SerializationUtilities.ConvertToPrimitive<float>(sequenceData[2]),
				SerializationUtilities.ConvertToPrimitive<float>(sequenceData[3]));
		}

		protected override IList Serialize(Quaternion value, in SerializationContext context)
		{
			IList result = Configuration.CreateSequenceInstance(Size);
			SetElement(result, 0, Serializer.Serialize(value.x, context), context);
			SetElement(result, 1, Serializer.Serialize(value.y, context), context);
			SetElement(result, 2, Serializer.Serialize(value.z, context), context);
			SetElement(result, 3, Serializer.Serialize(value.w, context), context);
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
			SetEntry(result, Serializer.Serialize(XYZW[0], context), Serializer.Serialize(value.x, context), context);
			SetEntry(result, Serializer.Serialize(XYZW[1], context), Serializer.Serialize(value.y, context), context);
			SetEntry(result, Serializer.Serialize(XYZW[2], context), Serializer.Serialize(value.z, context), context);
			SetEntry(result, Serializer.Serialize(XYZW[3], context), Serializer.Serialize(value.w, context), context);
			return result;
		}

		protected override Quaternion Deserialize(IDictionary lookupData)
		{
			return new Quaternion(
				SerializationUtilities.ConvertToPrimitive<float>(lookupData[XYZW[0]]),
				SerializationUtilities.ConvertToPrimitive<float>(lookupData[XYZW[1]]),
				SerializationUtilities.ConvertToPrimitive<float>(lookupData[XYZW[2]]),
				SerializationUtilities.ConvertToPrimitive<float>(lookupData[XYZW[3]]));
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