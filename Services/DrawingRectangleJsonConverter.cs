using System.Drawing;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RFGAN.SampleMapper.Services;

public sealed class DrawingRectangleJsonConverter : JsonConverter<Rectangle>
{
    public override Rectangle Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
            throw new JsonException("Rectangle must be a JSON object.");

        int x = 0;
        int y = 0;
        int width = 0;
        int height = 0;

        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject)
                return new Rectangle(x, y, width, height);

            if (reader.TokenType != JsonTokenType.PropertyName)
                throw new JsonException("Unexpected token while reading Rectangle.");

            string? propertyName = reader.GetString();
            reader.Read();

            switch (propertyName)
            {
                case "X":
                case "x":
                    x = reader.GetInt32();
                    break;
                case "Y":
                case "y":
                    y = reader.GetInt32();
                    break;
                case "Width":
                case "width":
                    width = reader.GetInt32();
                    break;
                case "Height":
                case "height":
                    height = reader.GetInt32();
                    break;
                default:
                    reader.Skip();
                    break;
            }
        }

        throw new JsonException("Incomplete Rectangle JSON object.");
    }

    public override void Write(Utf8JsonWriter writer, Rectangle value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteNumber("X", value.X);
        writer.WriteNumber("Y", value.Y);
        writer.WriteNumber("Width", value.Width);
        writer.WriteNumber("Height", value.Height);
        writer.WriteEndObject();
    }
}
