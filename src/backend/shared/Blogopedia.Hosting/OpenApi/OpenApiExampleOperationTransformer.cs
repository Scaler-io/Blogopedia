using System.Text.Json;
using System.Text.Json.Nodes;
using Blogopedia.Contracts.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace Blogopedia.Hosting;

internal sealed class OpenApiExampleOperationTransformer : IOpenApiOperationTransformer
{
    private static readonly JsonSerializerOptions DefaultJsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly IReadOnlyDictionary<int, Type> SharedErrorExamples = new Dictionary<int, Type>
    {
        [StatusCodes.Status400BadRequest] = typeof(BadRequestErrorExample),
        [StatusCodes.Status401Unauthorized] = typeof(UnauthorizedErrorExample),
        [StatusCodes.Status403Forbidden] = typeof(ForbiddenErrorExample),
        [StatusCodes.Status404NotFound] = typeof(NotFoundErrorExample),
        [StatusCodes.Status409Conflict] = typeof(ConflictErrorExample),
        [StatusCodes.Status422UnprocessableEntity] = typeof(ValidationFailedErrorExample),
        [StatusCodes.Status500InternalServerError] = typeof(InternalServerErrorExample)
    };

    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        var catalog = context.ApplicationServices.GetRequiredService<OpenApiExampleCatalog>();
        var jsonOptions = context.ApplicationServices
            .GetService<IOptions<Microsoft.AspNetCore.Http.Json.JsonOptions>>()?.Value.SerializerOptions ?? DefaultJsonOptions;
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;

        foreach (var requestExample in metadata.OfType<OpenApiRequestExampleAttribute>())
        {
            ApplyRequestExample(operation, catalog, jsonOptions, requestExample.ExampleType);
        }

        foreach (var responseExample in metadata.OfType<OpenApiResponseExampleAttribute>())
        {
            ApplyResponseExample(operation, catalog, jsonOptions, responseExample.StatusCode, responseExample.ExampleType);
        }

        ApplySharedErrorExamples(operation, catalog, jsonOptions, metadata);
        return Task.CompletedTask;
    }

    private static void ApplySharedErrorExamples(
        OpenApiOperation operation,
        OpenApiExampleCatalog catalog,
        JsonSerializerOptions jsonOptions,
        IList<object> metadata)
    {
        if (operation.Responses is null)
        {
            return;
        }

        var errorResponses = metadata
            .OfType<ProducesResponseTypeAttribute>()
            .Where(attribute => attribute.Type == typeof(ErrorResponse))
            .Select(attribute => attribute.StatusCode)
            .ToHashSet();

        foreach (var (statusCode, response) in operation.Responses)
        {
            if (!int.TryParse(statusCode, out var numericStatus))
            {
                continue;
            }

            if (!SharedErrorExamples.TryGetValue(numericStatus, out var exampleType))
            {
                continue;
            }

            if (errorResponses.Contains(numericStatus) || LooksLikeErrorResponse(response))
            {
                ApplyResponseExample(operation, catalog, jsonOptions, numericStatus, exampleType, overwrite: false);
            }
        }
    }

    private static bool LooksLikeErrorResponse(IOpenApiResponse response)
    {
        if (response.Content is null)
        {
            return false;
        }

        return response.Content.Values.Any(media =>
            media.Schema is OpenApiSchemaReference schemaReference
            && schemaReference.Reference.Id?.Contains(nameof(ErrorResponse), StringComparison.OrdinalIgnoreCase) == true);
    }

    private static void ApplyRequestExample(
        OpenApiOperation operation,
        OpenApiExampleCatalog catalog,
        JsonSerializerOptions jsonOptions,
        Type exampleType)
    {
        if (!TryCreateExampleNode(catalog, jsonOptions, exampleType, out var exampleNode, out var exampleName))
        {
            return;
        }

        if (operation.RequestBody is not OpenApiRequestBody requestBody)
        {
            requestBody = new OpenApiRequestBody();
            operation.RequestBody = requestBody;
        }

        requestBody.Content = ApplyMediaExample(requestBody.Content, exampleName, exampleNode);
    }

    private static void ApplyResponseExample(
        OpenApiOperation operation,
        OpenApiExampleCatalog catalog,
        JsonSerializerOptions jsonOptions,
        int statusCode,
        Type exampleType,
        bool overwrite = true)
    {
        if (!TryCreateExampleNode(catalog, jsonOptions, exampleType, out var exampleNode, out var exampleName))
        {
            return;
        }

        operation.Responses ??= [];
        var key = statusCode.ToString();
        if (!operation.Responses.TryGetValue(key, out var response) || response is not OpenApiResponse openApiResponse)
        {
            openApiResponse = new OpenApiResponse
            {
                Description = "Response example"
            };
            operation.Responses[key] = openApiResponse;
        }

        if (!overwrite && HasExample(openApiResponse.Content))
        {
            return;
        }

        openApiResponse.Content = ApplyMediaExample(openApiResponse.Content, exampleName, exampleNode);
    }

    private static IDictionary<string, OpenApiMediaType> ApplyMediaExample(
        IDictionary<string, OpenApiMediaType>? content,
        string exampleName,
        JsonNode exampleNode)
    {
        content ??= new Dictionary<string, OpenApiMediaType>(StringComparer.OrdinalIgnoreCase);
        if (!content.TryGetValue("application/json", out var mediaType))
        {
            mediaType = new OpenApiMediaType();
            content["application/json"] = mediaType;
        }

        mediaType.Example = exampleNode;
        mediaType.Examples ??= new Dictionary<string, Microsoft.OpenApi.IOpenApiExample>();
        mediaType.Examples[exampleName] = new OpenApiExample
        {
            Summary = exampleName,
            Value = exampleNode.DeepClone()
        };

        return content;
    }

    private static bool HasExample(IDictionary<string, OpenApiMediaType>? content)
    {
        return content?.Values.Any(media => media.Example is not null || media.Examples?.Count > 0) == true;
    }

    private static bool TryCreateExampleNode(
        OpenApiExampleCatalog catalog,
        JsonSerializerOptions jsonOptions,
        Type exampleType,
        out JsonNode exampleNode,
        out string exampleName)
    {
        exampleNode = null!;
        exampleName = exampleType.Name;

        if (!catalog.TryGet(exampleType, out var example))
        {
            return false;
        }

        exampleNode = JsonSerializer.SerializeToNode(example.GetExample(), example.ModelType, jsonOptions)
            ?? JsonValue.Create((string?)null)!;
        return true;
    }
}
