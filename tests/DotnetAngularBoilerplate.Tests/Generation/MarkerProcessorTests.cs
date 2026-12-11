using System;
using DotnetAngularBoilerplate.Generation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotnetAngularBoilerplate.Tests.Generation
{
    [TestClass]
    public sealed class MarkerProcessorTests
    {
        private static readonly string[] KnownSymbols = ["GEO", "ANNOUNCEMENTS"];

        private static string Process(string content, params string[] enabledSymbols)
        {
            return new MarkerProcessor(KnownSymbols, enabledSymbols).Process(content, "file");
        }

        [TestMethod]
        public void AnEnabledBlockKeepsItsContentWithoutTheMarkers()
        {
            Assert.AreEqual("a\nb\nc\n", Process("a\n#if GEO\nb\n#endif\nc\n", "GEO"));
        }

        [TestMethod]
        public void ADisabledBlockIsRemoved()
        {
            Assert.AreEqual("a\nc\n", Process("a\n#if GEO\nb\n#endif\nc\n"));
        }

        [TestMethod]
        public void TheElseBranchIsUsedWhenTheSymbolIsDisabled()
        {
            const string content = "a\n#if GEO\nb\n#else\nc\n#endif\nd\n";

            Assert.AreEqual("a\nb\nd\n", Process(content, "GEO"));
            Assert.AreEqual("a\nc\nd\n", Process(content));
        }

        [TestMethod]
        [DataRow("\t// #if GEO\n\tb\n\t// #endif\n")]
        [DataRow("\t<!-- #if GEO -->\n\tb\n\t<!-- #endif -->\n")]
        [DataRow("  # #if GEO\n  b\n  # #endif\n")]
        public void EveryCommentStyleIsAMarker(string block)
        {
            Assert.AreEqual("a\nc\n", Process("a\n" + block + "c\n"));
        }

        [TestMethod]
        public void NestedBlocksAndNegationsAreEvaluated()
        {
            const string content = "#if GEO\na\n#if !ANNOUNCEMENTS\nb\n#endif\n#endif\nc\n";

            Assert.AreEqual("a\nb\nc\n", Process(content, "GEO"));
            Assert.AreEqual("a\nc\n", Process(content, "GEO", "ANNOUNCEMENTS"));
            Assert.AreEqual("c\n", Process(content));
        }

        [TestMethod]
        public void AnUnknownSymbolIsLeftForTheCompiler()
        {
            const string content = "#if DEBUG\na\n#else\nb\n#endif\n";

            Assert.AreEqual(content, Process(content));
        }

        [TestMethod]
        public void TheTemplateSymbolIsAlwaysRemoved()
        {
            Assert.AreEqual("a\n", Process("a\n<!-- #if TEMPLATE -->\nb\n<!-- #endif -->\n", "GEO", "ANNOUNCEMENTS"));
        }

        [TestMethod]
        public void TheBlankLinesAroundARemovedBlockAreJoined()
        {
            Assert.AreEqual("{\n    a\n\n    c\n}\n", Process("{\n    a\n\n#if GEO\n    b\n\n#endif\n    c\n}\n"));
            Assert.AreEqual("{\n    a\n}\n", Process("{\n    a\n\n#if GEO\n    b\n#endif\n}\n"));
            Assert.AreEqual("{\n    c\n}\n", Process("{\n#if GEO\n    b\n#endif\n\n    c\n}\n"));
        }

        [TestMethod]
        public void TheLineEndingsAndTheMissingFinalLineBreakArePreserved()
        {
            Assert.AreEqual("a\r\nc", Process("a\r\n#if GEO\r\nb\r\n#endif\r\nc"));
            Assert.AreEqual("a", Process("a\r\n#if GEO\r\nb\r\n#endif"));
        }

        [TestMethod]
        public void AnUnclosedOrUnmatchedMarkerFails()
        {
            Assert.ThrowsExactly<InvalidOperationException>(() => Process("#if GEO\na\n"));
            Assert.ThrowsExactly<InvalidOperationException>(() => Process("#if GEO\na\n#endif\n#endif\n"));
        }

        [TestMethod]
        [DataRow("#if GEO && ANNOUNCEMENTS\na\n#endif\n")]
        [DataRow("#if (GEO)\na\n#endif\n")]
        [DataRow("#if GEO || DEBUG\na\n#endif\n")]
        [DataRow("// #if GEO ||\na\n// #endif\n")]
        [DataRow("#if GEO\na\n#elif ANNOUNCEMENTS\nb\n#endif\n")]
        [DataRow("#if DEBUG\na\n#elif GEO\nb\n#endif\n")]
        public void AnUnsupportedModuleExpressionFails(string content)
        {
            Assert.ThrowsExactly<InvalidOperationException>(() => Process(content, "GEO"));
        }

        [TestMethod]
        public void AnElifOfUnknownSymbolsIsLeftForTheCompiler()
        {
            const string content = "#if DEBUG\na\n#elif TRACE\nb\n#else\nc\n#endif\n";

            Assert.AreEqual(content, Process(content));
        }
    }
}