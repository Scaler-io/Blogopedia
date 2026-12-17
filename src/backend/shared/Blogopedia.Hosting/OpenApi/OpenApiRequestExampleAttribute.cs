namespace Blogopedia.Hosting;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class OpenApiRequestExampleAttribute : Attribute
{
    public OpenApiRequestExampleAttribute(Type exampleType)
    {
        ExampleType = exampleType;
    }

    public Type ExampleType { get; }
}
