using UnityEngine;

namespace RyfylkiQualityOfLife.Common
{
    internal static class TimeText
    {
        private const int SecondsPerMinute = 60;
        private const int MinutesPerHour = 60;

        public static string Format(double seconds)
        {
            int total = Mathf.Max(0, Mathf.CeilToInt((float)seconds));
            int minutes = total / SecondsPerMinute;
            if (minutes >= MinutesPerHour)
            {
                return $"{minutes / MinutesPerHour} h {minutes % MinutesPerHour} min";
            }

            return minutes > 0 ? $"{minutes} min {total % SecondsPerMinute} s" : $"{total} s";
        }
    }
}
