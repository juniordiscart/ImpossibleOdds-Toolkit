using System;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.Photon.WebRpc
{
    [AttributeUsage(AttributeTargets.Method)]
    [UnityEngine.Scripting.RequireAttributeUsages]
    public sealed class OnWebRpcUrlDeserializingAttribute : PreserveAttribute
    { }
}