namespace ZAMERT
{
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

public class Vector3JsonConverter : JsonConverter
{
    public override bool CanConvert(Type objectType)
    {
        return objectType == typeof(Vector3);
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
    {
        Vector3 v = (Vector3)value;
        writer.WriteStartObject();
        writer.WritePropertyName("x");
        writer.WriteValue(v.x);
        writer.WritePropertyName("y");
        writer.WriteValue(v.y);
        writer.WritePropertyName("z");
        writer.WriteValue(v.z);
        writer.WriteEndObject();
    }

    public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
    {
        Vector3 v = Vector3.zero;
        if (reader.TokenType == JsonToken.Null)
            return v;

        while (reader.Read() && reader.TokenType == JsonToken.PropertyName)
        {
            string name = (string)reader.Value;
            float value = Convert.ToSingle(reader.ReadAsDouble() ?? 0d);
            if (name == "x") v.x = value;
            else if (name == "y") v.y = value;
            else if (name == "z") v.z = value;
        }
        return v;
    }
}

public class ColorJsonConverter : JsonConverter
{
    public override bool CanConvert(Type objectType)
    {
        return objectType == typeof(Color);
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
    {
        Color c = (Color)value;
        writer.WriteStartObject();
        writer.WritePropertyName("r");
        writer.WriteValue(c.r);
        writer.WritePropertyName("g");
        writer.WriteValue(c.g);
        writer.WritePropertyName("b");
        writer.WriteValue(c.b);
        writer.WritePropertyName("a");
        writer.WriteValue(c.a);
        writer.WriteEndObject();
    }

    public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
    {
        Color c = new Color(0f, 0f, 0f, 1f);
        if (reader.TokenType == JsonToken.Null)
            return c;

        while (reader.Read() && reader.TokenType == JsonToken.PropertyName)
        {
            string name = (string)reader.Value;
            float value = Convert.ToSingle(reader.ReadAsDouble() ?? 0d);
            if (name == "r") c.r = value;
            else if (name == "g") c.g = value;
            else if (name == "b") c.b = value;
            else if (name == "a") c.a = value;
        }
        return c;
    }
}

public class AmertSerializationBinder : ISerializationBinder
{
    private static Dictionary<string, Type> _types;
    private readonly DefaultSerializationBinder _default = new DefaultSerializationBinder();

    private static Dictionary<string, Type> GetTypes()
    {
        if (_types == null)
        {
            Type[] allTypes;
            try
            {
                allTypes = typeof(AmertSerializationBinder).Assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                allTypes = ex.Types;
            }

            _types = allTypes
                .Where(t => t != null && t.IsClass && !t.IsAbstract
                    && (typeof(Value).IsAssignableFrom(t) || typeof(Function).IsAssignableFrom(t)))
                .GroupBy(t => t.Name)
                .ToDictionary(g => g.Key, g => g.First());
        }
        return _types;
    }

    public void BindToName(Type serializedType, out string assemblyName, out string typeName)
    {
        if (typeof(Value).IsAssignableFrom(serializedType) || typeof(Function).IsAssignableFrom(serializedType))
        {
            assemblyName = AmertJson.RuntimeAssemblyName;
            typeName = serializedType.Name;
            return;
        }

        _default.BindToName(serializedType, out assemblyName, out typeName);
    }

    public Type BindToType(string assemblyName, string typeName)
    {
        string shortName = typeName != null && typeName.Contains(".")
            ? typeName.Substring(typeName.LastIndexOf('.') + 1)
            : typeName;

        Type type;
        if (shortName != null && GetTypes().TryGetValue(shortName, out type))
            return type;

        return _default.BindToType(assemblyName, typeName);
    }
}

public static class AmertJson
{
    public const string RuntimeAssemblyName = "AdvancedMERTools";
    public const string EditorAssemblyName = "Assembly-CSharp";

    public static JsonSerializerSettings Plain()
    {
        return new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            Converters = NewConverters(),
        };
    }

    public static JsonSerializerSettings Typed()
    {
        return new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            TypeNameHandling = TypeNameHandling.Auto,
            SerializationBinder = new AmertSerializationBinder(),
            Converters = NewConverters(),
        };
    }

    private static List<JsonConverter> NewConverters()
    {
        return new List<JsonConverter>
        {
            new Vector3JsonConverter(),
            new ColorJsonConverter(),
        };
    }

    public static string SerializePlain(object value)
    {
        return JsonConvert.SerializeObject(value, Formatting.Indented, Plain());
    }

    public static string SerializeTyped(object value)
    {
        return JsonConvert.SerializeObject(value, Formatting.Indented, Typed())
            .Replace(EditorAssemblyName, RuntimeAssemblyName);
    }

    public static List<T> DeserializeList<T>(string json)
    {
        List<T> result = JsonConvert.DeserializeObject<List<T>>(json, Typed());
        return result ?? new List<T>();
    }
}

#if UNITY_EDITOR
public static class AmertCompile
{
    public static string GetSchematicDirectory(Schematic schematic)
    {
        string parentDirectoryPath = ResolveExportRoot();

        if (!Directory.Exists(parentDirectoryPath))
        {
            Debug.LogError("AMERT: could not find the compiled-schematics directory: " + parentDirectoryPath);
            return null;
        }

        try
        {
            string schematicDirectoryPath = Path.Combine(parentDirectoryPath, schematic.gameObject.name);
            Directory.CreateDirectory(schematicDirectoryPath);
            return schematicDirectoryPath;
        }
        catch (Exception ex)
        {
            Debug.LogError("AMERT: could not create output directory for schematic '" + schematic.gameObject.name + "': " + ex.Message);
            return null;
        }
    }

    public static string GetExportRootDirectory()
    {
        string parentDirectoryPath = ResolveExportRoot();

        if (!Directory.Exists(parentDirectoryPath))
        {
            Debug.LogError("AMERT: could not find the compiled-schematics directory: " + parentDirectoryPath);
            return null;
        }
        return parentDirectoryPath;
    }

    private static string ResolveExportRoot()
    {
        string defaultPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
            "MapEditorReborn_CompiledSchematics");

        Config config = SchematicManager.Config;
        if (ReferenceEquals(config, null))
            return defaultPath;

        string exportPath;
        try
        {
            exportPath = config.ExportPath;
        }
        catch (Exception ex)
        {
            Debug.LogWarning("AMERT: could not read SchematicManager.Config.ExportPath, falling back to Desktop: " + ex.Message);
            return defaultPath;
        }

        return Directory.Exists(exportPath) ? exportPath : defaultPath;
    }

    public static void RefreshMeta(FakeMono mono)
    {
        if (mono == null)
            return;

        string objectId = PublicFunctions.FindPath(mono.transform);
        string objectNamePath = PublicFunctions.FindNamePath(mono.transform);

        StampMeta(mono._data, mono, objectId, objectNamePath);
        StampMeta(mono._ScriptValueData, mono, objectId, objectNamePath);

        DTO active = mono.UseScriptValue ? mono._ScriptValueData : mono._data;
        ValidateDto(active, mono);
    }

    private static void StampMeta(DTO dto, FakeMono mono, string objectId, string objectNamePath)
    {
        if (dto == null)
            return;

        dto.ObjectId = objectId;
        dto.ObjectNamePath = objectNamePath;
        dto.Code = mono.ScriptId != 0 ? mono.ScriptId : mono.GetInstanceID();
        dto.ScriptGroup = mono.ScriptGroup;
        dto.UseScriptValue = mono.UseScriptValue;
    }

    private static void ValidateDto(DTO dto, FakeMono mono)
    {
        if (dto == null)
            return;

        try
        {
            dto.OnValidate();
            PublicFunctions.ValidateCommonData(dto);
        }
        catch (Exception ex)
        {
            string path = PublicFunctions.FindNamePath(mono.transform);
            Debug.LogWarning("AMERT: validation failed on '" + (string.IsNullOrEmpty(path) ? mono.name : path)
                + "' (" + mono.GetType().Name + ", UseScriptValue=" + mono.UseScriptValue + "): " + ex.Message
                + "\nThis usually means a ScriptValue or module list field on that component was never set up "
                + "(open it in the inspector once and fill in the fields that mode needs), or "
                + "UseScriptValue is toggled on but the Script Value variant was never configured.");
        }
    }

    public static void WritePlain(string schematicDirectory, Schematic schematic, string suffix, object payload)
    {
        string path = Path.Combine(schematicDirectory, schematic.gameObject.name + "-" + suffix + ".json");
        try
        {
            File.WriteAllText(path, AmertJson.SerializePlain(payload));
        }
        catch (Exception ex)
        {
            Debug.LogError("AMERT: failed to write '" + path + "': " + ex.Message);
        }
    }

    public static void WriteTyped(string schematicDirectory, Schematic schematic, string suffix, object payload)
    {
        string path = Path.Combine(schematicDirectory, schematic.gameObject.name + "-" + suffix + ".json");
        try
        {
            File.WriteAllText(path, AmertJson.SerializeTyped(payload));
        }
        catch (Exception ex)
        {
            Debug.LogError("AMERT: failed to write '" + path + "': " + ex.Message);
        }
    }

    public static T[] Collect<T>(Schematic schematic) where T : Component
    {
        return schematic.transform.GetComponentsInChildren<T>(true)
            .Where(x => x != null)
            .ToArray();
    }
}
#endif
}
