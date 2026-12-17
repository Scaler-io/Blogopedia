namespace Blogopedia.Hosting;

public interface IOpenApiExample
{
    Type ModelType { get; }

    object GetExample();
}

public interface IOpenApiExample<T> : IOpenApiExample
{
    new T GetExample();

    Type IOpenApiExample.ModelType => typeof(T);

    object IOpenApiExample.GetExample() => GetExample()!;
}
