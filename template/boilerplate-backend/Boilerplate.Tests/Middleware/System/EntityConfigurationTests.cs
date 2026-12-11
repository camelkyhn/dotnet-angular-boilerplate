using System.Linq;
using Boilerplate.Middleware.Constants;
using Boilerplate.Middleware.Entities.Identity;
using Boilerplate.Middleware.System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Middleware.System
{
    [TestClass]
    public sealed class EntityConfigurationTests
    {
        private static readonly string[] UserIgnoredProperties =
        [
            nameof(User.CreationTime),
            nameof(User.CreatorUser),
            nameof(User.CreatorUserId),
            nameof(User.LastModificationTime),
            nameof(User.LastModifierUser),
            nameof(User.LastModifierUserId),
            nameof(User.DeletionTime),
            nameof(User.DeleterUser),
            nameof(User.DeleterUserId),
            nameof(User.FullName),
            nameof(User.NormalizedUserName),
            nameof(User.PasswordHash),
            nameof(User.SecurityStamp),
            nameof(User.TwoFactorSecret),
            nameof(User.TwoFactorTimeStep)
        ];

        [TestMethod]
        public void TheUserIsTrackedWithoutItsSecretsAndAuditFields()
        {
            var trackableEntity = EntityConfiguration.FindTrackableEntity(nameof(User));

            Assert.AreEqual(typeof(User), trackableEntity.EntityType);
            Assert.AreEqual(Permissions.IdentityUserGet, trackableEntity.GetPermission);
            CollectionAssert.AreEquivalent(UserIgnoredProperties, trackableEntity.IgnoredProperties.ToList());
        }

        [TestMethod]
        public void AnEntityWithoutTheAttributeOrAMissingNameIsNotTracked()
        {
            Assert.IsNull(EntityConfiguration.FindTrackableEntity(nameof(Role)));
            Assert.IsNull(EntityConfiguration.FindTrackableEntity("Unknown"));
            Assert.IsNull(EntityConfiguration.FindTrackableEntity(null));
        }
    }
}