using System;

namespace ImpossibleOdds.Photon.WebRpc
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class OnWebRpcUrlDeserializingAttribute : Attribute
    { }
}