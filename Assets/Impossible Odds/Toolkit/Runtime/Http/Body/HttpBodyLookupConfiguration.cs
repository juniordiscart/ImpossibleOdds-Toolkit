using System.Collections.Generic;
using ImpossibleOdds.Serialization;

namespace ImpossibleOdds.Http
{
    public class HttpBodyLookupConfiguration : LookupSerializationConfiguration<HttpBodyObjectAttribute, HttpBodyFieldAttribute>
    {
        public HttpBodyLookupConfiguration()
            // Values keep their own type, so that numbers, booleans, nested objects and lists are written as such in the JSON body.
            : base((i) => new Dictionary<string, object>(i))
        { }
    }
}