using System.Collections.Generic;
using System.Linq;
using Boilerplate.Middleware.Constants;
using Microsoft.AspNetCore.Http;

namespace Boilerplate.Middleware.Exceptions
{
    public class ModelValidationException : BusinessException
    {
        public ModelValidationException(IReadOnlyDictionary<string, string[]> fieldErrors) : base(Errors.Validation, "Invalid fields: " + string.Join(", ", fieldErrors.Keys), StatusCodes.Status400BadRequest)
        {
            FieldErrors = fieldErrors;
        }

        public ModelValidationException(string field, string messageKey) : this(new Dictionary<string, string[]> { [field] = [messageKey] })
        {
        }

        public IReadOnlyDictionary<string, string[]> FieldErrors { get; }

        public ModelValidationException WithFieldPrefix(string prefix)
        {
            return new ModelValidationException(FieldErrors.ToDictionary(x => prefix + "." + x.Key, x => x.Value));
        }
    }
}