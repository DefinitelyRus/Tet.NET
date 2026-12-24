using System.Text.Json;

namespace GeminiWorker.Core.Helpers;

/// <summary>
/// Shared helpers for building JSON schemas and reading tool arguments.
/// </summary>
public static class JsonSchemaHelper
{
    #region Schema Builders

    /// <summary>
    /// Parses a raw JSON schema string into a cloned <see cref="JsonElement"/>.
    /// </summary>
    /// <param name="json">Valid JSON schema text.</param>
    /// <returns>Detached root <see cref="JsonElement"/>.</returns>
    public static JsonElement ParseSchema(string json)
    {
        using JsonDocument doc = JsonDocument.Parse(json);
        return doc.RootElement.Clone();
    }

    /// <summary>
    /// Builds an object schema from property definitions and required names.
    /// </summary>
    /// <param name="properties">Map of property name to JSON schema.</param>
    /// <param name="required">Required property names.</param>
    /// <returns>Detached object schema element.</returns>
    public static JsonElement BuildObjectSchema(
        IReadOnlyDictionary<string, object> properties,
        IReadOnlyList<string>? required = null
    )
    {
        Dictionary<string, object> schema = new()
        {
            ["type"] = "object",
            ["properties"] = properties
        };

        if (required is not null && required.Count > 0)
        {
            schema["required"] = required;
        }

        string json = JsonSerializer.Serialize(schema);
        return ParseSchema(json);
    }

    /// <summary>
    /// Creates a string property descriptor for a JSON schema.
    /// </summary>
    /// <param name="description">Human-readable property description.</param>
    /// <param name="enumValues">Optional allowed string values.</param>
    /// <returns>Serializable property dictionary.</returns>
    public static Dictionary<string, object> StringProp(
        string description,
        IReadOnlyList<string>? enumValues = null
    )
    {
        Dictionary<string, object> prop = new()
        {
            ["type"] = "string",
            ["description"] = description
        };

        if (enumValues is not null && enumValues.Count > 0)
        {
            prop["enum"] = enumValues;
        }

        return prop;
    }

    /// <summary>
    /// Creates an integer property descriptor for a JSON schema.
    /// </summary>
    /// <param name="description">Human-readable property description.</param>
    /// <returns>Serializable property dictionary.</returns>
    public static Dictionary<string, object> IntProp(string description)
    {
        Dictionary<string, object> prop = new()
        {
            ["type"] = "integer",
            ["description"] = description
        };
        return prop;
    }

    /// <summary>
    /// Creates a boolean property descriptor for a JSON schema.
    /// </summary>
    /// <param name="description">Human-readable property description.</param>
    /// <returns>Serializable property dictionary.</returns>
    public static Dictionary<string, object> BoolProp(string description)
    {
        Dictionary<string, object> prop = new()
        {
            ["type"] = "boolean",
            ["description"] = description
        };
        return prop;
    }

    #endregion

    #region Argument Readers

    /// <summary>
    /// Reads an optional string property from a JSON object element.
    /// </summary>
    /// <param name="args">Arguments JSON element.</param>
    /// <param name="name">Property name to read.</param>
    /// <returns>The string value, or null when missing or not a string.</returns>
    public static string? GetString(JsonElement args, string name)
    {
        if (args.ValueKind != JsonValueKind.Object) return null;
        if (!args.TryGetProperty(name, out JsonElement value)) return null;
        return value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    /// <summary>
    /// Reads a required string property or returns a fallback value.
    /// </summary>
    /// <param name="args">Arguments JSON element.</param>
    /// <param name="name">Property name to read.</param>
    /// <param name="defaultValue">Fallback string value.</param>
    /// <returns>The resolved string value.</returns>
    public static string GetString(
        JsonElement args,
        string name,
        string defaultValue
    )
    {
        string? value = GetString(args, name);
        return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
    }

    /// <summary>
    /// Reads an integer property or returns a fallback value.
    /// </summary>
    /// <param name="args">Arguments JSON element.</param>
    /// <param name="name">Property name to read.</param>
    /// <param name="defaultValue">Fallback integer value.</param>
    /// <returns>The resolved integer value.</returns>
    public static int GetInt(
        JsonElement args,
        string name,
        int defaultValue
    )
    {
        if (args.ValueKind != JsonValueKind.Object) return defaultValue;
        if (!args.TryGetProperty(name, out JsonElement value))
        {
            return defaultValue;
        }

        return value.ValueKind == JsonValueKind.Number &&
            value.TryGetInt32(out int parsed)
            ? parsed
            : defaultValue;
    }

    /// <summary>
    /// Reads a boolean property or returns a fallback value.
    /// </summary>
    /// <param name="args">Arguments JSON element.</param>
    /// <param name="name">Property name to read.</param>
    /// <param name="defaultValue">Fallback boolean value.</param>
    /// <returns>The resolved boolean value.</returns>
    public static bool GetBool(
        JsonElement args,
        string name,
        bool defaultValue
    )
    {
        if (args.ValueKind != JsonValueKind.Object) return defaultValue;
        if (!args.TryGetProperty(name, out JsonElement value))
        {
            return defaultValue;
        }

        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => defaultValue
        };
    }

    #endregion
}
