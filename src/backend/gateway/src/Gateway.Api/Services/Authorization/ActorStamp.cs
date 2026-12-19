using Gateway.Api.Data.Entities;

namespace Gateway.Api.Services.Authorization;

public static class ActorStamp
{
    public static void Created(IVersionedConfigEntity entity, ICurrentActor actor, DateTimeOffset now)
    {
        entity.CreatedAt = now;
        entity.CreatedBy = actor.Name;
        Updated(entity, actor, now);
    }

    public static void Updated(IVersionedConfigEntity entity, ICurrentActor actor, DateTimeOffset now)
    {
        entity.UpdatedAt = now;
        entity.UpdatedBy = actor.Name;
    }
}
