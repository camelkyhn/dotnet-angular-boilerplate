using Boilerplate.Middleware.Base.Dto;

namespace Boilerplate.Middleware.Dtos.System.ApplicationVariables
{
    public class GetApplicationVariableForViewDto : BaseViewDto
    {
        public ApplicationVariableDto ApplicationVariable { get; set; }
    }
}