using Boilerplate.Middleware.Constants;
using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Boilerplate.Middleware.Base.Filter
{
    public class FilterDto
    {
        public int PageSize
        {
            get => IsAllData ? PageSizes.MaximumAllData : field <= 0 ? PageSizes.Default : field;
            set => field = value <= 0 ? PageSizes.Default : Math.Min(value, PageSizes.Maximum);
        }

        public int PageNumber
        {
            get => field <= 0 ? 1 : field;
            set => field = value <= 0 ? 1 : value;
        }

        [BindNever]
        public int TotalCount { get; set; }

        public bool IsAllData { get; set; }

        public DateTime? CreatedBeforeDate { get; set; }

        public DateTime? CreatedAfterDate { get; set; }

        [StringLength(MaxLengths.LargeText)]
        public string CreatorUserEmail { get; set; }

        public DateTime? ModifiedBeforeDate { get; set; }

        public DateTime? ModifiedAfterDate { get; set; }

        [StringLength(MaxLengths.LargeText)]
        public string ModifierUserEmail { get; set; }

        public bool? IsDeleted { get; set; }

        public string SortBy { get; set; }
    }
}
