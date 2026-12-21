using Microsoft.VisualStudio.TestTools.UnitTesting;
using PS2UsbManager.Core;
using System;
using System.IO;
using System.Linq;
namespace PS2UsbManager.Tests
{
 [TestClass] public class OplUsbLayoutInspectorTests
 {
  [TestMethod] public void RejectsMissingRoot(){Assert.ThrowsException<DirectoryNotFoundException>(()=>new OplUsbLayoutInspector().Inspect(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"))));}
  [TestMethod] public void ReportsKnownAndOptionalFoldersWithoutWriting(){string root=CreateTempDirectory();try{Directory.CreateDirectory(Path.Combine(root,"DVD"));Directory.CreateDirectory(Path.Combine(root,"ART"));var r=new OplUsbLayoutInspector().Inspect(root);Assert.IsTrue(r.Items.Any(x=>x.Name=="DVD"&&x.Status=="Encontrada"));Assert.IsTrue(r.Items.Any(x=>x.Name=="CD"&&x.Status=="No encontrada"));Assert.IsTrue(r.Items.Any(x=>x.Name=="ART"&&x.Status=="Encontrada"));Assert.IsFalse(File.Exists(Path.Combine(root,"ul.cfg")));Assert.IsTrue(Directory.Exists(Path.Combine(root,"DVD")));}finally{Directory.Delete(root,true);}}
  [TestMethod] public void ReportsUlConfigButDoesNotInterpretOrChangeIt(){string root=CreateTempDirectory();try{byte[] b={1,2,3,4,5};string p=Path.Combine(root,"ul.cfg");File.WriteAllBytes(p,b);var r=new OplUsbLayoutInspector().Inspect(root);CollectionAssert.AreEqual(b,File.ReadAllBytes(p));Assert.IsTrue(r.HasUlConfig);Assert.AreEqual(5L,r.UlConfigLength);Assert.IsTrue(r.Items.Any(x=>x.Name=="ul.cfg"&&x.Status.Contains("solo lectura")));Assert.AreEqual(5,r.UlConfigTrailingBytes);}finally{Directory.Delete(root,true);}}
  [TestMethod] public void DetectsUsbExtremeNamedFilesWithoutAssumingTheirFormat(){string root=CreateTempDirectory();try{string p=Path.Combine(root,"ul.sample.00");File.WriteAllBytes(p,new byte[]{7,8,9});var r=new OplUsbLayoutInspector().Inspect(root);Assert.AreEqual(1,r.UsbExtremeFilesFound);Assert.IsTrue(r.Items.Any(x=>x.Name=="ul.sample.00"&&x.Status.Contains("no interpretado")));}finally{Directory.Delete(root,true);}}
  [TestMethod] public void ReportsRepeatedIsoFileNamesAcrossCdAndDvdWithoutChangingFiles(){string root=CreateTempDirectory();try{string cd=Path.Combine(root,"CD"),dvd=Path.Combine(root,"DVD");Directory.CreateDirectory(cd);Directory.CreateDirectory(dvd);byte[] b={1,2,3,4};string a=Path.Combine(cd,"GAME.iso"),c=Path.Combine(dvd,"game.ISO");File.WriteAllBytes(a,b);File.WriteAllBytes(c,b);var r=new OplUsbLayoutInspector().Inspect(root);Assert.AreEqual(1,r.DuplicateIsoNames);Assert.AreEqual(2,r.IsoFilesFound);Assert.AreEqual(2,r.InvalidIsoFiles);Assert.AreEqual(2,r.Items.Count(x=>x.Category=="Imagen ISO"&&x.Status=="No validada"));CollectionAssert.AreEqual(b,File.ReadAllBytes(a));CollectionAssert.AreEqual(b,File.ReadAllBytes(c));}finally{Directory.Delete(root,true);}}
  private static string CreateTempDirectory(){string p=Path.Combine(Path.GetTempPath(),"PS2UsbManager-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(p);return p;}
 }
}