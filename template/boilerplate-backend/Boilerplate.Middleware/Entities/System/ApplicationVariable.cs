using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Boilerplate.Middleware.Attributes;
using Boilerplate.Middleware.Base.Entity;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.System;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Middleware.Entities.System
{
    [Table(nameof(ApplicationVariable), Schema = Areas.System)]
    [Index(nameof(Key), IsUnique = true)]
    [TrackableEntity(GetPermission = Permissions.SystemApplicationVariableGetList)]
    public class ApplicationVariable : AuditedEntity<short>
    {
        [Required]
        [StringLength(MaxLengths.SmallText, MinimumLength = MinLengths.SmallText)]
        public string Key { get; set; }

        [Required(AllowEmptyStrings = true)]
        [StringLength(MaxLengths.GargantuanText)]
        public string Value { get; set; }

        public VariableType Type { get; set; }

        public bool IsPublic { get; set; }

        [Required]
        public List<VariableValidator> ValidatorList { get; set; }
    }
}