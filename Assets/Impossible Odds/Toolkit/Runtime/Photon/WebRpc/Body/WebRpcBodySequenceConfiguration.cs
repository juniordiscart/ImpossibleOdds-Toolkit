using ImpossibleOdds.Serialization;

namespace ImpossibleOdds.Photon.WebRpc
{
    /// <summary>
    /// Default sequence serialization configuration for WebRPC body processing.
    /// </summary>
    public class WebRpcBodySequenceConfiguration : SequenceSerializationConfiguration<WebRpcArrayAttribute, WebRpcIndexAttribute>
    {
        public WebRpcBodySequenceConfiguration()
            // Photon can send object arrays, but not lists.
            : base((i) => new object[i])
        { }
    }

}