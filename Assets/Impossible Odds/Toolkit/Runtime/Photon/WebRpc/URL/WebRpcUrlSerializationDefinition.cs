using System;
using System.Collections.Generic;
using System.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;

namespace ImpossibleOdds.Photon.WebRpc
{
	/// <summary>
	/// Serialization definition for parameters in the URL of WebRPC requests.
	/// </summary>
	public class WebRpcUrlSerializationDefinition : ISerializationDefinition
	{
		private readonly ISerializationProcessor[] serializationProcessors;
		private readonly IDeserializationProcessor[] deserializationProcessors;

		/// <inheritdoc />
		public IReadOnlyList<ISerializationProcessor> SerializationProcessors => serializationProcessors;

		/// <inheritdoc />
		public IReadOnlyList<IDeserializationProcessor> DeserializationProcessors => deserializationProcessors;

		/// <inheritdoc />
		public HashSet<Type> SupportedTypes { get; }

		public WebRpcUrlSerializationDefinition()
		{
			ILookupSerializationConfiguration lookupConfiguration = new WebRpcUrlLookupConfiguration();

			// Basic set of types
			SupportedTypes = new HashSet<Type>()
			{
				typeof(short),
				typeof(ushort),
				typeof(int),
				typeof(uint),
				typeof(long),
				typeof(ulong),
				typeof(float),
				typeof(double),
				typeof(bool),
				typeof(string)
			};

			List<IProcessor> processors = new List<IProcessor>()
			{
				new NullValueProcessor(),
				new ExactMatchProcessor(),
				new EnumProcessor()
				{
					AliasFeature = new EnumAliasFeature<WebRpcEnumStringAttribute, WebRpcEnumAliasAttribute>()
				},
				new PrimitiveTypeProcessor(),
				new DecimalProcessor(),
				new DateTimeProcessor(),
				new TimeSpanProcessor(),
				new VersionProcessor(),
				new GuidProcessor(),
				new IPAddressProcessor(),
				new IPEndPointProcessor(),
				new StringProcessor(),
				new LookupProcessor(lookupConfiguration),
				new CustomObjectLookupProcessor(lookupConfiguration, false)
				{
					CallbackFeature = new CallBackFeature<OnWebRpcUrlSerializingAttribute, OnWebRpcUrlSerializedAttribute, OnWebRpcUrlDeserializingAttribute, OnWebRpcUrlDeserializedAttribute>(),
					RequiredValueFeature = new RequiredValueFeature<WebRpcUrlRequiredAttribute>()
				}
			};

			serializationProcessors = processors.Where(p => p is ISerializationProcessor).Cast<ISerializationProcessor>().ToArray();
			deserializationProcessors = processors.Where(p => p is IDeserializationProcessor).Cast<IDeserializationProcessor>().ToArray();
		}
	}
}