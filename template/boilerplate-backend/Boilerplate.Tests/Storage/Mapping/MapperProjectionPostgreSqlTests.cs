#if GEO
using System;
#endif
using System.Linq;
using System.Threading.Tasks;
#if GEO
using Boilerplate.Middleware.Dtos.Geo.Addresses;
#endif
#if GEO
using Boilerplate.Middleware.Dtos.Geo.Cities;
#endif
#if GEO
using Boilerplate.Middleware.Dtos.Geo.Countries;
#endif
#if GEO
using Boilerplate.Middleware.Dtos.Geo.States;
#endif
using Boilerplate.Middleware.Dtos.Identity.Permissions;
using Boilerplate.Middleware.Dtos.Identity.RolePermissions;
using Boilerplate.Middleware.Dtos.Identity.Roles;
using Boilerplate.Middleware.Dtos.Identity.UserRoles;
using Boilerplate.Middleware.Dtos.Identity.Users;
#if GEO
using Boilerplate.Middleware.Entities.Geo;
#endif
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Mapping;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Storage.Mapping
{
    [TestClass]
    [TestCategory(AssemblySetup.PostgreSqlCategory)]
    public sealed class MapperProjectionPostgreSqlTests : PostgreSqlRepositoryTestBase
    {
        private Mapper _mapper;

        [TestInitialize]
        public void InitializeMapper()
        {
            Session.UserId = MockUsers.AdminId;
            _mapper = MockMapper.Create(Session);
        }

        [TestMethod]
        public async Task TheIdentityViewProjectionsAreTranslatedToSql()
        {
            var permissions = await _mapper.ProjectTo<Permission, GetPermissionForViewDto>(Context.Permissions).ToListAsync();
            var roles = await _mapper.ProjectTo<Role, GetRoleForViewDto>(Context.Roles).ToListAsync();
            var rolePermissions = await _mapper.ProjectTo<RolePermission, GetRolePermissionForViewDto>(Context.RolePermissions).ToListAsync();
            var users = await _mapper.ProjectTo<User, GetUserForViewDto>(Context.Users).ToListAsync();
            var userRoles = await _mapper.ProjectTo<UserRole, GetUserRoleForViewDto>(Context.UserRoles).ToListAsync();

            var permissionCount = await Context.Permissions.CountAsync();
            Assert.AreEqual(permissionCount, permissions.Count);
            Assert.AreEqual(MockRoles.AdminName, roles.Single(x => x.Role.Id == MockRoles.AdminId).Role.Name);
            Assert.IsTrue(rolePermissions.All(x => x.RoleName != null && x.PermissionName != null));
            Assert.AreEqual(MockUsers.AdminEmail, users.Single(x => x.User.Id == MockUsers.AdminId).User.Email);
            Assert.IsTrue(userRoles.All(x => x.UserEmail != null && x.RoleName != null));
        }

        [TestMethod]
        public void TheRoleViewProjectionIsASingleQueryWithoutUnmappedColumns()
        {
            var sql = _mapper.ProjectTo<Role, GetRoleForViewDto>(Context.Roles).ToQueryString();

            StringAssert.Contains(sql, "LEFT JOIN");
            Assert.DoesNotContain("PasswordHash", sql);
            Assert.DoesNotContain("SecurityStamp", sql);
        }

        [TestMethod]
        public async Task TheAuditorsAreProjectedWithTheCreatorFallback()
        {
            var role = await _mapper.ProjectTo<Role, GetRoleForViewDto>(Context.Roles.Where(x => x.Id == MockRoles.AdminId)).SingleAsync();

            Assert.AreEqual(MockUsers.AdminId, role.Creator.Id);
            Assert.AreEqual("Admin User", role.Creator.FullName);
            Assert.AreEqual(MockUsers.AdminId, role.LastModifier.Id);
            Assert.AreEqual(role.Creator.AuditedTime, role.LastModifier.AuditedTime);
        }

        [TestMethod]
        public async Task TheCurrentUserIsReadFromTheSessionForEveryQuery()
        {
            var query = Context.Roles.Where(x => x.Id == MockRoles.AdminId);

            var createdByAdmin = await _mapper.ProjectTo<Role, GetRoleForViewDto>(query).SingleAsync();
            Session.UserId = MockUsers.MemberId;
            var createdByMember = await _mapper.ProjectTo<Role, GetRoleForViewDto>(query).SingleAsync();
            Session.UserId = null;
            var anonymous = await _mapper.ProjectTo<Role, GetRoleForViewDto>(query).SingleAsync();

            Assert.IsTrue(createdByAdmin.IsCreatedByCurrentUser);
            Assert.IsFalse(createdByMember.IsCreatedByCurrentUser);
            Assert.IsFalse(anonymous.IsCreatedByCurrentUser);
        }

        [TestMethod]
        public void TheCurrentUserIsSentAsAQueryParameter()
        {
            var sql = _mapper.ProjectTo<Role, GetRoleForViewDto>(Context.Roles).ToQueryString();

            Assert.DoesNotContain($"= {MockUsers.AdminId}", sql);
            StringAssert.Contains(sql, "@CurrentUserId");
        }

#if GEO
        [TestMethod]
        public async Task TheGeoViewProjectionsAreTranslatedToSql()
        {
            var now = DateTime.UtcNow;
            var turkey = new Country { Name = "qa-Turkey", Code = "QT", CreationTime = now, CreatorUserId = MockUsers.AdminId };
            var monaco = new Country { Name = "qa-Monaco", Code = "QM", CreationTime = now };
            Context.Countries.AddRange(turkey, monaco);
            await Context.SaveChangesAsync();
            var istanbul = new State { Name = "qa-Istanbul", Code = "34", CountryId = turkey.Id, CreationTime = now };
            Context.States.Add(istanbul);
            await Context.SaveChangesAsync();
            var kadikoy = new City { Name = "qa-Kadikoy", StateId = istanbul.Id, CountryId = turkey.Id, CreationTime = now };
            var monacoCity = new City { Name = "qa-Monaco", CountryId = monaco.Id, CreationTime = now };
            Context.Cities.AddRange(kadikoy, monacoCity);
            await Context.SaveChangesAsync();
            Context.Addresses.AddRange(
                new Address { FirstLine = "qa-First line", CityId = kadikoy.Id, CreationTime = now },
                new Address { FirstLine = "qa-Second line", CityId = monacoCity.Id, CreationTime = now });
            await Context.SaveChangesAsync();
            Context.ChangeTracker.Clear();

            var countries = await _mapper.ProjectTo<Country, GetCountryForViewDto>(Context.Countries).ToListAsync();
            var states = await _mapper.ProjectTo<State, GetStateForViewDto>(Context.States).ToListAsync();
            var cities = await _mapper.ProjectTo<City, GetCityForViewDto>(Context.Cities).ToListAsync();
            var addresses = await _mapper.ProjectTo<Address, GetAddressForViewDto>(Context.Addresses).ToListAsync();

            Assert.IsTrue(countries.Single(x => x.Country.Id == turkey.Id).IsCreatedByCurrentUser);
            Assert.IsNull(countries.Single(x => x.Country.Id == monaco.Id).Creator.FullName);
            Assert.AreEqual("qa-Turkey", states.Single().CountryName);
            Assert.AreEqual("qa-Istanbul", cities.Single(x => x.City.Id == kadikoy.Id).StateName);
            Assert.IsNull(cities.Single(x => x.City.Id == monacoCity.Id).StateName);
            var kadikoyAddress = addresses.Single(x => x.CityName == "qa-Kadikoy");
            Assert.AreEqual(istanbul.Id, kadikoyAddress.StateId);
            Assert.AreEqual(turkey.Id, kadikoyAddress.CountryId);
            Assert.AreEqual("qa-Turkey", kadikoyAddress.CountryName);
            Assert.IsNull(addresses.Single(x => x.CityName == "qa-Monaco").StateName);
        }
#endif
    }
}