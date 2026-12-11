using Boilerplate.Middleware.Enums.System;

namespace Boilerplate.Middleware.Dtos.System.Realtime
{
    public class EntityChangeDto<TKey>
    {
        public TKey EntityId { get; set; }
        public EntityChangeAction Action { get; set; }
    }
}