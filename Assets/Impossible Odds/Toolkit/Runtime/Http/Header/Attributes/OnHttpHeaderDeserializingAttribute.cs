using System;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.Http
{
    [AttributeUsage(AttributeTargets.Method)]
    [UnityEngine.Scripting.RequireAttributeUsages]
    public sealed class OnHttpHeaderDeserializingAttribute : PreserveAttribute
    { }
}