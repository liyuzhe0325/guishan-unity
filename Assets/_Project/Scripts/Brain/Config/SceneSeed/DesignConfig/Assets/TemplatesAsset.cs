using System.Collections.Generic;
using UnityEngine;

namespace Guishan.Brain.SceneSeed
{
    [CreateAssetMenu(fileName = "Templates", menuName = "Guishan/DesignConfig/Templates")]
    public class TemplatesAsset : ScriptableObject
    {
        [SerializeReference]
        public List<TemplateBase> templates = new List<TemplateBase>();
    }
}
