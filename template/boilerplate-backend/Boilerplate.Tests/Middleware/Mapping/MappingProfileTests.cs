using System;
using Boilerplate.Middleware.Dtos.Identity.Roles;
using Boilerplate.Middleware.Dtos.Identity.UserRoles;
using Boilerplate.Middleware.Dtos.Identity.Users;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.Mapping;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.Tests.Mocks.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Middleware.Mapping
{
    [TestClass]
    public sealed class MappingProfileTests
    {
        [TestMethod]
        public void TheApplicationMappingsAreValid()
        {
            var configuration = new MapperConfiguration();

            Assert.IsTrue(configuration.HasMap(typeof(Role), typeof(GetRoleForViewDto)));
            Assert.IsTrue(configuration.HasMap(typeof(CreateOrUpdateUserDto), typeof(User)));
        }

        [TestMethod]
        public void TheAuditorsUseTheCreatorWhenThereIsNoModifier()
        {
            var creator = new User { Id = MockUsers.AdminId, FirstName = "Admin", LastName = "User", UserName = "admin", Email = "admin@boilerplate.test", ImageFileRecordId = Guid.Empty };
            var role = new Role { Id = 1, Name = "Editor", CreatorUserId = creator.Id, CreatorUser = creator, CreationTime = MockClock.DaysAgo(3) };

            var view = MockMapper.Create().Map<GetRoleForViewDto>(role);

            Assert.AreEqual("Editor", view.Role.Name);
            Assert.AreEqual("Admin User", view.Creator.FullName);
            Assert.AreEqual(Guid.Empty, view.Creator.ImageFileRecordId);
            Assert.AreEqual(creator.Id, view.LastModifier.Id);
            Assert.AreEqual("Admin User", view.LastModifier.FullName);
            Assert.AreEqual(MockClock.DaysAgo(3), view.LastModifier.AuditedTime);
            Assert.IsTrue(view.IsCreatedByCurrentUser);
        }

        [TestMethod]
        public void TheAuditorsUseTheModifierAndTheCurrentUserOfTheSession()
        {
            var creator = new User { Id = MockUsers.AdminId, FirstName = "Admin", LastName = "User" };
            var modifier = new User { Id = MockUsers.MemberId, FirstName = "Mira", LastName = "Member" };
            var role = new Role { Id = 2, Name = "Reviewer", CreatorUserId = creator.Id, CreatorUser = creator, LastModifierUserId = modifier.Id, LastModifierUser = modifier, LastModificationTime = MockClock.DaysAgo(1) };

            var view = MockMapper.Create(MockAppSession.Create(MockUsers.MemberId)).Map<GetRoleForViewDto>(role);

            Assert.AreEqual("Reviewer", view.Role.Name);
            Assert.AreEqual("Mira Member", view.LastModifier.FullName);
            Assert.AreEqual(MockClock.DaysAgo(1), view.LastModifier.AuditedTime);
            Assert.IsFalse(view.IsCreatedByCurrentUser);
        }

        [TestMethod]
        public void TheUserRoleViewCarriesTheUserAndTheRole()
        {
            var userRole = new UserRole
            {
                Id = 10, UserId = 2, RoleId = 3,
                User = new User { FirstName = "Mira", LastName = "Member", UserName = "mira", Email = "mira@boilerplate.test", ImageFileRecordId = Guid.Empty },
                Role = new Role { Name = "Ranger" }
            };

            var view = MockMapper.Create().Map<GetUserRoleForViewDto>(userRole);

            Assert.AreEqual(10, view.UserRole.Id);
            Assert.AreEqual("Mira", view.UserFirstName);
            Assert.AreEqual("mira@boilerplate.test", view.UserEmail);
            Assert.AreEqual(Guid.Empty, view.UserImageFileRecordId);
            Assert.AreEqual("Ranger", view.RoleName);
            Assert.IsNull(view.Creator.FullName);
        }

        [TestMethod]
        public void TheUserFormKeepsThePasswordAndTheLockoutOutOfTheUser()
        {
            var user = MockMapper.Create().Map<User>(new CreateOrUpdateUserDto { FirstName = "Bilbo", Password = "Secret123!", IsLockoutCleared = true });

            Assert.AreEqual("Bilbo", user.FirstName);
            Assert.IsNull(user.PasswordHash);
        }
    }
}