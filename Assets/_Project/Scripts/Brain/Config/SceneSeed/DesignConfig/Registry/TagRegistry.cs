using System;
using System.Collections.Generic;

namespace Guishan.Brain.SceneSeed
{
    public class TagRegistry : ITagRegistry
    {
        private readonly HashSet<string> _whitelist = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private static readonly HashSet<string> LegacyTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "indoor", "outdoor", "location", "road", "fire", "food", "tree"
        };

        public TagRegistry(IEnumerable<string> whitelistedTags)
        {
            if (whitelistedTags != null)
            {
                foreach (var tag in whitelistedTags)
                {
                    _whitelist.Add(tag);
                }
            }
        }

        public bool IsValidTag(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return false;
            if (IsForbidden(tag)) return false;
            if (IsLegacyTag(tag)) return true;
            return _whitelist.Contains(tag);
        }

        public bool IsForbidden(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return false;
            return tag.StartsWith("can_", StringComparison.OrdinalIgnoreCase);
        }

        public bool IsLegacyTag(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return false;
            return LegacyTags.Contains(tag);
        }
    }
}
