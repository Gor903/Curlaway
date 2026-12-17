using System;
using System.Collections.Generic;

namespace Curlaway.Core
{
    public static class StyleChoice
    {
        // The saved style when it still exists and is open; otherwise the first, so a bad save never breaks the look.
        public static int Resolve(IReadOnlyList<string> names, string chosen, Func<int, bool> isUnlocked)
        {
            if (names == null || names.Count == 0) throw new ArgumentException("The style catalog is empty.", nameof(names));
            if (isUnlocked == null) throw new ArgumentNullException(nameof(isUnlocked));
            if (string.IsNullOrEmpty(chosen)) return 0;
            for (int i = 0; i < names.Count; i++)
                if (string.Equals(names[i], chosen, StringComparison.Ordinal)) return isUnlocked(i) ? i : 0;
            return 0;
        }
    }
}
