using System.Linq;
using Boilerplate.Middleware.Exceptions;
using Boilerplate.Tests.Mocks.Components;
using Boilerplate.WebAPI.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.WebAPI.Filters
{
    [TestClass]
    public sealed class ModelValidationFilterTests
    {
        private static readonly string[] InvalidFields = ["Email", "Role.Name"];
        private static readonly string[] EmailErrors = ["EmailRule", "RequiredField"];
        private static readonly string[] RoleErrors = ["RoleNameTaken"];

        [TestMethod]
        public void OnActionExecutingLetsAValidRequestThrough()
        {
            new ModelValidationFilter().OnActionExecuting(MockFilterContexts.CreateActionExecutingContext(new ModelStateDictionary()));
        }

        [TestMethod]
        public void OnActionExecutingRejectsAnInvalidRequestWithItsFieldErrors()
        {
            var modelState = new ModelStateDictionary();
            modelState.AddModelError("Email", "EmailRule");
            modelState.AddModelError("Email", "RequiredField");
            modelState.AddModelError("Email", "EmailRule");
            modelState.AddModelError("Role.Name", "RoleNameTaken");
            modelState.SetModelValue("FirstName", "Mira", "Mira");

            var exception = Assert.ThrowsExactly<ModelValidationException>(() => new ModelValidationFilter().OnActionExecuting(MockFilterContexts.CreateActionExecutingContext(modelState)));

            CollectionAssert.AreEquivalent(InvalidFields, exception.FieldErrors.Keys.ToList());
            CollectionAssert.AreEqual(EmailErrors, exception.FieldErrors["Email"]);
            CollectionAssert.AreEqual(RoleErrors, exception.FieldErrors["Role.Name"]);
        }

        [TestMethod]
        public void TheFilterRunsAfterTheOtherActionFilters()
        {
            Assert.AreEqual(int.MaxValue, new ModelValidationFilter().Order);
        }

        [TestMethod]
        public void OnActionExecutedDoesNothing()
        {
            new ModelValidationFilter().OnActionExecuted(MockFilterContexts.CreateActionExecutedContext());
        }
    }
}