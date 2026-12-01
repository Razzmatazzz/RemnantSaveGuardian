using System.Text;

namespace RemnantSaveGuardian
{
    /// <summary>
    /// Turns location names into GameStrings keys. Kept free of other app code so the
    /// GameStringsGenerator tool can compile it too.
    /// </summary>
    public static class LocationKeys
    {
        /// <summary>
        /// The GameStrings key for a location's English display name: each word capitalized, with
        /// spaces and punctuation removed, e.g. "Tower of the Unseen" → "TowerOfTheUnseen" and
        /// "Dormant N'Erudian Facility" → "DormantNErudianFacility". A name that is already a key is
        /// returned unchanged.
        /// </summary>
        public static string FromName(string displayName)
        {
            var key = new StringBuilder(displayName.Length);
            var startOfWord = true;
            foreach (var c in displayName)
            {
                if (char.IsWhiteSpace(c) || c == '-')
                {
                    startOfWord = true;
                    continue;
                }
                if (char.IsAsciiLetterOrDigit(c))
                {
                    key.Append(startOfWord ? char.ToUpperInvariant(c) : c);
                }
                startOfWord = false;
            }
            return key.ToString();
        }
    }
}
