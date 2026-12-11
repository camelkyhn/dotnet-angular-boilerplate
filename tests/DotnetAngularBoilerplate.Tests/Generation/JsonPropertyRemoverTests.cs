using DotnetAngularBoilerplate.Generation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotnetAngularBoilerplate.Tests.Generation
{
    [TestClass]
    public sealed class JsonPropertyRemoverTests
    {
        [TestMethod]
        public void APropertyInTheMiddleIsRemovedWithItsComma()
        {
            const string json = "{\r\n  \"A\": 1,\r\n  \"B\": 2,\r\n  \"C\": 3\r\n}";

            Assert.AreEqual("{\r\n  \"A\": 1,\r\n  \"C\": 3\r\n}", JsonPropertyRemover.Remove(json, ["B"]));
        }

        [TestMethod]
        public void TheLastPropertyIsRemovedWithTheCommaBeforeIt()
        {
            const string json = "{\r\n  \"A\": 1,\r\n  \"B\": 2\r\n}";

            Assert.AreEqual("{\r\n  \"A\": 1\r\n}", JsonPropertyRemover.Remove(json, ["B"]));
        }

        [TestMethod]
        public void ANestedObjectIsRemovedByItsPath()
        {
            const string json = "{\n  \"Jobs\": {\n    \"Mail\": {\n      \"Interval\": \"1\"\n    },\n    \"Announcement\": {\n      \"Interval\": \"5\"\n    }\n  }\n}";

            Assert.AreEqual("{\n  \"Jobs\": {\n    \"Mail\": {\n      \"Interval\": \"1\"\n    }\n  }\n}", JsonPropertyRemover.Remove(json, ["Jobs.Announcement"]));
        }

        [TestMethod]
        public void AnEmptyNameInThePathMatchesAnEmptyKey()
        {
            const string json = "{\n\t\"packages\": {\n\t\t\"\": {\n\t\t\t\"dependencies\": {\n\t\t\t\t\"a\": \"1\",\n\t\t\t\t\"trix\": \"2\",\n\t\t\t\t\"z\": \"3\"\n\t\t\t}\n\t\t}\n\t}\n}";

            var result = JsonPropertyRemover.Remove(json, ["packages..dependencies.trix"]);

            Assert.AreEqual("{\n\t\"packages\": {\n\t\t\"\": {\n\t\t\t\"dependencies\": {\n\t\t\t\t\"a\": \"1\",\n\t\t\t\t\"z\": \"3\"\n\t\t\t}\n\t\t}\n\t}\n}", result);
        }

        [TestMethod]
        public void AMissingPropertyLeavesTheContentUnchangedAndKeepsTheByteOrderMark()
        {
            const string json = "﻿{\n  \"A\": \"ç\"\n}";

            Assert.AreEqual(json, JsonPropertyRemover.Remove(json, ["B", "A.C"]));
            Assert.AreEqual("﻿{\n}", JsonPropertyRemover.Remove(json, ["A"]));
        }
    }
}