using UnityEngine;

public abstract class SchematicBlock : MonoBehaviour
{
}

public sealed class Schematic : SchematicBlock
{
}

public sealed class StubBlock : SchematicBlock
{
    public bool IsShape;
}

namespace ZamertNext.Editor
{
    internal static class ZCatalogStore
    {
        public static ZCatalog Catalog => ZRegistry.Catalog;
    }
}

namespace UnityEditor
{
    internal static class AssetDatabase
    {
        public static string GetAssetPath(UnityEngine.Object asset) => asset == null ? string.Empty : asset.name;
    }
}
