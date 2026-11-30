using System;
using Newtonsoft.Json;

namespace GameLovers.GameData
{
	/// <summary>
	/// JSON converter for <see cref="floatP"/> that serializes the exact IEEE binary32 <c>uint</c> bit pattern,
	/// preserving cross-platform determinism including negative zero, subnormals, and NaN.
	/// </summary>
	public class FloatPJsonConverter : JsonConverter<floatP>
	{
		/// <summary>
		/// Reads a <see cref="floatP"/> from a raw <c>uint</c> JSON integer, a <c>{"_raw": ...}</c> object,
		/// or a JSON floating-point number.
		/// </summary>
		/// <param name="reader">JSON reader providing the input token.</param>
		/// <param name="objectType">Target type being deserialized.</param>
		/// <param name="existingValue">Existing value before deserialization.</param>
		/// <param name="hasExistingValue">Whether an existing value was supplied.</param>
		/// <param name="serializer">Active serializer instance.</param>
		/// <returns>The deserialized <see cref="floatP"/> value.</returns>
		public override floatP ReadJson(JsonReader reader, Type objectType, floatP existingValue, bool hasExistingValue, JsonSerializer serializer)
		{
			if (reader.TokenType == JsonToken.Integer)
			{
				return floatP.FromRaw(Convert.ToUInt32(reader.Value));
			}

			if (reader.TokenType == JsonToken.Float)
			{
				return (floatP)Convert.ToSingle(reader.Value);
			}

			if (reader.TokenType == JsonToken.StartObject)
			{
				uint raw = 0;

				while (reader.Read() && reader.TokenType != JsonToken.EndObject)
				{
					if (reader.TokenType == JsonToken.PropertyName)
					{
						var name = reader.Value?.ToString();

						reader.Read();

						if (string.Equals(name, "_raw", StringComparison.OrdinalIgnoreCase) && reader.Value != null)
						{
							raw = Convert.ToUInt32(reader.Value);
						}
					}
				}

				return floatP.FromRaw(raw);
			}

			if (reader.TokenType == JsonToken.Null)
			{
				return floatP.Zero;
			}

			throw new JsonSerializationException($"Unexpected token {reader.TokenType} when parsing floatP");
		}

		/// <summary>
		/// Writes <paramref name="value"/> as its bit-exact <see cref="floatP.RawValue"/> unsigned integer.
		/// </summary>
		/// <param name="writer">JSON writer receiving the output token.</param>
		/// <param name="value">Value to serialize.</param>
		/// <param name="serializer">Active serializer instance.</param>
		public override void WriteJson(JsonWriter writer, floatP value, JsonSerializer serializer)
		{
			writer.WriteValue(value.RawValue);
		}
	}
}
