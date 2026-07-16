using System.Collections.Generic;
using UnityEngine;

namespace Guishan.Brain.SceneSeed
{
    [CreateAssetMenu(fileName = "PropDefinitions", menuName = "Guishan/DesignConfig/PropDefinitions")]
    public class PropDefinitionsAsset : ScriptableObject
    {
        public List<PropDefinition> definitions = new List<PropDefinition>();
    }
}
