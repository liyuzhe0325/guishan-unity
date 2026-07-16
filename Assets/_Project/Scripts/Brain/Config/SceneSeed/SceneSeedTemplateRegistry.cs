using System;
using System.Collections.Generic;

namespace Guishan.Brain.SceneSeed
{
    public interface ITemplateRegistry
    {
        bool Contains(string templateId);
        bool TryGetTemplate(string templateId, out TemplateBase template);
    }

    public class SceneSeedTemplateRegistry : ITemplateRegistry
    {
        private readonly Dictionary<string, TemplateBase> _templates = new Dictionary<string, TemplateBase>(StringComparer.OrdinalIgnoreCase);

        private SceneSeedTemplateRegistry() {}

        public static SceneSeedTemplateRegistry FromAsset(SceneSeedAsset asset)
        {
            var registry = new SceneSeedTemplateRegistry();
            if (asset == null) return registry;

            if (asset.object_templates != null)
            {
                foreach (var t in asset.object_templates)
                {
                    if (t != null && !string.IsNullOrEmpty(t.template_id))
                    {
                        registry._templates[t.template_id] = t;
                    }
                }
            }

            if (asset.character_templates != null)
            {
                foreach (var t in asset.character_templates)
                {
                    if (t != null && !string.IsNullOrEmpty(t.template_id))
                    {
                        registry._templates[t.template_id] = t;
                    }
                }
            }

            if (asset.location_templates != null)
            {
                foreach (var t in asset.location_templates)
                {
                    if (t != null && !string.IsNullOrEmpty(t.template_id))
                    {
                        registry._templates[t.template_id] = t;
                    }
                }
            }

            if (asset.structure_templates != null)
            {
                foreach (var t in asset.structure_templates)
                {
                    if (t != null && !string.IsNullOrEmpty(t.template_id))
                    {
                        registry._templates[t.template_id] = t;
                    }
                }
            }

            return registry;
        }

        public bool Contains(string templateId)
        {
            if (string.IsNullOrEmpty(templateId)) return false;
            return _templates.ContainsKey(templateId);
        }

        public bool TryGetTemplate(string templateId, out TemplateBase template)
        {
            template = null;
            if (string.IsNullOrEmpty(templateId)) return false;
            return _templates.TryGetValue(templateId, out template);
        }
    }
}
