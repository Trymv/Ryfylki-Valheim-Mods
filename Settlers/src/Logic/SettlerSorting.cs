using System;
using System.Collections.Generic;
using System.Linq;

namespace RyfylkiSettlers.Logic
{
    public enum SettlerOrder
    {
        /// <summary>As they were hired.</summary>
        Hired,
        NameUp,
        NameDown,
        Job,
    }

    /// <summary>The order of the settlers in the window.</summary>
    public static class SettlerSorting
    {
        public static List<T> Sort<T>(IEnumerable<T> settlers, SettlerOrder order, Func<T, string> nameOf, Func<T, string> jobOf)
        {
            StringComparer letters = StringComparer.CurrentCultureIgnoreCase;
            switch (order)
            {
                case SettlerOrder.NameUp:
                    return settlers.OrderBy(nameOf, letters).ToList();
                case SettlerOrder.NameDown:
                    return settlers.OrderByDescending(nameOf, letters).ToList();
                case SettlerOrder.Job:
                    return settlers.OrderBy(jobOf, letters).ThenBy(nameOf, letters).ToList();
                default:
                    return settlers.ToList();
            }
        }

        /// <summary>The first press sorts from A, the second from Z, and the third goes back to the order of hiring.</summary>
        public static SettlerOrder AfterNamePressed(SettlerOrder order)
        {
            switch (order)
            {
                case SettlerOrder.NameUp:
                    return SettlerOrder.NameDown;
                case SettlerOrder.NameDown:
                    return SettlerOrder.Hired;
                default:
                    return SettlerOrder.NameUp;
            }
        }
    }
}
