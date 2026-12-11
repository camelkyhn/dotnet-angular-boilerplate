using System.Linq;
using Boilerplate.Middleware.Exceptions;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Boilerplate.WebAPI.Filters
{
    public class ModelValidationFilter : IActionFilter, IOrderedFilter
    {
        public int Order => int.MaxValue;

        public void OnActionExecuting(ActionExecutingContext context)
        {
            if (context.ModelState.IsValid)
            {
                return;
            }

            var fieldErrorDictionary = context.ModelState.Where(x => x.Value?.Errors.Count > 0)
                .ToDictionary(x => x.Key, x => x.Value.Errors.Select(e => e.ErrorMessage).Distinct().ToArray());
            throw new ModelValidationException(fieldErrorDictionary);
        }

        public void OnActionExecuted(ActionExecutedContext context)
        {
        }
    }
}