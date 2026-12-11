using System.Collections.Generic;
using Boilerplate.Middleware.Base.Dto;
using Boilerplate.Middleware.Enums.System;
using Boilerplate.Middleware.System;

namespace Boilerplate.Middleware.Dtos.System.ApplicationVariables
{
    public class ApplicationVariableDto : EntityDto<short>
    {
        public string Key { get; set; }
        public string Value { get; set; }
        public VariableType Type { get; set; }
        public bool IsPublic { get; set; }
        public List<VariableValidator> ValidatorList { get; set; }
    }
}