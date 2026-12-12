using System;
using System.IO;
using System.Text;
using DotnetAngularBoilerplate.Commands;
using DotnetAngularBoilerplate.Scaffolding;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotnetAngularBoilerplate.Tests.Scaffolding
{
    [TestClass]
    public sealed class FileChangeSetTests
    {
        private string _path;

        [TestInitialize]
        public void Initialize()
        {
            _path = Path.Combine(Path.GetTempPath(), "dab-change-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_path);
        }

        [TestCleanup]
        public void Cleanup()
        {
            Directory.Delete(_path, true);
        }

        [TestMethod]
        public void NothingIsWrittenBeforeTheCommit()
        {
            var existingPath = Path.Combine(_path, "existing.txt");
            File.WriteAllText(existingPath, "a\r\nb");
            var changeSet = new FileChangeSet();

            changeSet.WriteNew(Path.Combine(_path, "new", "file.txt"), "x\ny\n", "\r\n");
            var file = changeSet.Read(existingPath);
            file.Content += "\nc";
            file.Save();

            Assert.IsFalse(Directory.Exists(Path.Combine(_path, "new")));
            Assert.AreEqual("a\r\nb", File.ReadAllText(existingPath));
            Assert.AreEqual("a\nb\nc", changeSet.Read(existingPath).Content);
            Assert.IsTrue(changeSet.Exists(Path.Combine(_path, "new", "file.txt")));

            changeSet.Commit();

            Assert.AreEqual("x\r\ny", File.ReadAllText(Path.Combine(_path, "new", "file.txt")));
            Assert.AreEqual("a\r\nb\r\nc", File.ReadAllText(existingPath));
            CollectionAssert.AreEqual(new[] { Path.Combine(_path, "new", "file.txt") }, (System.Collections.ICollection)changeSet.NewPathList);
        }

        [TestMethod]
        public void AFileThatExistsOrIsAlreadyStagedIsNotCreatedAgain()
        {
            var changeSet = new FileChangeSet();
            File.WriteAllText(Path.Combine(_path, "existing.txt"), "a");
            changeSet.WriteNew(Path.Combine(_path, "new.txt"), "x", "\n");

            Assert.ThrowsExactly<CommandException>(() => changeSet.WriteNew(Path.Combine(_path, "existing.txt"), "x", "\n"));
            Assert.ThrowsExactly<CommandException>(() => changeSet.WriteNew(Path.Combine(_path, "new.txt"), "x", "\n"));
        }

        [TestMethod]
        public void AFailedCommitRestoresTheFilesAndRemovesTheNewFolders()
        {
            var existingPath = Path.Combine(_path, "existing.txt");
            var blockingPath = Path.Combine(_path, "blocking");
            File.WriteAllText(existingPath, "a");
            File.WriteAllText(blockingPath, "b");
            var changeSet = new FileChangeSet();
            changeSet.Stage(existingPath, Encoding.UTF8.GetBytes("changed"));
            changeSet.WriteNew(Path.Combine(_path, "new", "deep", "file.txt"), "x", "\n");
            changeSet.WriteNew(Path.Combine(blockingPath, "file.txt"), "x", "\n");

            Assert.Throws<IOException>(changeSet.Commit);

            Assert.AreEqual("a", File.ReadAllText(existingPath));
            Assert.AreEqual("b", File.ReadAllText(blockingPath));
            Assert.IsFalse(Directory.Exists(Path.Combine(_path, "new")));
        }

        [TestMethod]
        public void AnExistingFileThatCanNotBeWrittenStillLetsTheNewFoldersBeRemoved()
        {
            var readOnlyPath = Path.Combine(_path, "read-only.txt");
            File.WriteAllText(readOnlyPath, "a");
            File.SetAttributes(readOnlyPath, FileAttributes.ReadOnly);
            var changeSet = new FileChangeSet();
            changeSet.WriteNew(Path.Combine(_path, "new", "deep", "file.txt"), "x", "\n");
            changeSet.Stage(readOnlyPath, Encoding.UTF8.GetBytes("changed"));

            try
            {
                Assert.Throws<UnauthorizedAccessException>(changeSet.Commit);

                Assert.AreEqual("a", File.ReadAllText(readOnlyPath));
                Assert.IsFalse(Directory.Exists(Path.Combine(_path, "new")));
            }
            finally
            {
                File.SetAttributes(readOnlyPath, FileAttributes.Normal);
            }
        }
    }
}