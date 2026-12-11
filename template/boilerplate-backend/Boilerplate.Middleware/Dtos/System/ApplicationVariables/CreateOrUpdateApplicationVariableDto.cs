using System.ComponentModel.DataAnnotations;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Constants;

namespace Boilerplate.Middleware.Dtos.System.ApplicationVariables
{
    public class CreateOrUpdateApplicationVariableDto : EntityDto<short?>
    {
        [Required(AllowEmptyStrings = true)]
        [StringLength(MaxLengths.GargantuanText)]
        public string Value { get; set; }
    }
}