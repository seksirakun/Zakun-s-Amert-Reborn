using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace ZAMERT
{
    public static class Extensions
    {
        public static string FormatPosition(this Vector3 v)
            => string.Format(CultureInfo.InvariantCulture, "{0} {1} {2}", v.x, v.y, v.z);

        public static IEnumerable<Enum> GetFlags(this Enum value)
            => Enum.GetValues(value.GetType()).Cast<Enum>().ToArray();

        public static IEnumerable<Enum> GetActiveFlags(this Enum value)
        {
            var result = new List<Enum>();
            foreach (var flag in value.GetFlags())
                if (value.HasFlag(flag)) result.Add(flag);
            return result;
        }

        public static string GetActiveFlagNames(this Enum value)
            => string.Join(", ", value.GetActiveFlags());
    }
}
