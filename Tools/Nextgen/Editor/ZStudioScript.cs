using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using ZamertNext.Studio;

namespace ZamertNext.Editor
{
    public sealed partial class ZStudioWindow
    {
        private struct Slot
        {
            public Rect Rect;
            public List<ZBlockDef> List;
            public int Index;
            public ZBlockDef Owner;
        }

        private const string ClipboardMark = "ZAMERT-BLOCK ";

        private const string CopyMark = "@copy:";

        private readonly List<Slot> _slots = new List<Slot>();
        private ZBlockDef _pressed;
        private ZBlockDef _dragged;
        private Vector2 _pressedAt;
        private Slot? _drop;
        private int _dragControl;

        private bool IsOpen(string id) => _open.Contains(id);

        private void Toggle(string id)
        {
            if (!_open.Remove(id))
                _open.Add(id);
        }

        private void ScriptHeader()
        {
            using (new EditorGUILayout.HorizontalScope(ZStyles.Pane))
            {
                ZScriptDef script = Script;
                EditorGUI.BeginChangeCheck();
                string title = EditorGUILayout.TextField(string.IsNullOrEmpty(script.Name) ? _logic.name : script.Name, GUILayout.MinWidth(140f));
                if (EditorGUI.EndChangeCheck())
                    Change(ZText.Pick("Rename script", "Scripti adlandır"), () => script.Name = title);
                GUILayout.Label(ZText.Pick("on ", "obje: ") + _logic.name, ZStyles.Small);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(ZText.Pick("Show object", "Objeyi göster"), EditorStyles.miniButton))
                    EditorGUIUtility.PingObject(_logic.gameObject);
                if (GUILayout.Button(new GUIContent(ZText.Pick("Copy as text", "Yazı olarak kopyala"), ZText.Pick("The whole script in readable words, to share or to ask for help", "Scriptin tamamını okunur yazıya çevirir; paylaşmak ya da yardım istemek için")), EditorStyles.miniButton))
                {
                    EditorGUIUtility.systemCopyBuffer = ZScriptEdit.ToReadable(script, Catalog, reference => ZSceneNames.NameOf(_logic, reference));
                    ShowNotification(new GUIContent(ZText.Pick("Copied. Paste it wherever you like.", "Kopyalandı. İstediğin yere yapıştırabilirsin.")));
                }
            }
        }

        private void TriggerSection()
        {
            if (Event.current.type == EventType.Repaint)
            {
                _slots.Clear();
                _rects.Clear();
            }

            GUILayout.Label(ZText.Pick("WHAT HAPPENS WHEN", "NE ZAMAN NE OLSUN"), ZStyles.Section);
            foreach (ZTriggerDef trigger in Script.Triggers.ToArray())
                TriggerCard(trigger);

            GUIContent add = new GUIContent(ZText.Pick("  + When something happens…", "  + Bir şey olunca…"));
            Rect rect = GUILayoutUtility.GetRect(add, ZStyles.AddButton, GUILayout.Height(26f));
            if (GUI.Button(rect, add, ZStyles.AddButton))
                ZPickers.Events(rect, _logic, InPackage, AddTrigger);
        }

        private void AddTrigger(ZEventDef definition)
        {
            ZTriggerDef trigger = ZScriptEdit.NewTrigger(definition);
            ChangeLater(ZText.Pick("Add event", "Olay ekle"), () => Script.Triggers.Add(trigger));
            _selected = trigger.Id;
            _scrollTo = trigger.Id;
        }

        private void TriggerCard(ZTriggerDef trigger)
        {
            ZEventDef definition = Catalog.FindEvent(trigger.Event);
            bool closed = IsOpen("closed:" + trigger.Id);
            Color color = ZStyles.CategoryColor(definition?.Category);
            using (new EditorGUILayout.VerticalScope(ZStyles.Card))
            {
                Rect header = EditorGUILayout.BeginHorizontal(GUILayout.Height(28f));
                Keep(trigger.Id, header);
                EditorGUI.DrawRect(header, trigger.Disabled ? Color.gray : color * 0.85f);
                string title = definition == null ? trigger.Event : PlainSentence(ZScriptEdit.Sentence(definition, trigger, Catalog, reference => ZSceneNames.NameOf(_logic, reference)));
                if (!string.IsNullOrEmpty(trigger.Name))
                    title = trigger.Name + "  ·  " + title;
                if (GUILayout.Button((closed ? "▸  " : "▾  ") + ZStyles.Escape(title) + Mark(WorstAt(trigger.Id, null)), ZStyles.EventTitle, GUILayout.ExpandWidth(true), GUILayout.Height(28f)))
                {
                    Toggle("closed:" + trigger.Id);
                    _selected = trigger.Id;
                }

                EditorGUI.BeginChangeCheck();
                bool on = GUILayout.Toggle(!trigger.Disabled, new GUIContent(string.Empty, ZText.Pick("On or off", "Açık ya da kapalı")), GUILayout.Width(18f));
                if (EditorGUI.EndChangeCheck())
                    Change(ZText.Pick("Switch event", "Olayı aç/kapat"), () => trigger.Disabled = !on);
                if (GUILayout.Button("⋮", ZStyles.IconButton))
                    TriggerMenu(trigger);
                EditorGUILayout.EndHorizontal();
                if (closed)
                    return;

                using (new EditorGUILayout.VerticalScope(new GUIStyle { padding = new RectOffset(8, 8, 4, 4) }))
                {
                    if (definition == null)
                    {
                        GUILayout.Label(ZText.Pick("This event is not in the catalog. Update the blocks from your server, or choose another event.", "Bu olay katalogda yok. Blokları sunucundan güncelle ya da başka bir olay seç."), ZStyles.Error);
                    }
                    else
                    {
                        if (definition.Help != null && !definition.Help.IsEmpty)
                            GUILayout.Label(definition.Help.ToString(), ZStyles.SmallWrap);
                        if (definition.Values.Count > 0)
                            GUILayout.Label(ZText.Pick("Gives you: ", "Sana verdikleri: ") + string.Join(", ", definition.Values.Select(x => x.Name)), ZStyles.SmallWrap);
                        ZFieldPlace place = PlaceFor(trigger.Id, null);
                        ZFieldGui.Params(definition.Params, trigger.Args, place);
                        ZFieldGui.Problems(null, null, place, null);
                    }

                    Conditions(trigger);
                    Options(trigger);
                    GUILayout.Space(4f);
                    Blocks(trigger.Blocks, null, trigger.Id);
                }
            }
        }

        private void Conditions(ZTriggerDef trigger)
        {
            for (int i = 0; i < trigger.Conditions.Count; i++)
            {
                int index = i;
                string field = "condition:" + i;
                ZFieldPlace place = PlaceFor(trigger.Id, null);
                place.Key = trigger.Id + "/" + field;
                void Set(string text) => Change(ZText.Pick("Condition", "Koşul"), () => trigger.Conditions[index] = text);
                void Delete() => ChangeLater(ZText.Pick("Remove condition", "Koşulu sil"), () => trigger.Conditions.RemoveAt(index));
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(i == 0 ? ZText.Pick("Only if", "Sadece şu durumda") : ZText.Pick("and also", "ve ayrıca"), GUILayout.Width(118f));

                    ZConditionModel rows = ZConditionModel.TryParse(trigger.Conditions[index]);
                    bool whole = rows == null || rows.Rows.Count > 1;
                    using (new EditorGUILayout.VerticalScope())
                        ZFieldGui.Condition(place.Key, trigger.Conditions[index], place, Set, Delete);
                    if (whole && GUILayout.Button(new GUIContent("✕", ZText.Pick("Remove this condition", "Bu koşulu sil")), ZStyles.IconButton))
                        Delete();
                }

                ZFieldGui.Problems(field, trigger.Conditions[index], place, Set);
            }
        }

        private void Options(ZTriggerDef trigger)
        {
            bool shown = IsOpen("options:" + trigger.Id) || trigger.Cooldown > 0f || trigger.MaxRuns > 0 || trigger.Overlap != ZOverlap.Parallel;
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(ZText.Pick("+ only if…", "+ sadece şu durumda…"), ZStyles.Chip, GUILayout.ExpandWidth(false)))
                    ChangeLater(ZText.Pick("Add condition", "Koşul ekle"), () => trigger.Conditions.Add("true"));
                if (!shown && GUILayout.Button(ZText.Pick("+ limits…", "+ sınırlar…"), ZStyles.Chip, GUILayout.ExpandWidth(false)))
                    Toggle("options:" + trigger.Id);
                GUILayout.FlexibleSpace();
            }

            if (!shown)
                return;

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(new GUIContent(ZText.Pick("Wait between runs", "Çalışmalar arası süre"), ZText.Pick("Seconds before this can happen again", "Tekrar çalışabilmesi için geçmesi gereken saniye")), GUILayout.Width(150f));
                EditorGUI.BeginChangeCheck();
                float cooldown = Mathf.Max(0f, EditorGUILayout.FloatField(trigger.Cooldown, GUILayout.Width(50f)));
                bool each = GUILayout.Toggle(trigger.CooldownPerPlayer, ZText.Pick("for each player separately", "her oyuncu için ayrı"));
                if (EditorGUI.EndChangeCheck())
                {
                    Change(ZText.Pick("Limits", "Sınırlar"), () =>
                    {
                        trigger.Cooldown = cooldown;
                        trigger.CooldownPerPlayer = each;
                    });
                }

                GUILayout.FlexibleSpace();
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(new GUIContent(ZText.Pick("At most", "Raunt başına en fazla"), ZText.Pick("0 means no limit", "0 sınırsız demektir")), GUILayout.Width(150f));
                EditorGUI.BeginChangeCheck();
                int runs = Mathf.Max(0, EditorGUILayout.IntField(trigger.MaxRuns, GUILayout.Width(50f)));
                if (EditorGUI.EndChangeCheck())
                    Change(ZText.Pick("Limits", "Sınırlar"), () => trigger.MaxRuns = runs);
                GUILayout.Label(ZText.Pick("times per round", "kez"), GUILayout.ExpandWidth(false));
                GUILayout.FlexibleSpace();
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(new GUIContent(ZText.Pick("If it is still running", "Hâlâ çalışıyorsa"), ZText.Pick("What to do when it happens again while an earlier run is waiting", "Önceki çalışma beklerken tekrar olursa ne yapılacağı")), GUILayout.Width(150f));
                string[] modes = { ZOverlap.Parallel, ZOverlap.Ignore, ZOverlap.Restart };
                EditorGUI.BeginChangeCheck();
                int mode = EditorGUILayout.Popup(Math.Max(0, Array.IndexOf(modes, trigger.Overlap)), new[] { ZText.Pick("run both", "ikisi de çalışsın"), ZText.Pick("ignore the new one", "yenisini yok say"), ZText.Pick("start over", "baştan başla") }, GUILayout.Width(170f));
                if (EditorGUI.EndChangeCheck())
                    Change(ZText.Pick("Limits", "Sınırlar"), () => trigger.Overlap = modes[mode]);
                GUILayout.FlexibleSpace();
            }
        }

        private void TriggerMenu(ZTriggerDef trigger)
        {
            GenericMenu menu = new GenericMenu();
            int index = Script.Triggers.IndexOf(trigger);
            void Move(int to) => ChangeLater(ZText.Pick("Move event", "Olayı taşı"), () =>
            {
                Script.Triggers.Remove(trigger);
                Script.Triggers.Insert(to, trigger);
            });

            menu.AddItem(new GUIContent(ZText.Pick("Give it a name…", "Ad ver…")), false, () => ZPrompt.Open(ZText.Pick("Name of this event", "Bu olayın adı"), trigger.Name, text => Change(ZText.Pick("Name", "Ad"), () => trigger.Name = text)));
            menu.AddItem(new GUIContent(ZText.Pick("Change the event…", "Olayı değiştir…")), false, () => EditorApplication.delayCall += () =>
            {
                Focus();
                ZPickers.Events(new Rect(position.x + position.width / 3f, position.y + 60f, 10f, 10f), _logic, InPackage, x => ChangeLater(ZText.Pick("Change event", "Olayı değiştir"), () =>
                {
                    ZTriggerDef fresh = ZScriptEdit.NewTrigger(x);
                    trigger.Event = fresh.Event;
                    trigger.Args = fresh.Args;
                }));
            });
            menu.AddItem(new GUIContent(ZText.Pick("Duplicate", "Çoğalt")), false, () => ChangeLater(ZText.Pick("Duplicate event", "Olayı çoğalt"), () => Script.Triggers.Insert(index + 1, ZScriptEdit.Copy(trigger))));
            if (index > 0)
                menu.AddItem(new GUIContent(ZText.Pick("Move up", "Yukarı taşı")), false, () => Move(index - 1));
            if (index < Script.Triggers.Count - 1)
                menu.AddItem(new GUIContent(ZText.Pick("Move down", "Aşağı taşı")), false, () => Move(index + 1));
            if (HasClipboard)
            {
                menu.AddItem(new GUIContent(ZText.Pick("Paste block", "Bloğu yapıştır")), false, () =>
                {
                    _selected = trigger.Id;
                    Paste();
                });
            }

            menu.AddSeparator(string.Empty);
            menu.AddItem(new GUIContent(ZText.Pick("Delete", "Sil")), false, () => ChangeLater(ZText.Pick("Delete event", "Olayı sil"), () => Script.Triggers.Remove(trigger)));
            menu.ShowAsContext();
        }

        private ZamertProject Shared
        {
            get
            {
                ZamertProject project = ProjectComponent;
                return project != null && !project.IsBroken && project.Data.Functions.Count > 0 ? project : null;
            }
        }

        private ZScriptDef Editable
        {
            get
            {
                ZamertProject shared = Shared;
                return shared == null ? Script : new ZScriptDef { Triggers = Script.Triggers, Functions = Script.Functions.Concat(shared.Data.Functions).ToList() };
            }
        }

        private bool IsShared(string routineId) => Shared?.Data.Functions.Any(x => x.Id == routineId) == true;

        private ZamertComponent HolderOf(List<ZBlockDef> list)
        {
            ZamertProject shared = Shared;
            return shared != null && shared.Data.Functions.Any(x => ZScriptEdit.Lists(x.Blocks).Contains(list)) ? (ZamertComponent)shared : _logic;
        }

        private void FunctionSection()
        {
            GUILayout.Label(new GUIContent(ZText.Pick("FUNCTIONS", "FONKSİYONLAR"), ZText.Pick("Lists of blocks with a name, to use in several places", "Birkaç yerde kullanmak için adı olan blok listeleri")), ZStyles.Section);
            foreach (ZRoutineDef routine in Script.Functions.ToArray())
                FunctionCard(routine, Script.Functions);
            if (GUILayout.Button(ZText.Pick("  + New function", "  + Yeni fonksiyon"), ZStyles.AddButton, GUILayout.Width(180f)))
            {
                ZRoutineDef routine = new ZRoutineDef { Id = ZScriptEdit.NewId(), Name = ZScriptEdit.Unique(ZText.Pick("Function", "Fonksiyon"), IsFunctionName) };
                ChangeLater(ZText.Pick("Add function", "Fonksiyon ekle"), () => Script.Functions.Add(routine));
            }

            ZamertProject shared = Shared;
            if (shared == null)
                return;
            GUILayout.Label(InPackage ? ZText.Pick("SHARED BY THE WHOLE PACKAGE", "BÜTÜN PAKETİN ORTAK FONKSİYONLARI") : ZText.Pick("SHARED BY THE WHOLE SCHEMATIC", "BÜTÜN SCHEMATIC'İN ORTAK FONKSİYONLARI"), ZStyles.Section);
            foreach (ZRoutineDef routine in shared.Data.Functions.ToArray())
                FunctionCard(routine, shared.Data.Functions);
        }

        private bool IsFunctionName(string name) => Editable.Functions.Any(x => ZNames.Same(x.Name, name));

        private void FunctionCard(ZRoutineDef routine, List<ZRoutineDef> list)
        {
            bool closed = IsOpen("closed:" + routine.Id);
            using (new EditorGUILayout.VerticalScope(ZStyles.Card))
            {
                Rect header = EditorGUILayout.BeginHorizontal(GUILayout.Height(26f));
                Keep(routine.Id, header);
                EditorGUI.DrawRect(header, new Color(0.3f, 0.36f, 0.45f));
                if (GUILayout.Button((closed ? "▸  ƒ " : "▾  ƒ ") + ZStyles.Escape(routine.Name) + "(" + string.Join(", ", routine.Inputs.Select(x => x.Name)) + ")" + Mark(WorstAt(routine.Id, null)), ZStyles.EventTitle, GUILayout.ExpandWidth(true), GUILayout.Height(26f)))
                {
                    Toggle("closed:" + routine.Id);
                    _selected = routine.Id;
                }

                if (GUILayout.Button("⋮", ZStyles.IconButton))
                {
                    GenericMenu menu = new GenericMenu();
                    menu.AddItem(new GUIContent(ZText.Pick("Duplicate", "Çoğalt")), false, () => ChangeLater(ZText.Pick("Duplicate function", "Fonksiyonu çoğalt"), () =>
                    {
                        ZRoutineDef copy = ZScriptEdit.Copy(routine);
                        copy.Name = ZScriptEdit.Unique(copy.Name, IsFunctionName);
                        list.Add(copy);
                    }));
                    menu.AddItem(new GUIContent(ZText.Pick("Delete", "Sil")), false, () => ChangeLater(ZText.Pick("Delete function", "Fonksiyonu sil"), () => list.Remove(routine)));
                    menu.ShowAsContext();
                }

                EditorGUILayout.EndHorizontal();
                if (closed)
                    return;

                using (new EditorGUILayout.VerticalScope(new GUIStyle { padding = new RectOffset(8, 8, 4, 4) }))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Label(ZText.Pick("Name", "Ad"), GUILayout.Width(60f));
                        EditorGUI.BeginChangeCheck();
                        string title = EditorGUILayout.DelayedTextField(routine.Name);
                        if (EditorGUI.EndChangeCheck() && !string.IsNullOrWhiteSpace(title))
                            RenameFunction(routine, title.Trim());
                        GUILayout.Label(new GUIContent(ZText.Pick("gives back", "döndürdüğü"), ZText.Pick("Type of the result, if it has one", "Varsa sonucunun türü")), GUILayout.ExpandWidth(false));
                        TypePopup(routine.Returns, true, type => Change(ZText.Pick("Result type", "Sonuç türü"), () => routine.Returns = type));
                    }

                    for (int i = 0; i < routine.Inputs.Count; i++)
                        InputRow(routine, i);
                    if (GUILayout.Button(ZText.Pick("+ input", "+ girdi"), ZStyles.Chip, GUILayout.Width(80f)))
                    {
                        ChangeLater(ZText.Pick("Add input", "Girdi ekle"), () => routine.Inputs.Add(new ZFieldDef
                        {
                            Name = ZScriptEdit.Unique(ZText.Pick("value", "değer"), name => routine.Inputs.Any(x => ZNames.Same(x.Name, name))), Type = "number",
                        }));
                    }

                    ZFieldGui.Problems(null, null, PlaceFor(routine.Id, null), null);
                    Blocks(routine.Blocks, null, routine.Id);
                }
            }
        }

        private List<ZamertLogic> OtherUsers(string function)
        {
            return ZProjectBuilder.ComponentsOf<ZamertLogic>(Root).Where(x => x != _logic && !x.IsBroken && !x.Data.Functions.Any(f => ZNames.Same(f.Name, function))).ToList();
        }

        private void RenameFunction(ZRoutineDef routine, string title)
        {
            string before = routine.Name;
            if (before == title)
                return;

            bool shared = IsShared(routine.Id);
            List<ZamertLogic> users = shared ? OtherUsers(before) : new List<ZamertLogic>();

            IEnumerable<string> others = Editable.Functions.Concat(SharedRoutines(Root)).Concat(users.SelectMany(x => x.Data.Functions)).Where(x => x != routine).Select(x => x.Name);
            if (title.IndexOf('{') >= 0 || title.IndexOf('}') >= 0 || others.Any(x => ZNames.Same(x, title)))
            {
                ShowNotification(new GUIContent(ZText.Pick(ZText.F("There is already a function called '{0}', or the name has {{ }} in it.", title),
                    ZText.FTr("'{0}' adında bir fonksiyon zaten var ya da adda {{ }} var.", title))));
                return;
            }

            int group = Undo.GetCurrentGroup();
            Change(ZText.Pick("Rename function", "Fonksiyonu adlandır"), () =>
            {
                routine.Name = title;

                bool own = shared && Script.Functions.Any(x => ZNames.Same(x.Name, before));
                ZRenaming.Function(own ? new ZScriptDef { Functions = ProjectComponent.Data.Functions } : Editable, before, title);
            });
            foreach (ZamertLogic logic in users)
                Follow(logic, () => ZRenaming.Function(logic.Data, before, title));
            Undo.CollapseUndoOperations(group);
        }

        private void RenameInput(ZRoutineDef routine, ZFieldDef input, string typed)
        {
            string before = input.Name;
            string name = ZRenaming.Tidy(typed);
            if (before == name)
                return;

            bool shared = IsShared(routine.Id);
            List<string> taken = ZRenaming.NamesIn(routine, Catalog).ToList();
            if (!shared)
                taken.AddRange(Script.Variables.Select(x => x.Name));
            if (ProjectComponent != null)
                taken.AddRange(ProjectComponent.Data.Variables.Select(x => x.Name).Concat(ProjectComponent.Data.Settings.Select(x => x.Name)));
            ZText refusal = ZRenaming.Refusal(before, name, Catalog, taken);
            if (refusal != null)
            {
                ShowNotification(new GUIContent(refusal.ToString()));
                return;
            }

            string what = ZText.Pick("Rename input", "Girdiyi adlandır");
            if (!shared)
            {
                Change(what, () => ZRenaming.Input(Script, routine, input, name, Catalog));
                return;
            }

            string function = routine.Name;
            List<ZamertLogic> users = OtherUsers(function);
            int group = Undo.GetCurrentGroup();
            Change(what, () =>
            {
                ZRenaming.Input(new ZScriptDef { Functions = ProjectComponent.Data.Functions }, routine, input, name, Catalog);
                if (!Script.Functions.Any(x => ZNames.Same(x.Name, function)))
                    ZRenaming.InCalls(Script, function, before, name);
            });
            foreach (ZamertLogic logic in users)
                Follow(logic, () => ZRenaming.InCalls(logic.Data, function, before, name));
            Undo.CollapseUndoOperations(group);
        }

        private void InputRow(ZRoutineDef routine, int index)
        {
            ZFieldDef input = routine.Inputs[index];
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(ZText.Pick("input", "girdi"), GUILayout.Width(60f));
                EditorGUI.BeginChangeCheck();
                string title = EditorGUILayout.DelayedTextField(input.Name);
                if (EditorGUI.EndChangeCheck() && !string.IsNullOrWhiteSpace(title))
                    RenameInput(routine, input, title);
                TypePopup(input.Type, false, type => Change(ZText.Pick("Input type", "Girdi türü"), () => input.Type = type));
                if (GUILayout.Button("✕", ZStyles.IconButton))
                    ChangeLater(ZText.Pick("Remove input", "Girdiyi sil"), () => routine.Inputs.RemoveAt(index));
            }
        }

        private void Blocks(List<ZBlockDef> list, ZBlockDef owner, string triggerId)
        {
            AddSlot(list, 0, owner);
            for (int i = 0; i < list.Count; i++)
            {
                ZBlockDef block = list[i];
                if (block == null)
                    continue;
                BlockRow(block, list, i, owner, triggerId);
                AddSlot(list, i + 1, owner);
            }

            GUIContent add = new GUIContent(ZText.Pick("+ add a block", "+ blok ekle"));
            Rect rect = GUILayoutUtility.GetRect(add, ZStyles.AddButton, GUILayout.Width(130f));
            if (GUI.Button(rect, add, ZStyles.AddButton))
                ZPickers.Blocks(rect, owner, list, action => Insert(action, list, list.Count));
        }

        private void AddSlot(List<ZBlockDef> list, int index, ZBlockDef owner)
        {
            Rect rect = GUILayoutUtility.GetRect(10f, 3f, GUILayout.ExpandWidth(true));
            if (Event.current.type != EventType.Repaint)
                return;
            _slots.Add(new Slot { Rect = rect, List = list, Index = index, Owner = owner });
            if (_dragged != null && _drop.HasValue && _drop.Value.List == list && _drop.Value.Index == index)
                EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, 3f), new Color(0.36f, 0.65f, 1f));
        }

        private void Insert(ZActionDef action, List<ZBlockDef> list, int index)
        {
            ZBlockDef block = ZScriptEdit.NewBlock(action, Catalog);
            ChangeLater(ZText.Pick("Add block", "Blok ekle"), () => list.Insert(Mathf.Clamp(index, 0, list.Count), block));
            if (action.Params.Count > 0)
                _open.Add(block.Id);
            Reveal(list);
            _selected = block.Id;
            _scrollTo = block.Id;
        }

        private void Reveal(List<ZBlockDef> list)
        {
            ZScriptDef all = Editable;
            string card = all.Triggers.FirstOrDefault(x => ZScriptEdit.Lists(x.Blocks).Contains(list))?.Id ?? all.Functions.FirstOrDefault(x => ZScriptEdit.Lists(x.Blocks).Contains(list))?.Id;
            _open.Remove("closed:" + card);
        }

        private void Keep(string id, Rect rect)
        {
            if (Event.current.type == EventType.Repaint)
                _rects[id] = rect;
        }

        private static string Mark(ZSeverity? severity) => severity == ZSeverity.Error ? "  <color=#FF7B72>✖</color>" : severity == ZSeverity.Warning ? "  <color=#FFC857>⚠</color>" : string.Empty;

        private static string PlainSentence(List<ZSentencePart> parts) => string.Concat(parts.Select(x => x.Text));

        private static string RichSentence(List<ZSentencePart> parts)
        {
            StringBuilder text = new StringBuilder();
            foreach (ZSentencePart part in parts)
            {
                if (part.Param == null)
                    text.Append(ZStyles.Escape(part.Text));
                else
                    text.Append("<b><color=").Append(part.IsEmpty ? ZStyles.EmptyColor : ZStyles.ValueColor).Append('>').Append(ZStyles.Escape(part.Text)).Append("</color></b>");
            }

            return text.ToString();
        }

        private void BlockRow(ZBlockDef block, List<ZBlockDef> list, int index, ZBlockDef owner, string triggerId)
        {
            ZActionDef definition = Catalog.FindAction(block.Type);
            bool open = IsOpen(block.Id);
            Color old = GUI.color;
            if (block.Disabled || block == _dragged)
                GUI.color = new Color(1f, 1f, 1f, 0.5f);

            Rect area = EditorGUILayout.BeginVertical(_selected == block.Id ? ZStyles.BlockSelected : ZStyles.Block);
            Keep(block.Id, area);
            EditorGUI.DrawRect(new Rect(area.x, area.y, 4f, area.height), ZStyles.CategoryColor(definition?.Category));

            Rect header = EditorGUILayout.BeginHorizontal();
            string sentence = definition == null ? block.Type : block.Type == ZFlow.Comment ? "<i>" + ZStyles.Escape(block.Arg("Text")?.Value ?? ZText.Pick("note…", "not…")) + "</i>"
                : RichSentence(ZScriptEdit.Sentence(definition, block, Catalog, reference => ZSceneNames.NameOf(HolderOf(list), reference)));
            if (!string.IsNullOrEmpty(block.Store))
                sentence += "  > <b>" + ZStyles.Escape(block.Store) + "</b>";
            GUILayout.Label((open ? "▾ " : "▸ ") + sentence + Mark(WorstAt(triggerId, block.Id)), ZStyles.Sentence);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("⋮", ZStyles.IconButton))
                BlockMenu(block, list, index);
            EditorGUILayout.EndHorizontal();
            Press(block, header);

            if (open && definition != null)
            {
                if (definition.Help != null && !definition.Help.IsEmpty)
                    GUILayout.Label(definition.Help.ToString(), ZStyles.SmallWrap);
                ZFieldPlace place = PlaceFor(triggerId, block.Id);
                if (block.Type == ZFlow.Case && owner != null)
                    place.CaseType = ZScopeCache.TypeOf(owner.Arg("Value")?.Value, PlaceFor(triggerId, owner.Id));
                ZFieldGui.Params(definition.Params, block.Args, place);
                Inputs(block, definition, place);
                ZFieldGui.Problems(null, null, place, null);
                StoreField(block, definition, place);
            }
            else if (definition == null)
            {
                GUILayout.Label(ZText.Pick("Unknown block. Update the blocks from your server, or delete it.", "Bilinmeyen blok. Blokları sunucundan güncelle ya da sil."), ZStyles.Error);
            }

            if (definition != null && definition.HasBody)
                Children(block.Body, block, triggerId, definition.BodyLabel?.ToString());
            if (definition != null && definition.HasElse)
            {
                if (block.Else.Count > 0 || open)
                    Children(block.Else, block, triggerId, definition.ElseLabel?.ToString());
            }

            EditorGUILayout.EndVertical();
            GUI.color = old;
        }

        private void Children(List<ZBlockDef> list, ZBlockDef owner, string triggerId, string label)
        {
            using (new EditorGUILayout.VerticalScope(ZStyles.Nested))
            {
                if (!string.IsNullOrEmpty(label))
                    GUILayout.Label(label + ":", ZStyles.Small);
                Blocks(list, owner, triggerId);
            }
        }

        private void Inputs(ZBlockDef block, ZActionDef definition, ZFieldPlace place)
        {
            IEnumerable<ZParamDef> inputs = null;
            if (block.Type == ZFlow.Call)
            {
                string name = block.Arg("Function")?.Value;
                ZRoutineDef routine = (place.Script?.Functions ?? Enumerable.Empty<ZRoutineDef>()).Concat(place.Bundle.Functions).FirstOrDefault(x => ZNames.Same(x.Name, name));
                inputs = routine?.Inputs.Select(x => new ZParamDef { Name = x.Name, Label = new ZText(x.Name, x.Name), Type = ZCompiler.InputType(x.Type).ToString(), Optional = x.Optional, Default = x.Default });
            }
            else if (block.Type == ZFlow.ApiCall)
            {
                inputs = Catalog.FindCall(block.Arg("Method")?.Value, out _)?.Params;
            }

            if (inputs == null)
                return;
            foreach (ZParamDef input in inputs)
            {
                ZFieldGui.Draw(new ZParamDef
                {
                    Name = ZFlow.InputPrefix + input.Name, Label = input.Label ?? new ZText(ZNames.Humanize(input.Name), ZNames.Humanize(input.Name)), Type = input.Type, Optional = input.Optional, Default = input.Default,
                }, block.Args, place);
            }
        }

        private void StoreField(ZBlockDef block, ZActionDef definition, ZFieldPlace place)
        {
            if (string.IsNullOrEmpty(definition.Returns))
                return;
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(new GUIContent(ZText.Pick("Keep the result in", "Sonucu şurada tut"), ZText.Pick("Name of a variable. A new name creates a temporary one. Empty means the result is not needed.", "Bir değişken adı. Yeni bir isim geçici değişken açar. Boşsa sonuç kullanılmaz.")), GUILayout.Width(150f));
                EditorGUI.BeginChangeCheck();
                string store = EditorGUILayout.DelayedTextField(block.Store ?? string.Empty);
                if (EditorGUI.EndChangeCheck())
                    Change(ZText.Pick("Keep result", "Sonucu tut"), () => block.Store = string.IsNullOrWhiteSpace(store) ? null : store.Trim());
                GUILayout.Space(26f);
            }

            ZFieldGui.Problems("Store", block.Store, place, text => Change(ZText.Pick("Keep result", "Sonucu tut"), () => block.Store = text));
        }

        private void BlockMenu(ZBlockDef block, List<ZBlockDef> list, int index)
        {
            _selected = block.Id;
            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent(ZText.Pick("Duplicate  (Ctrl+D)", "Çoğalt  (Ctrl+D)")), false, () => Duplicate(block));
            menu.AddItem(new GUIContent(ZText.Pick("Copy  (Ctrl+C)", "Kopyala  (Ctrl+C)")), false, () => Copy(block));
            if (HasClipboard)
                menu.AddItem(new GUIContent(ZText.Pick("Paste below  (Ctrl+V)", "Altına yapıştır  (Ctrl+V)")), false, Paste);
            menu.AddSeparator(string.Empty);
            if (index > 0)
                menu.AddItem(new GUIContent(ZText.Pick("Move up", "Yukarı taşı")), false, () => ChangeLater(ZText.Pick("Move block", "Bloğu taşı"), () => Swap(list, index, index - 1)));
            if (index < list.Count - 1)
                menu.AddItem(new GUIContent(ZText.Pick("Move down", "Aşağı taşı")), false, () => ChangeLater(ZText.Pick("Move block", "Bloğu taşı"), () => Swap(list, index, index + 1)));
            menu.AddItem(new GUIContent(block.Disabled ? ZText.Pick("Turn this block on", "Etkinleştir") : ZText.Pick("Turn this block off", "Devre dışı bırak")), false,
                () => Change(ZText.Pick("Turn block on or off", "Bloğu etkinleştir ya da devre dışı bırak"), () => block.Disabled = !block.Disabled));
            menu.AddSeparator(string.Empty);
            menu.AddItem(new GUIContent(ZText.Pick("Delete  (Del)", "Sil  (Del)")), false, () => Remove(block));
            menu.ShowAsContext();
        }

        private static void Swap(List<ZBlockDef> list, int a, int b)
        {
            ZBlockDef block = list[a];
            list[a] = list[b];
            list[b] = block;
        }

        private void Remove(ZBlockDef block) => ChangeLater(ZText.Pick("Delete block", "Bloğu sil"), () => ZScriptEdit.ListOf(Editable, block)?.Remove(block));

        private void Duplicate(ZBlockDef block)
        {
            ZBlockDef copy = ZScriptEdit.Copy(block);
            ChangeLater(ZText.Pick("Duplicate block", "Bloğu çoğalt"), () =>
            {
                List<ZBlockDef> list = ZScriptEdit.ListOf(Editable, block);
                list?.Insert(list.IndexOf(block) + 1, copy);
            });
            _selected = copy.Id;
        }

        private static string Session
        {
            get
            {
                string token = SessionState.GetString("ZamertNext.Session", string.Empty);
                if (token.Length == 0)
                    SessionState.SetString("ZamertNext.Session", token = Guid.NewGuid().ToString("N"));
                return token;
            }
        }

        private void Copy(ZBlockDef block)
        {
            List<ZBlockDef> list = ZScriptEdit.ListOf(Editable, block);
            if (list == null)
                return;
            ZamertComponent holder = HolderOf(list);
            ZBlockDef copy = ZJson.Copy(block);
            ZReferences.Replace(copy, reference =>
            {
                if (!ZamertComponent.IsLocal(reference))
                    return reference;
                GameObject target = holder.Resolve(reference);
                return new ZObjectRef { Schematic = CopyMark + Session, Id = target == null ? 0 : target.GetInstanceID() };
            });
            EditorGUIUtility.systemCopyBuffer = ClipboardMark + ZJson.Write(copy, false);
        }

        private static bool HasClipboard => (EditorGUIUtility.systemCopyBuffer ?? string.Empty).StartsWith(ClipboardMark, StringComparison.Ordinal);

        private void Paste()
        {
            if (!HasClipboard || _logic == null)
                return;

            ZBlockDef block;
            try
            {
                block = ZJson.Read<ZBlockDef>(EditorGUIUtility.systemCopyBuffer.Substring(ClipboardMark.Length));
            }
            catch (Newtonsoft.Json.JsonException)
            {
                return;
            }

            if (block == null)
                return;
            if (!ZScriptEdit.FindPlace(Editable, _selected, block.Type, Catalog, out List<ZBlockDef> list, out int index))
            {
                ShowNotification(new GUIContent(ZText.Pick("There is no place for this block here.", "Bu blok buraya konamaz.")));
                return;
            }

            ZScriptEdit.RefreshIds(block);
            ZamertComponent holder = HolderOf(list);
            ChangeLater(ZText.Pick("Paste", "Yapıştır"), () =>
            {
                int lost = 0;
                ZReferences.Replace(block, reference =>
                {
                    if (reference.Schematic?.StartsWith(CopyMark, StringComparison.Ordinal) != true)
                        return reference;
                    GameObject target = reference.Schematic == CopyMark + Session ? EditorUtility.InstanceIDToObject(reference.Id) as GameObject : null;
                    if (target != null && target.scene == holder.gameObject.scene)
                        return holder.Reference(target);

                    lost++;
                    return ZamertComponent.Lost;
                });
                list.Insert(Mathf.Clamp(index, 0, list.Count), block);
                if (lost > 0)
                    ShowNotification(new GUIContent(ZText.Pick("Some objects of the copied block could not be taken over. Pick them again.", "Kopyalanan bloğun bazı objeleri taşınamadı. Yeniden seç.")));
            });
            Reveal(list);
            _selected = block.Id;
            _scrollTo = block.Id;
        }

        private void Press(ZBlockDef block, Rect header)
        {
            Event current = Event.current;
            EditorGUIUtility.AddCursorRect(header, MouseCursor.Pan);

            if (!header.Contains(current.mousePosition) || !_view.Contains(current.mousePosition - _mainScroll + _view.position))
                return;
            if (current.type == EventType.MouseDown && current.button == 0)
            {
                _pressed = block;
                _pressedAt = current.mousePosition;

                GUIUtility.hotControl = _dragControl;
                GUIUtility.keyboardControl = 0;
                current.Use();
            }
            else if (current.type == EventType.ContextClick)
            {
                List<ZBlockDef> list = ZScriptEdit.ListOf(Editable, block);
                if (list != null)
                    BlockMenu(block, list, list.IndexOf(block));
                current.Use();
            }
            else if (current.type == EventType.MouseUp && _pressed == block && _dragged == null)
            {
                _selected = block.Id;
                Toggle(block.Id);
                StopDragging();
                current.Use();
                Repaint();
            }
        }

        private void StopDragging()
        {
            if (_pressed != null && GUIUtility.hotControl == _dragControl)
                GUIUtility.hotControl = 0;
            _pressed = null;
            _dragged = null;
            _drop = null;
        }

        private void Dragging()
        {
            Event current = Event.current;
            if (current.rawType == EventType.MouseUp)
            {
                if (_dragged != null && _drop.HasValue)
                {
                    ZBlockDef block = _dragged;
                    Slot slot = _drop.Value;
                    ChangeLater(ZText.Pick("Move block", "Bloğu taşı"), () => Drop(block, slot));
                }

                StopDragging();
                Repaint();
                return;
            }

            Rect view = _view;
            Vector2 mouse = current.mousePosition - view.position + _mainScroll;

            if (_dragged == null)
            {
                if (_pressed == null || current.type != EventType.MouseDrag || (mouse - _pressedAt).sqrMagnitude <= 36f)
                    return;
                _dragged = _pressed;
            }

            float best = 60f;
            _drop = null;
            foreach (Slot slot in _slots)
            {
                if (slot.Owner != null && ZScriptEdit.Contains(_dragged, slot.Owner) || !ZScriptEdit.Allowed(_dragged.Type, slot.Owner, slot.List, Catalog))
                    continue;

                float distance = Mathf.Abs(slot.Rect.center.y - mouse.y) + Mathf.Max(0f, slot.Rect.x - mouse.x) * 0.5f - slot.Rect.x * 0.02f;
                if (distance >= best)
                    continue;
                best = distance;
                _drop = slot;
            }

            if (current.type == EventType.MouseDrag)
            {
                if (current.mousePosition.y < view.y + 30f)
                    _mainScroll.y -= 12f;
                else if (current.mousePosition.y > view.yMax - 30f)
                    _mainScroll.y += 12f;
                current.Use();
            }

            Repaint();
        }

        private void Drop(ZBlockDef block, Slot slot)
        {
            ZScriptDef all = Editable;
            List<ZBlockDef> source = ZScriptEdit.ListOf(all, block);
            if (source == null)
                return;
            ZamertComponent from = HolderOf(source);
            ZamertComponent to = HolderOf(slot.List);

            if (ZScriptEdit.Move(all, block, slot.List, slot.Index, Catalog, slot.Owner) && from != to)
                ZReferences.Replace(block, reference => to.Adopt(from, reference));
        }

        [SerializeField] private string _search = string.Empty;

        private void Palette()
        {
            GUILayout.Label(ZText.Pick("BLOCKS", "BLOKLAR"), ZStyles.Section);
            _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField);
            _rightScroll = EditorGUILayout.BeginScrollView(_rightScroll);
            string wanted = ZNames.Fold(_search);
            foreach (IGrouping<string, ZActionDef> group in Catalog.Actions
                .Where(x => (ZStudioSettings.ShowAdvanced || !x.Advanced) && (x.ParentTypes == null || x.ParentTypes.Count == 0))
                .GroupBy(x => x.Category).OrderBy(x => Catalog.FindCategory(x.Key)?.Order ?? 999))
            {
                List<ZActionDef> hits = group.Where(x => Matches(x, wanted)).ToList();
                if (hits.Count == 0)
                    continue;

                string key = "palette:" + group.Key;
                bool open = wanted.Length > 0 || IsOpen(key);
                Rect header = GUILayoutUtility.GetRect(new GUIContent(" "), ZStyles.PaletteHeader);
                EditorGUI.DrawRect(new Rect(header.x, header.y + 2f, 3f, header.height - 4f), ZStyles.CategoryColor(group.Key));
                if (GUI.Button(new Rect(header.x + 6f, header.y, header.width - 6f, header.height), (open ? "▾ " : "▸ ") + (Catalog.FindCategory(group.Key)?.Title?.ToString() ?? group.Key), ZStyles.Sentence) && wanted.Length == 0)
                    Toggle(key);
                if (!open)
                    continue;

                foreach (ZActionDef action in hits)
                    if (GUILayout.Button(new GUIContent(action.Title.ToString(), action.Help?.ToString()), ZStyles.PaletteItem))
                        InsertFromPalette(action);
            }

            EditorGUILayout.EndScrollView();
            using (new EditorGUILayout.VerticalScope(GUILayout.MinHeight(64f)))
            {
                string help = GUI.tooltip;
                GUILayout.Label(string.IsNullOrEmpty(help) ? ZText.Pick("Click a block to put it below the selected one.", "Bir bloğa tıkla, seçili bloğun altına gelir.") : help, ZStyles.SmallWrap);
            }
        }

        private static bool Matches(ZActionDef action, string wanted)
        {
            if (wanted.Length == 0)
                return true;
            string text = ZNames.Fold(action.Title?.En + " " + action.Title?.Tr + " " + action.Keywords + " " + action.Id);
            return wanted.Split(' ').All(x => text.Contains(x));
        }

        private void InsertFromPalette(ZActionDef action)
        {
            if (_logic == null || _logic.IsBroken)
            {
                ShowNotification(new GUIContent(_logic == null ? ZText.Pick("Add logic to an object first.", "Önce bir objeye mantık ekle.")
                    : ZText.Pick("This logic cannot be read. See the message in the middle.", "Bu mantık okunamıyor. Ortadaki mesaja bak.")));
                return;
            }

            if (ZScriptEdit.FindPlace(Editable, _selected, action.Id, Catalog, out List<ZBlockDef> list, out int index))
                Insert(action, list, index);
            else
                ShowNotification(new GUIContent(ZText.Pick("Add an event first: When something happens…", "Önce bir olay ekle: Bir şey olunca…")));
        }
    }
}
