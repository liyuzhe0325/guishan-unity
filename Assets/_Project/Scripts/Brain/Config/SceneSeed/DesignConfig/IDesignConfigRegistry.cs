namespace Guishan.Brain.SceneSeed
{
    public interface IDesignConfigRegistry
    {
        ITagRegistry Tags { get; }
        ISchemaRegistry Schema { get; }
        IDesignTemplateRegistry Templates { get; }
    }

    public interface ITagRegistry
    {
        bool IsValidTag(string tag);
        bool IsForbidden(string tag);
        bool IsLegacyTag(string tag);
    }

    public interface ISchemaRegistry
    {
        PropDefinition GetNumericDef(string key);
        PropDefinition GetStringDef(string key);
        bool IsApplicable(string key, string nodeType, PropKind kind);
        object GetDefaultValue(string key, PropKind kind);
        bool IsRequired(string key, PropKind kind, string nodeType);
    }

    public interface IDesignTemplateRegistry
    {
        TemplateBase Get(string templateId);
        ExpandedNode Merge(string templateId, SceneSeedNode node);
    }
}
