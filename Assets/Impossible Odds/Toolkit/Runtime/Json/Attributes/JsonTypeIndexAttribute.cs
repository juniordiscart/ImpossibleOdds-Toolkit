using System;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.Json
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Struct, AllowMultiple = true)]
    [UnityEngine.Scripting.RequireAttributeUsages]
    public sealed class JsonTypeIndexAttribute : PreserveAttribute, ISequenceTypeResolutionParameter
    {
        /// <inheritdoc />
        public Type Target { get; }

        /// <inheritdoc />
        public object Value { get; set; }

        /// <inheritdoc />
        public int IndexOverride { get; set; } = -1;

        public JsonTypeIndexAttribute(Type target)
        {
            target.ThrowIfNull(nameof(target));
            Target = target;
        }
    }
}