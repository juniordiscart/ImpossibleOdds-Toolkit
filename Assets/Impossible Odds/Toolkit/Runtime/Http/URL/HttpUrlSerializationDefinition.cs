using System;
using System.Collections.Generic;
using System.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;

namespace ImpossibleOdds.Http
{
	/// <summary>
	/// Serialization definition for parameters in the URL of HTTP requests.
	/// </summary>
	public class HttpUrlSerializationDefinition : ISerializationDefinition
	{
		private readonly ISerializationProcessor[] serializationProcessors;
		private readonly IDeserializationProcessor[] deserializationProcessors;

		/// <inheritdoc />
		public IReadOnlyList<ISerializationProcessor> SerializationProcessors => serializationProcessors;

		/// <inheritdoc />
		public IReadOnlyList<IDeserializationProcessor> DeserializationProcessors => deserializationProcessors;

		/// <inheritdoc />
		public HashSet<Type> SupportedTypes { get; }

		public HttpUrlSerializationDefinition()
		{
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

			ILookupSerializationConfiguration lookupConfiguration = new HttpUrlLookupConfiguration();

			List<IProcessor> processors = new List<IProcessor>()
			{
				new NullValueProcessor(),
				new ExactMatchProcessor(),
				new EnumProcessor()
				{
					AliasFeature = new EnumAliasFeature<HttpEnumStringAttribute, HttpEnumAliasAttribute>()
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
					CallbackFeature = new CallBackFeature<OnHttpUrlSerializingAttribute, OnHttpUrlSerializedAttribute, OnHttpUrlDeserializingAttribute, OnHttpUrlDeserializedAttribute>(),
					RequiredValueFeature = new RequiredValueFeature<HttpUrlRequiredAttribute>()
				}
			};

			serializationProcessors = processors.Where(p => p is ISerializationProcessor).Cast<ISerializationProcessor>().ToArray();
			deserializationProcessors = processors.Where(p => p is IDeserializationProcessor).Cast<IDeserializationProcessor>().ToArray();
		}
	}
}