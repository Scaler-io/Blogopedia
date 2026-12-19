using Gateway.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gateway.Api.Data.Configurations.Config;

public sealed class GatewayConfigStateConfiguration : IEntityTypeConfiguration<GatewayConfigState>
{
    public void Configure(EntityTypeBuilder<GatewayConfigState> builder)
    {
        builder.ToTable("config_state");
        builder.HasKey(state => state.Id);
        builder.Property(state => state.Id).ValueGeneratedNever();
        builder.HasData(new GatewayConfigState
        {
            Id = GatewayConfigState.SingletonId,
            Version = 0,
            UpdatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
        });
    }
}
