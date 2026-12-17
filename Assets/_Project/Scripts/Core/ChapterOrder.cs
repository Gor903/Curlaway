using System;
using System.Collections.Generic;

namespace Curlaway.Core
{
    public static class ChapterOrder
    {
        // Ascending difficulty with a breather after every hardRun levels; returns indices into scores.
        // Breathers are the even-ranked easiest levels, so each one is no harder than the level before it.
        public static int[] Arrange(IList<double> scores, int hardRun)
        {
            if (scores == null) throw new ArgumentNullException(nameof(scores));
            if (hardRun < 1) throw new ArgumentException("hardRun must be at least 1.");

            int n = scores.Count;
            var sorted = new int[n];
            for (int i = 0; i < n; i++) sorted[i] = i;
            // Stable on ties so the same scores always give the same order.
            Array.Sort(sorted, (a, b) => scores[a] != scores[b] ? scores[a].CompareTo(scores[b]) : a.CompareTo(b));

            int breathers = n / (hardRun + 1);
            var easy = new List<int>(breathers);
            var main = new List<int>(n);
            for (int r = 0; r < n; r++)
            {
                if (r % 2 == 0 && easy.Count < breathers) easy.Add(sorted[r]);
                else main.Add(sorted[r]);
            }

            var result = new List<int>(n);
            int e = 0;
            for (int m = 0; m < main.Count; m++)
            {
                result.Add(main[m]);
                if ((m + 1) % hardRun == 0 && e < easy.Count) result.Add(easy[e++]);
            }
            while (e < easy.Count) result.Add(easy[e++]);
            return result.ToArray();
        }
    }
}
