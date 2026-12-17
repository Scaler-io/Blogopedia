namespace Blogopedia.Hosting;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class OpenApiResponseExampleAttribute : Attribute
{
    public OpenApiResponseExampleAttribute(int statusCode, Type exampleType)
    {
        StatusCode = statusCode;
        ExampleType = exampleType;
    }

    public int StatusCode { get; }

    public Type ExampleType { get; }
}
