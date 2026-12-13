namespace ZAMERT
{
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public enum TextureMode
{
    Replace,
    Fill
}

[Flags]
public enum TextureFace
{
    None = 0,
    Top = 1,
    Bottom = 2,
    Left = 4,
    Right = 8,
    Front = 16,
    Back = 32,
    All = Top | Bottom | Left | Right | Front | Back
}

public class CustomTexture : FakeMono
{
    public new CTDTO data = new CTDTO();
    public new FCTDTO ScriptValueData = new FCTDTO();
    public override DTO _data { get => data; }
    public override DTO _ScriptValueData { get => ScriptValueData; }
}

[Serializable]
public class CTDTO : DTO
{
    public override void OnValidate()
    {
        if (MaxDuplicates <= 0) MaxDuplicates = 256;
        if (ZFightOffset < 0f) ZFightOffset = 0.005f;
    }

    [Tooltip("Name of the schematic used as the texture.")]
    public string SchematicName;

    public TextureMode Mode = TextureMode.Fill;

    [Tooltip("Stretch along X: on, the schematic is made longer; off, copies of it are tiled.")]
    public bool StretchX;

    [Tooltip("Stretch along Y: on, the schematic is made longer; off, copies of it are tiled.")]
    public bool StretchY;

    [Header("Fill Mode")]
    [Tooltip("Which faces are covered (used by Fill mode).")]
    public TextureFace Faces = TextureFace.All;

    [Header("Advanced")]
    [Tooltip("Distance from the surface, so that the two do not flicker (z-fighting).")]
    public float ZFightOffset = 0.005f;

    [Tooltip("When more copies than this would be needed, none are made and it is logged.")]
    public int MaxDuplicates = 256;

    [Tooltip("World size of the schematic (X, Y, Z), when measuring it fails or you want to set it yourself. 0 lets the server measure it.")]
    public SVector3 ManualSize = new SVector3();

    [Tooltip("Turn on if the visible side of the schematic faces inwards (turns it by 180°).")]
    public bool FlipNormal = false;

    [Tooltip("For a schematic whose pivot is not in its middle: spawn position minus the middle of its bounds. 0 lets the server work it out.")]
    public SVector3 PivotOffset = new SVector3();
}

[Serializable]
public class FCTDTO : DTO
{
    public override void OnValidate()
    {
        StretchX.OnValidate();
        StretchY.OnValidate();
        ZFightOffset.OnValidate();
        MaxDuplicates.OnValidate();
        ManualSize.OnValidate();
        FlipNormal.OnValidate();
        PivotOffset.OnValidate();
    }

    public string SchematicName;
    public TextureMode Mode = TextureMode.Fill;
    public ScriptValue StretchX;
    public ScriptValue StretchY;
    public TextureFace Faces = TextureFace.All;
    public ScriptValue ZFightOffset;
    public ScriptValue MaxDuplicates;
    public ScriptValue ManualSize;
    public ScriptValue FlipNormal;
    public ScriptValue PivotOffset;
}

#if UNITY_EDITOR
public class CustomTextureCompiler
{
    [MenuItem("SchematicManager/Compile Custom Textures", priority = -11)]
    public static void OnCompile()
    {
        foreach (Schematic schematic in GameObject.FindObjectsOfType<Schematic>())
            Compile(schematic);
    }

    public static void Compile(Schematic schematic)
    {
        string dir = AmertCompile.GetSchematicDirectory(schematic);
        if (dir == null)
            return;

        CustomTexture[] textures = AmertCompile.Collect<CustomTexture>(schematic);
        foreach (CustomTexture texture in textures)
            AmertCompile.RefreshMeta(texture);

        AmertCompile.WritePlain(dir, schematic, "CustomTextures", textures.Where(x => !x.UseScriptValue).Select(x => x.data).ToList());
        AmertCompile.WriteTyped(dir, schematic, "FCustomTextures", textures.Where(x => x.UseScriptValue).Select(x => x.ScriptValueData).ToList());
        Debug.Log("Compiled Custom Textures (" + textures.Length + ") for " + schematic.gameObject.name);
    }
}

[CustomEditor(typeof(CustomTexture))]
public class CustomTextureEditor : Editor
{
    private void OnSceneGUI()
    {
        CustomTexture tex = (CustomTexture)target;
        if (tex == null) return;

        TextureFace faces = tex.UseScriptValue ? tex.ScriptValueData.Faces : tex.data.Faces;
        TextureMode mode = tex.UseScriptValue ? tex.ScriptValueData.Mode : tex.data.Mode;
        if (mode != TextureMode.Fill || faces == TextureFace.None) return;

        Transform t = tex.transform;
        Vector3 center = t.position;
        Vector3 ex = t.right * t.lossyScale.x * 0.5f;
        Vector3 ey = t.up * t.lossyScale.y * 0.5f;
        Vector3 ez = t.forward * t.lossyScale.z * 0.5f;

        DrawFace(faces, TextureFace.Top, center + ey, ex, ez, new Color(1f, 0.55f, 0f, 0.25f));
        DrawFace(faces, TextureFace.Bottom, center - ey, ex, ez, new Color(1f, 0.55f, 0f, 0.25f));
        DrawFace(faces, TextureFace.Right, center + ex, ez, ey, new Color(1f, 0.55f, 0f, 0.25f));
        DrawFace(faces, TextureFace.Left, center - ex, ez, ey, new Color(1f, 0.55f, 0f, 0.25f));
        DrawFace(faces, TextureFace.Front, center + ez, ex, ey, new Color(1f, 0.55f, 0f, 0.25f));
        DrawFace(faces, TextureFace.Back, center - ez, ex, ey, new Color(1f, 0.55f, 0f, 0.25f));
    }

    private static void DrawFace(TextureFace mask, TextureFace face, Vector3 center, Vector3 u, Vector3 v, Color fill)
    {
        if ((mask & face) == 0) return;
        Vector3[] verts =
        {
            center - u - v,
            center + u - v,
            center + u + v,
            center - u + v,
        };
        Handles.DrawSolidRectangleWithOutline(verts, fill, new Color(1f, 0.45f, 0f, 1f));
    }
}
#endif
}
