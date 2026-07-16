using System.Collections.Generic;
using UnityEngine;

namespace Guishan.Brain.SceneSeed
{
    [CreateAssetMenu(fileName = "TagWhitelist", menuName = "Guishan/DesignConfig/TagWhitelist")]
    public class TagWhitelistAsset : ScriptableObject
    {
        public List<string> tags = new List<string>();
    }
}
