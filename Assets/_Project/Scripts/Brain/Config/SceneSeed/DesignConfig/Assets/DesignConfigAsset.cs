using UnityEngine;

namespace Guishan.Brain.SceneSeed
{
    [CreateAssetMenu(fileName = "DesignConfig", menuName = "Guishan/DesignConfig/DesignConfigContainer")]
    public class DesignConfigAsset : ScriptableObject
    {
        [Header("Assets Sources")]
        public TagWhitelistAsset tagWhitelist;
        public PropDefinitionsAsset propDefinitions;
        public TemplatesAsset templates;

        public IDesignConfigRegistry CreateRegistry()
        {
            var tagList = tagWhitelist != null ? tagWhitelist.tags : null;
            var propList = propDefinitions != null ? propDefinitions.definitions : null;
            var templateList = templates != null ? templates.templates : null;

            var tagsReg = new TagRegistry(tagList);
            var schemaReg = new SchemaRegistry(propList);
            var templatesReg = new TemplateRegistry(templateList);

            return new DesignConfigRegistry(tagsReg, schemaReg, templatesReg);
        }
    }
}
