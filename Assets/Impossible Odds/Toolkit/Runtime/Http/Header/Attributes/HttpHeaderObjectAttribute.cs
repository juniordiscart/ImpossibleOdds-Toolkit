using System;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.Http
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
    [UnityEngine.Scripting.RequireAttributeUsages]
    public sealed class HttpHeaderObjectAttribute : PreserveAttribute, ILookupTypeObject
    { }
}