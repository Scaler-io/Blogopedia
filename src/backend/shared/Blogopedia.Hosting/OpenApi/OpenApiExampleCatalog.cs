using System.Reflection;

namespace Blogopedia.Hosting;

public sealed class OpenApiExampleCatalog
{
    private readonly object _gate = new();
    private readonly List<Assembly> _assemblies = [];
    private IReadOnlyDictionary<Type, IOpenApiExample>? _examples;

    public void AddAssembly(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        lock (_gate)
        {
            if (_assemblies.Any(existing => existing == assembly))
            {
                return;
            }

            _assemblies.Add(assembly);
            _examples = null;
        }
    }

    public bool TryGet(Type exampleType, out IOpenApiExample example)
    {
        var examples = GetExamples();
        return examples.TryGetValue(exampleType, out example!);
    }

    public IOpenApiExample? FindByModelType(Type modelType)
    {
        return GetExamples().Values.FirstOrDefault(example => example.ModelType == modelType);
    }

    private IReadOnlyDictionary<Type, IOpenApiExample> GetExamples()
    {
        lock (_gate)
        {
            return _examples ??= Scan(_assemblies);
        }
    }

    private static IReadOnlyDictionary<Type, IOpenApiExample> Scan(IEnumerable<Assembly> assemblies)
    {
        var examples = new Dictionary<Type, IOpenApiExample>();

        foreach (var assembly in assemblies)
        {
            foreach (var type in GetLoadableTypes(assembly))
            {
                if (type.IsAbstract || type.IsInterface || !typeof(IOpenApiExample).IsAssignableFrom(type))
                {
                    continue;
                }

                if (Activator.CreateInstance(type) is not IOpenApiExample example)
                {
                    continue;
                }

                examples[type] = example;
            }
        }

        return examples;
    }

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            return exception.Types.Where(type => type is not null)!;
        }
    }
}
