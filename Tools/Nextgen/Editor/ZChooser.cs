using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ZamertNext.Editor
{
    internal sealed class ZChooser : EditorWindow
    {
        public sealed class Line
        {
            public string Path;

            public string Detail;

            public string Help;
            public string Keywords;
            public Color? Color;
            public Action Chosen;

            internal string Title;
            internal string FoldedTitle;
            internal string FoldedAll;
        }

        private sealed class Folder
        {
            public string Name;
            public Folder Parent;
            public Color? Color;
            public readonly List<object> Rows = new List<object>();
            public readonly Dictionary<string, Folder> Folders = new Dictionary<string, Folder>(StringComparer.Ordinal);
        }

        private const string SearchField = "ZamertChooserSearch";
        private const float RowHeight = 20f;
        private const int MostResults = 400;

        private List<Line> _lines;
        private Folder _folder;
        private List<object> _found;
        private string _search = string.Empty;
        private int _selected;
        private Vector2 _scroll;
        private Rect _area;

        public static void Open(Rect button, string title, IEnumerable<Line> lines, float width = 340f)
        {
            Rect screen = Event.current == null ? button : GUIUtility.GUIToScreenRect(button);
            ZChooser window = CreateInstance<ZChooser>();
            window._lines = lines.ToList();
            window._folder = Tree(title, window._lines);
            window.wantsMouseMove = true;
            window.ShowAsDropDown(screen, new Vector2(Mathf.Max(width, screen.width), 400f));
        }

        private static Folder Tree(string title, List<Line> lines)
        {
            Folder root = new Folder { Name = title };
            foreach (Line line in lines)
            {
                string[] steps = line.Path.Split('/');
                Folder folder = root;
                for (int i = 0; i < steps.Length - 1; i++)
                {
                    if (!folder.Folders.TryGetValue(steps[i], out Folder next))
                    {
                        next = new Folder { Name = steps[i], Parent = folder, Color = line.Color };
                        folder.Folders[steps[i]] = next;
                        folder.Rows.Add(next);
                    }

                    folder = next;
                }

                line.Title = steps[steps.Length - 1];
                folder.Rows.Add(line);
            }

            while (root.Rows.Count == 1 && root.Rows[0] is Folder only)
            {
                only.Parent = null;
                root = only;
            }

            return root;
        }

        private void OnGUI()
        {
            if (_lines == null)
            {
                Close();
                return;
            }

            ZStyles.Prepare();
            List<object> rows = _found ?? _folder.Rows;
            Keys(Event.current, rows);

            GUILayout.Space(4f);
            GUI.SetNextControlName(SearchField);
            string typed = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField);
            if (GUI.GetNameOfFocusedControl() != SearchField)
                EditorGUI.FocusTextInControl(SearchField);
            if (typed != _search)
            {
                _search = typed;
                Find();
            }

            if (_found == null && _folder.Parent != null)
            {
                if (GUILayout.Button("◂  " + _folder.Name, EditorStyles.boldLabel))
                    Enter(_folder.Parent);
            }
            else
            {
                GUILayout.Label(_found == null ? _folder.Name : _found.Count == 0 ? ZText.Pick("Nothing found", "Bulunamadı") : _found.Count + ZText.Pick(" found", " sonuç"), EditorStyles.boldLabel);
            }

            Rect area = GUILayoutUtility.GetRect(10f, 10f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (Event.current.type == EventType.Repaint)
                _area = area;
            Rect content = new Rect(0f, 0f, area.width - 14f, rows.Count * RowHeight);
            _scroll = GUI.BeginScrollView(area, _scroll, content);
            int first = Mathf.Max(0, Mathf.FloorToInt(_scroll.y / RowHeight));
            int last = Mathf.Min(rows.Count - 1, Mathf.CeilToInt((_scroll.y + area.height) / RowHeight));
            for (int i = first; i <= last; i++)
                Row(new Rect(0f, i * RowHeight, content.width, RowHeight), rows[i], i);
            GUI.EndScrollView();

            string help = _selected >= 0 && _selected < rows.Count && rows[_selected] is Line line ? line.Help : null;
            GUILayout.Label(string.IsNullOrEmpty(help) ? ZText.Pick("Type to search.", "Aramak için yaz.") : help, ZStyles.SmallWrap, GUILayout.Height(46f));
        }

        private void Row(Rect rect, object row, int index)
        {
            Event current = Event.current;
            Folder folder = row as Folder;
            Line line = row as Line;
            if (current.type == EventType.Repaint)
            {
                if (index == _selected)
                    EditorGUI.DrawRect(rect, EditorGUIUtility.isProSkin ? new Color(0.17f, 0.36f, 0.53f) : new Color(0.55f, 0.75f, 0.95f));
                Color? color = folder != null ? folder.Color : line.Color;
                if (color.HasValue)
                    EditorGUI.DrawRect(new Rect(rect.x + 2f, rect.y + 3f, 3f, rect.height - 6f), color.Value);

                string title = folder != null ? folder.Name : _found == null ? line.Title : Where(line) + line.Title;
                string detail = folder != null ? "▸" : line.Detail;
                float space = 0f;
                if (!string.IsNullOrEmpty(detail))
                {
                    GUIContent small = new GUIContent(detail);
                    space = Mathf.Min(rect.width * 0.45f, ZStyles.Small.CalcSize(small).x + 4f);
                    GUI.Label(new Rect(rect.xMax - space, rect.y + 1f, space, rect.height), small, ZStyles.Small);
                }

                GUI.Label(new Rect(rect.x + 8f, rect.y, rect.width - 10f - space, rect.height), title, EditorStyles.label);
            }

            if (!rect.Contains(current.mousePosition))
                return;
            if (current.type == EventType.MouseMove && _selected != index)
            {
                _selected = index;
                Repaint();
            }
            else if (current.type == EventType.MouseDown && current.button == 0)
            {
                current.Use();
                Choose(row);
            }
        }

        private static string Where(Line line)
        {
            int cut = line.Path.LastIndexOf('/');
            return cut < 0 ? string.Empty : line.Path.Substring(0, cut).Replace("/", " › ") + " › ";
        }

        private void Choose(object row)
        {
            if (row is Folder folder)
            {
                Enter(folder);
                return;
            }

            Close();
            ((Line)row).Chosen();
            GUIUtility.ExitGUI();
        }

        private void Enter(Folder folder)
        {
            int before = folder.Rows.IndexOf(_folder);
            _folder = folder;
            _selected = Mathf.Max(0, before);
            _scroll = new Vector2(0f, Mathf.Max(0f, _selected * RowHeight - 100f));
            Repaint();
        }

        private void Keys(Event current, List<object> rows)
        {
            if (current.type != EventType.KeyDown)
                return;

            bool typing = _search.Length > 0;
            switch (current.keyCode)
            {
                case KeyCode.DownArrow: Mark(_selected + 1, rows); break;
                case KeyCode.UpArrow: Mark(_selected - 1, rows); break;
                case KeyCode.PageDown: Mark(_selected + 10, rows); break;
                case KeyCode.PageUp: Mark(_selected - 10, rows); break;
                case KeyCode.Escape:
                    current.Use();
                    Close();
                    GUIUtility.ExitGUI();
                    break;
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    current.Use();
                    if (_selected >= 0 && _selected < rows.Count)
                        Choose(rows[_selected]);
                    return;
                case KeyCode.RightArrow when !typing && _selected >= 0 && _selected < rows.Count && rows[_selected] is Folder inside:
                    Enter(inside);
                    break;
                case KeyCode.LeftArrow when !typing && _folder.Parent != null:
                case KeyCode.Backspace when !typing && _folder.Parent != null:
                    Enter(_folder.Parent);
                    break;
                default:
                    return;
            }

            current.Use();
        }

        private void Mark(int index, List<object> rows)
        {
            _selected = Mathf.Clamp(index, 0, Mathf.Max(0, rows.Count - 1));
            float top = _selected * RowHeight;
            if (top < _scroll.y)
                _scroll.y = top;
            else if (top + RowHeight > _scroll.y + _area.height)
                _scroll.y = top + RowHeight - _area.height;
            Repaint();
        }

        private void Find()
        {
            _selected = 0;
            _scroll = Vector2.zero;
            string wanted = ZNames.Fold(_search).Trim();
            if (wanted.Length == 0)
            {
                _found = null;
                return;
            }

            string[] words = wanted.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            List<KeyValuePair<int, Line>> hits = new List<KeyValuePair<int, Line>>();
            foreach (Line line in _lines)
            {
                line.FoldedTitle = line.FoldedTitle ?? ZNames.Fold(line.Title);
                line.FoldedAll = line.FoldedAll ?? ZNames.Fold(line.Path.Replace('/', ' ') + " " + line.Detail + " " + line.Keywords + " " + line.Help);
                if (words.All(line.FoldedAll.Contains))
                    hits.Add(new KeyValuePair<int, Line>(Rank(line, wanted, words), line));
            }

            _found = hits.OrderBy(x => x.Key).Take(MostResults).Select(x => (object)x.Value).ToList();
        }

        private static int Rank(Line line, string wanted, string[] words)
        {
            if (line.FoldedTitle == wanted)
                return 0;
            if (line.FoldedTitle.StartsWith(wanted, StringComparison.Ordinal))
                return 1;
            if (line.FoldedTitle.Contains(wanted))
                return 2;
            return words.All(line.FoldedTitle.Contains) ? 3 : words.Any(line.FoldedTitle.Contains) ? 4 : 5;
        }
    }
}
