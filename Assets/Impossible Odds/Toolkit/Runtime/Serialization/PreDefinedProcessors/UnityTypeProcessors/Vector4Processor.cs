using System;
using System.Collections;
using UnityEngine;

namespace ImpossibleOdds.Serialization.Processors
{
    public class Vector4SequenceProcessor : UnityPrimitiveSequenceProcessor<Vector4>
    {
        public Vector4SequenceProcessor(ISequenceSerializationConfiguration configuration)
            : base(configuration)
        { }

        public override int Size => 4;

        protected override Vector4 Deserialize(IList sequenceData)
        {
            return new Vector4(
                Convert.ToSingle(sequenceData[0]),
                Convert.ToSingle(sequenceData[1]),
                Convert.ToSingle(sequenceData[2]),
                Convert.ToSingle(sequenceData[3]));
        }

        protected override IList Serialize(Vector4 value, in SerializationContext context)
        {
            IList result = Configuration.CreateSequenceInstance(Size);
            result.Add(Serializer.Serialize(value.x, context));
            result.Add(Serializer.Serialize(value.y, context));
            result.Add(Serializer.Serialize(value.z, context));
            result.Add(Serializer.Serialize(value.w, context));
            return result;
        }
    }

    public class Vector4LookupProcessor : UnityPrimitiveLookupProcessor<Vector4>
    {
        private static readonly string[] XYZW = { "x", "y", "z", "w" };

        public Vector4LookupProcessor(ILookupSerializationConfiguration configuration)
            : base(configuration)
        { }

        public override string[] Keys => XYZW;

        protected override IDictionary Serialize(Vector4 value, in SerializationContext context)
        {
            IDictionary result = Configuration.CreateLookupInstance(4);
            result.Add(Serializer.Serialize(XYZW[0], context), Serializer.Serialize(value.x, context));
            result.Add(Serializer.Serialize(XYZW[1], context), Serializer.Serialize(value.y, context));
            result.Add(Serializer.Serialize(XYZW[2], context), Serializer.Serialize(value.z, context));
            result.Add(Serializer.Serialize(XYZW[3], context), Serializer.Serialize(value.w, context));
            return result;
        }

        protected override Vector4 Deserialize(IDictionary lookupData)
        {
            return new Vector4(
                Convert.ToSingle(lookupData[XYZW[0]]),
                Convert.ToSingle(lookupData[XYZW[1]]),
                Convert.ToSingle(lookupData[XYZW[2]]),
                Convert.ToSingle(lookupData[XYZW[3]]));
        }
    }

    public class Vector4Processor : UnityPrimitiveSwitchProcessor<Vector4SequenceProcessor, Vector4LookupProcessor, Vector4>
    {
        public Vector4Processor(ISequenceSerializationConfiguration sequenceConfiguration, ILookupSerializationConfiguration lookupConfiguration, PrimitiveProcessingMethod preferredProcessingMethod)
            : this(new Vector4SequenceProcessor(sequenceConfiguration), new Vector4LookupProcessor(lookupConfiguration), preferredProcessingMethod)
        { }

        public Vector4Processor(Vector4SequenceProcessor sequenceProcessor, Vector4LookupProcessor lookupProcessor, PrimitiveProcessingMethod preferredProcessingMethod)
            : base(sequenceProcessor, lookupProcessor, preferredProcessingMethod)
        { }
    }
}