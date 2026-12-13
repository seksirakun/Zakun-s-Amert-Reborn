using UnityEditor;
using UnityEngine;

namespace ZamertNext.Editor
{
    internal static class ZBroken
    {
        public static void Draw(ZamertComponent component)
        {
            EditorGUILayout.HelpBox(ZText.Pick(
                "The stored data of this component cannot be read, so it is not shown and not exported. The data is left as it is. If you have an older copy of the scene, bring this component back from it.",
                "Bu bileşenin kayıtlı verisi okunamıyor, bu yüzden gösterilmiyor ve aktarılmıyor. Veri olduğu gibi duruyor. Sahnenin eski bir kopyası varsa bu bileşeni oradan geri getir."), MessageType.Error);
            if (!GUILayout.Button(ZText.Pick("Throw the data away and start empty", "Veriyi at, boş başla")))
                return;
            if (!EditorUtility.DisplayDialog("ZAMERT", ZText.Pick(ZText.F("The stored data of '{0}' will be lost. You can undo this.", component.name),
                ZText.FTr("'{0}' bileşeninin kayıtlı verisi silinecek. Geri alabilirsin.", component.name)),
                ZText.Pick("Start empty", "Boş başla"), ZText.Pick("Cancel", "Vazgeç")))
                return;
            Undo.RecordObject(component, "ZAMERT");
            component.StartOver();
            EditorUtility.SetDirty(component);
            ZChecker.Touch();
            GUIUtility.ExitGUI();
        }

        public static bool Belongs(ZamertComponent component, GameObject target)
        {
            string why = EditorUtility.IsPersistent(target) ? ZText.Pick("Pick an object of the scene, not a file of the project.", "Projedeki bir dosyayı değil, sahnedeki bir objeyi seç.")
                : target.scene != component.gameObject.scene ? ZText.Pick("That object is in another scene.", "O obje başka bir sahnede.") : null;
            if (why == null)
                return true;
            ZPickers.Tell(EditorWindow.focusedWindow, why);
            return false;
        }
    }
}
