using System.Collections;
using UnityEngine;

namespace ImpossibleOdds.Serialization.Processors
{
	public class Vector3IntSequenceProcessor : UnityPrimitiveSequenceProcessor<Vector3Int>
	{
		public Vector3IntSequenceProcessor(ISequenceSerializationConfiguration configuration)
		: base(configuration)
		{ }

		public override int Size => 3;

		protected override Vector3Int Deserialize(IList sequenceData)
		{
			return new Vector3Int(
				SerializationUtilities.ConvertToPrimitive<int>(sequenceData[0]),
				SerializationUtilities.ConvertToPrimitive<int>(sequenceData[1]),
				SerializationUtilities.ConvertToPrimitive<int>(sequenceData[2]));
		}

		protected override IList Serialize(Vector3Int value, in SerializationContext context)
		{
			IList result = Configuration.CreateSequenceInstance(Size);
			SetElement(result, 0, Serializer.Serialize(value.x, context), context);
			SetElement(result, 1, Serializer.Serialize(value.y, context), context);
			SetElement(result, 2, Serializer.Serialize(value.z, context), context);
			return result;
		}
	}

	public class Vector3IntLookupProcessor : UnityPrimitiveLookupProcessor<Vector3Int>
	{
		private static readonly string[] XYZ = { "x", "y", "z" };

		public Vector3IntLookupProcessor(ILookupSerializationConfiguration configuration)
		: base(configuration)
		{ }

		public override string[] Keys => XYZ;

		protected override Vector3Int Deserialize(IDictionary lookupData)
		{
			return new Vector3Int(
				SerializationUtilities.ConvertToPrimitive<int>(lookupData[XYZ[0]]),
				SerializationUtilities.ConvertToPrimitive<int>(lookupData[XYZ[1]]),
				SerializationUtilities.ConvertToPrimitive<int>(lookupData[XYZ[2]]));
		}

		protected override IDictionary Serialize(Vector3Int value, in SerializationContext context)
		{
			IDictionary result = Configuration.CreateLookupInstance(3);
			SetEntry(result, Serializer.Serialize(XYZ[0], context), Serializer.Serialize(value.x, context), context);
			SetEntry(result, Serializer.Serialize(XYZ[1], context), Serializer.Serialize(value.y, context), context);
			SetEntry(result, Serializer.Serialize(XYZ[2], context), Serializer.Serialize(value.z, context), context);
			return result;
		}
	}

	public class Vector3IntProcessor : UnityPrimitiveSwitchProcessor<Vector3IntSequenceProcessor, Vector3IntLookupProcessor, Vector3Int>
	{
		public Vector3IntProcessor(ISequenceSerializationConfiguration sequenceConfiguration, ILookupSerializationConfiguration lookupConfiguration, PrimitiveProcessingMethod preferredProcessingMethod)
		: this(new Vector3IntSequenceProcessor(sequenceConfiguration), new Vector3IntLookupProcessor(lookupConfiguration), preferredProcessingMethod)
		{ }

		public Vector3IntProcessor(Vector3IntSequenceProcessor sequenceProcessor, Vector3IntLookupProcessor lookupProcessor, PrimitiveProcessingMethod preferredProcessingMethod)
		: base(sequenceProcessor, lookupProcessor, preferredProcessingMethod)
		{ }
	}
}