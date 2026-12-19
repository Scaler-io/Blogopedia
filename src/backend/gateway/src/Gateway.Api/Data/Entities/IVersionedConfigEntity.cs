namespace Gateway.Api.Data.Entities;

public interface IVersionedConfigEntity
{
    long ConfigVersion { get; set; }

    DateTimeOffset CreatedAt { get; set; }

    string CreatedBy { get; set; }

    DateTimeOffset UpdatedAt { get; set; }

    string UpdatedBy { get; set; }
}
