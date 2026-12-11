using System;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Enums.System;

namespace Boilerplate.Middleware.Dtos.System.EntityHistoryRecords
{
    public class EntityHistoryRecordDto : EntityDto<long>
    {
        public string EntityId { get; set; }
        public string EntityName { get; set; }
        public EntityChangeAction EntityChangeAction { get; set; }
        public string EntityPropertyChangeDictionary { get; set; }
        public int? UserId { get; set; }
        public DateTime DateTime { get; set; }
    }
}