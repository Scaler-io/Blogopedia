using System.Text.Json;
using Gateway.Api.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gateway.Api.Data;

public static class JsonColumnExtensions
{
    public static PropertyBuilder<T> HasJsonColumn<T>(this PropertyBuilder<T> property)
    {
        property
            .HasColumnType("jsonb")
            .HasConversion(
                value => Serialize(value),
                json => Deserialize<T>(json),
                new ValueComparer<T>(
                    (left, right) => Serialize(left) == Serialize(right),
                    value => Serialize(value).GetHashCode(StringComparison.Ordinal),
                    value => Deserialize<T>(Serialize(value))));
        return property;
    }

    private static string Serialize<T>(T value) => JsonSerializer.Serialize(value, GatewayJson.Options);

    private static T Deserialize<T>(string json) => JsonSerializer.Deserialize<T>(json, GatewayJson.Options)!;
}
