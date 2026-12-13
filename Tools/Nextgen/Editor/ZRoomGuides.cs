using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ZamertNext.Editor
{
    internal static class ZRoomGuides
    {
        private const string Folder = "Assets/ZAMERT Guides";
        private const float Apart = 300f;

        [MenuItem("ZAMERT Nextgen/Add a room guide...", priority = 30)]
        private static void Choose()
        {
            string source = Path.Combine(ZStudioSettings.ServerConfigs, "ZAMERT", "Guides");
            if (!Directory.Exists(source) || Directory.GetFiles(source, "*.obj").Length == 0)
            {
                EditorUtility.DisplayDialog("ZAMERT", ZText.Pick(
                    "Your server has no room guides yet.\n\nStart the server and type in its console:  zamert guide all\n\nThen choose this again. The server folder is set in ZAMERT Nextgen > Settings.",
                    "Sunucunda henüz oda rehberi yok.\n\nSunucuyu başlat ve konsoluna yaz:  zamert guide all\n\nSonra bunu tekrar seç. Sunucu klasörü ZAMERT Nextgen > Settings'ten ayarlanır."), "OK");
                return;
            }

            string file = EditorUtility.OpenFilePanel(ZText.Pick("Choose a room", "Bir oda seç"), source, "obj");
            if (!string.IsNullOrEmpty(file))
                Add(file, Path.GetFileNameWithoutExtension(file));
        }

        private static void Add(string file, string room)
        {
            Directory.CreateDirectory(Folder);
            string asset = Folder + "/" + room + ".obj";
            File.Copy(file, asset, true);
            AssetDatabase.ImportAsset(asset);
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(asset);
            if (model == null)
            {
                EditorUtility.DisplayDialog("ZAMERT", ZText.Pick("Unity could not read this guide: ", "Unity bu rehberi okuyamadı: ") + asset, "OK");
                return;
            }

            int others = Object.FindObjectsOfType<ZamertRoomGuide>().Length;
            GameObject made = (GameObject)PrefabUtility.InstantiatePrefab(model);
            Undo.RegisterCreatedObjectUndo(made, "ZAMERT guide");
            made.name = "Guide " + room;
            made.transform.position = new Vector3(others * Apart, 0f, 0f);
            Undo.AddComponent<ZamertRoomGuide>(made).Room = room;
            Selection.activeGameObject = made;
            SceneView.FrameLastActiveSceneView();
            EditorSceneManager.MarkSceneDirty(made.scene);
        }
    }
}
