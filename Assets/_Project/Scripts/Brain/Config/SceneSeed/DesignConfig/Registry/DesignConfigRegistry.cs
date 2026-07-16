namespace Guishan.Brain.SceneSeed
{
    public class DesignConfigRegistry : IDesignConfigRegistry
    {
        public ITagRegistry Tags { get; }
        public ISchemaRegistry Schema { get; }
        public IDesignTemplateRegistry Templates { get; }

        public DesignConfigRegistry(ITagRegistry tags, ISchemaRegistry schema, IDesignTemplateRegistry templates)
        {
            Tags = tags;
            Schema = schema;
            Templates = templates;
        }
    }
}
