using System;
using System.ComponentModel.DataAnnotations;
using Boilerplate.Middleware.Base.Filter;
using Boilerplate.Middleware.Constants;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Boilerplate.Middleware.FilterDtos.Identity
{
    public class UserImpersonationFilterDto : FilterDto
    {
        [StringLength(MaxLengths.LargeText)]
        public string Text { get; set; }

        public bool? IsActive { get; set; }

        [BindNever]
        public DateTime Now { get; set; }
    }
}