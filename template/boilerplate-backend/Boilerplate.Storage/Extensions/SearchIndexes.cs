#if GEO
using Boilerplate.Middleware.Entities.Geo;
#endif
using Boilerplate.Middleware.Entities.Identity;
using Microsoft.EntityFrameworkCore;

namespace Boilerplate.Storage.Extensions
{
    public static class SearchIndexes
    {
        public const string TrigramExtension = "pg_trgm";
        public const string TrigramMethod = "gin";
        public const string TrigramOperators = "gin_trgm_ops";

        public static void AddSearchIndexes(this ModelBuilder builder)
        {
            builder.HasPostgresExtension(TrigramExtension);

            builder.Entity<User>().Property(x => x.FullName).HasComputedColumnSql(@"""FirstName"" || ' ' || ""LastName""", stored: true);
            builder.Entity<User>().Property(x => x.NormalizedUserName).HasComputedColumnSql(@"lower(""UserName"")", stored: true);
            builder.Entity<User>().HasIndex(x => x.FullName, "IX_User_FullName_Trigram").HasMethod(TrigramMethod).HasOperators(TrigramOperators);

            builder.Entity<Permission>().HasIndex(x => x.Name, "IX_Permission_Name_Trigram").HasMethod(TrigramMethod).HasOperators(TrigramOperators);
            builder.Entity<Role>().HasIndex(x => x.Name, "IX_Role_Name_Trigram").HasMethod(TrigramMethod).HasOperators(TrigramOperators);
            builder.Entity<User>().HasIndex(x => x.UserName, "IX_User_UserName_Trigram").HasMethod(TrigramMethod).HasOperators(TrigramOperators);
            builder.Entity<User>().HasIndex(x => x.Email, "IX_User_Email_Trigram").HasMethod(TrigramMethod).HasOperators(TrigramOperators);

#if GEO
            builder.Entity<Country>().HasIndex(x => x.Name, "IX_Country_Name_Trigram").HasMethod(TrigramMethod).HasOperators(TrigramOperators);
            builder.Entity<State>().HasIndex(x => x.Name, "IX_State_Name_Trigram").HasMethod(TrigramMethod).HasOperators(TrigramOperators);
            builder.Entity<City>().HasIndex(x => x.Name, "IX_City_Name_Trigram").HasMethod(TrigramMethod).HasOperators(TrigramOperators);
#endif
        }
    }
}