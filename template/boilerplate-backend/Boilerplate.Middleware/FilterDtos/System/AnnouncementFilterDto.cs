using System.ComponentModel.DataAnnotations;
using Boilerplate.Middleware.Base.Filter;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Enums.System;

namespace Boilerplate.Middleware.FilterDtos.System
{
    public class AnnouncementFilterDto : FilterDto
    {
        [StringLength(MaxLengths.LargeText)]
        public string Text { get; set; }

        public AnnouncementStatus? Status { get; set; }
    }
}