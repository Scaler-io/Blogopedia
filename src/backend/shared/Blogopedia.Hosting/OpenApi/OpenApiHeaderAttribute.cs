namespace Blogopedia.Hosting;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class OpenApiHeaderAttribute : Attribute
{
    public OpenApiHeaderAttribute(string name, string description = "", bool required = false)
    {
        Name = name;
        Description = description;
        Required = required;
    }

    public string Name { get; }

    public string Description { get; }

    public bool Required { get; }
}
