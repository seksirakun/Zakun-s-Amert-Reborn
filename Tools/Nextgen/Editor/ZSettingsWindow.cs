using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ZamertNext.Editor
{
    internal sealed class ZPrompt : EditorWindow
    {
        private const string Field = "text";
        private string _text = string.Empty;
        private Action<string> _done;
        private bool _focused;

        public static void Open(string title, string text, Action<string> done)
        {
            ZPrompt window = CreateInstance<ZPrompt>();
            window.titleContent = new GUIContent(title);
            window._text = text ?? string.Empty;
            window._done = done;
            Rect main = EditorGUIUtility.GetMainWindowPosition();
            window.minSize = window.maxSize = new Vector2(360f, 66f);
            window.position = new Rect(main.center.x - 180f, main.center.y - 60f, 360f, 66f);
            window.ShowUtility();
            window.Focus();
        }

        private void OnGUI()
        {
            if (_done == null)
            {
                Close();
                GUIUtility.ExitGUI();
            }

            Event current = Event.current;
            bool accept = current.type == EventType.KeyDown && (current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter);
            bool cancel = current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape;

            GUILayout.Space(6f);
            GUI.SetNextControlName(Field);
            _text = EditorGUILayout.TextField(_text);
            if (!_focused)
            {
                _focused = true;
                EditorGUI.FocusTextInControl(Field);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                cancel |= GUILayout.Button(ZText.Pick("Cancel", "Vazgeç"), GUILayout.Width(80f));
                accept |= GUILayout.Button(ZText.Pick("OK", "Tamam"), GUILayout.Width(80f));
            }

            if (!accept && !cancel)
                return;
            Close();
            if (accept)
                _done?.Invoke(_text.Trim());
            GUIUtility.ExitGUI();
        }
    }

    internal sealed class ZSettingsWindow : EditorWindow
    {
        private string _message;

        [MenuItem("ZAMERT Nextgen/Settings", priority = 41)]
        public static void Open()
        {
            ZSettingsWindow window = GetWindow<ZSettingsWindow>(true, "ZAMERT Nextgen");
            window.minSize = new Vector2(460f, 360f);
            window.Show();
        }

        private void OnGUI()
        {
            ZStyles.Prepare();
            using (new EditorGUILayout.VerticalScope(new GUIStyle { padding = new RectOffset(12, 12, 8, 8) }))
            {
                GUILayout.Label(ZText.Pick("LANGUAGE", "DİL"), ZStyles.Section);
                ZLanguage language = (ZLanguage)GUILayout.Toolbar((int)ZStudioSettings.Language, ZStudioSettings.LanguageNames);
                if (language != ZStudioSettings.Language)
                {
                    ZStudioSettings.Language = language;
                    ZChecker.Touch();
                }

                GUILayout.Label(ZText.Pick("SERVER", "SUNUCU"), ZStyles.Section);
                Server();

                GUILayout.Label(ZText.Pick("BLOCKS", "BLOKLAR"), ZStyles.Section);
                ZCatalog catalog = ZCatalogStore.Catalog;
                GUILayout.Label(catalog.Actions.Count + ZText.Pick(" blocks, ", " blok, ") + catalog.Events.Count + ZText.Pick(" events, ", " olay, ") + catalog.Functions.Count + ZText.Pick(" functions", " fonksiyon")
                    + "  ·  ZAMERT " + catalog.ZamertVersion + "  ·  SCP:SL " + catalog.GameVersion, ZStyles.SmallWrap);
                GUILayout.Label(ZText.Pick("After a game or ZAMERT update, or when another plugin adds blocks, start your server once and press this.",
                    "Oyun ya da ZAMERT güncellenince, veya başka bir plugin blok ekleyince sunucunu bir kez başlat ve buna bas."), ZStyles.SmallWrap);
                if (GUILayout.Button(ZText.Pick("Update blocks from my server", "Blokları sunucumdan güncelle"), GUILayout.Width(240f)))
                    ZCatalogStore.ImportFromServer(out _message);

                bool advanced = EditorGUILayout.ToggleLeft(ZText.Pick("Also show rarely needed blocks and events", "Nadir gereken blok ve olayları da göster"), ZStudioSettings.ShowAdvanced);
                if (advanced != ZStudioSettings.ShowAdvanced)
                    ZStudioSettings.ShowAdvanced = advanced;

                if (!string.IsNullOrEmpty(_message))
                    EditorGUILayout.HelpBox(_message, MessageType.Info);
            }
        }

        private static void Server()
        {
            string path = ZStudioSettings.ServerConfigs;
            using (new EditorGUILayout.HorizontalScope())
            {
                string typed = EditorGUILayout.DelayedTextField(path);
                if (typed != path)
                    ZStudioSettings.ServerConfigs = typed;
                if (GUILayout.Button("…", GUILayout.Width(26f)))
                {
                    string chosen = EditorUtility.OpenFolderPanel(ZText.Pick("LabAPI/configs folder of your server", "Sunucunun LabAPI/configs klasörü"), Directory.Exists(path) ? path : string.Empty, string.Empty);
                    if (!string.IsNullOrEmpty(chosen))
                        ZStudioSettings.ServerConfigs = ConfigsIn(chosen);
                    GUIUtility.ExitGUI();
                }
            }

            path = ZStudioSettings.ServerConfigs;
            if (!Directory.Exists(path))
            {
                GUILayout.Label(ZText.Pick("This folder does not exist. Choose the LabAPI/configs folder of your server. If the server is on another computer, use the files from the export folder.",
                    "Bu klasör yok. Sunucunun LabAPI/configs klasörünü seç. Sunucu başka bir bilgisayardaysa aktarma klasöründeki dosyaları kullan."), ZStyles.Error);
            }
            else if (!ZStudioSettings.IsServerConfigs(path))
            {
                GUILayout.Label(ZText.Pick("This is not a LabAPI/configs folder, so nothing is sent there. The folder is called 'configs' and lies in 'LabAPI', usually in AppData/Roaming/SCP Secret Laboratory.",
                    "Bu bir LabAPI/configs klasörü değil, buraya bir şey gönderilmez. Klasörün adı 'configs' olur ve 'LabAPI' içinde bulunur, genelde AppData/Roaming/SCP Secret Laboratory altında."), ZStyles.Error);
            }
            else if (!Directory.Exists(Path.Combine(path, "ProjectMER")))
            {
                GUILayout.Label(ZText.Pick("ProjectMER has not been started on this server yet.", "Bu sunucuda ProjectMER henüz hiç çalışmamış."), ZStyles.Warning);
            }
            else
            {
                GUILayout.Label("✔ " + ZText.Pick("Schematics go to ", "Schematic'ler buraya gider: ") + Path.Combine(path, "ProjectMER", "Schematics"), ZStyles.SmallWrap);
            }

            bool send = EditorGUILayout.ToggleLeft(ZText.Pick("Send to this server when exporting. A running server loads the new logic by itself.", "Aktarınca bu sunucuya gönder. Açık olan sunucu yeni mantığı kendisi yükler."), ZStudioSettings.SendAfterExport);
            if (send != ZStudioSettings.SendAfterExport)
                ZStudioSettings.SendAfterExport = send;
        }

        private static string ConfigsIn(string chosen)
        {
            foreach (string candidate in new[] { chosen, Path.Combine(chosen, "configs"), Path.Combine(chosen, "LabAPI", "configs"), Path.Combine(chosen, "SCP Secret Laboratory", "LabAPI", "configs") })
                if (string.Equals(Path.GetFileName(candidate.TrimEnd('/', '\\')), "configs", StringComparison.OrdinalIgnoreCase) && Directory.Exists(candidate))
                    return Path.GetFullPath(candidate);
            return chosen;
        }
    }
}
