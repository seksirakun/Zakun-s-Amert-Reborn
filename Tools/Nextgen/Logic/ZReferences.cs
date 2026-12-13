using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace ZamertNext.Studio
{
    public static class ZReferences
    {
        public static void Replace(object graph, Func<ZObjectRef, ZObjectRef> replace)
        {
            Walk(graph, replace, new HashSet<object>(ReferenceComparer.Instance));
        }

        private static void Walk(object node, Func<ZObjectRef, ZObjectRef> replace, HashSet<object> seen)
        {
            if (node == null || node is string || node.GetType().IsPrimitive || node.GetType().IsEnum || !seen.Add(node))
                return;

            switch (node)
            {
                case IDictionary dictionary:
                    foreach (object value in dictionary.Values)
                        Walk(value, replace, seen);
                    return;
                case IEnumerable sequence:
                    foreach (object item in sequence)
                        Walk(item, replace, seen);
                    return;
            }

            if (node.GetType().Assembly != typeof(ZBundle).Assembly)
                return;

            foreach (PropertyInfo property in node.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.GetIndexParameters().Length > 0 || !property.CanRead)
                    continue;

                if (property.PropertyType != typeof(ZObjectRef))
                {
                    if (!property.PropertyType.IsPrimitive && property.PropertyType != typeof(string) && property.PropertyType != typeof(ZType))
                        Walk(property.GetValue(node), replace, seen);
                    continue;
                }

                if (property.CanWrite && property.GetValue(node) is ZObjectRef reference)
                    property.SetValue(node, replace(reference));
            }
        }

        private sealed class ReferenceComparer : IEqualityComparer<object>
        {
            public static readonly ReferenceComparer Instance = new ReferenceComparer();

            public new bool Equals(object x, object y) => ReferenceEquals(x, y);

            public int GetHashCode(object obj) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
        }
    }

    public static class ZIds
    {
        public static string FromName(string name)
        {
            System.Text.StringBuilder id = new System.Text.StringBuilder();
            bool upper = false;
            foreach (char c in name ?? string.Empty)
            {
                if (!char.IsLetterOrDigit(c) && c != '_')
                {
                    upper = true;
                    continue;
                }

                id.Append(upper && id.Length > 0 ? char.ToUpperInvariant(c) : c);
                upper = false;
            }

            if (id.Length == 0)
                return "Unnamed";
            return char.IsDigit(id[0]) ? "_" + id : id.ToString();
        }
    }
}
