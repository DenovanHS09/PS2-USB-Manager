using Microsoft.VisualStudio.TestTools.UnitTesting;
using PS2UsbManager.Core;
using System;
using System.IO;

namespace PS2UsbManager.Tests
{
    [TestClass]
    public class OplInstallPreflightTests
    {
        [TestMethod]
        public void MissingIsoReturnsFailureWithoutCreatingTarget()
        {
            string root = Temp();
            string target = Path.Combine(root, "not-created");
            try
            {
                var result = new OplInstallPreflight().Check(Path.Combine(root, "missing.iso"), target);
                Assert.IsFalse(result.SourceValid);
                Assert.IsFalse(Directory.Exists(target));
                Assert.IsFalse(result.CanInstall);
            }
            finally { Directory.Delete(root, true); }
        }

        [TestMethod]
        public void InvalidIsoIsRejectedAndSourceIsPreserved()
        {
            string root = Temp(), target = Path.Combine(root, "target"), iso = Path.Combine(root, "bad.iso");
            Directory.CreateDirectory(target);
            byte[] original = { 9, 8, 7, 6 };
            File.WriteAllBytes(iso, original);
            try
            {
                var result = new OplInstallPreflight().Check(iso, target);
                Assert.IsFalse(result.SourceValid);
                CollectionAssert.AreEqual(original, File.ReadAllBytes(iso));
                Assert.IsFalse(result.CanInstall);
            }
            finally { Directory.Delete(root, true); }
        }

        [TestMethod]
        public void MissingTargetIsReportedWithoutCreatingIt()
        {
            string root = Temp(), iso = Path.Combine(root, "bad.iso"), target = Path.Combine(root, "target");
            File.WriteAllBytes(iso, new byte[] { 1, 2, 3 });
            try
            {
                var result = new OplInstallPreflight().Check(iso, target);
                Assert.IsFalse(result.TargetAvailable);
                Assert.IsFalse(Directory.Exists(target));
            }
            finally { Directory.Delete(root, true); }
        }

        private static string Temp()
        {
            string path = Path.Combine(Path.GetTempPath(), "PS2Preflight-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }
    }
}