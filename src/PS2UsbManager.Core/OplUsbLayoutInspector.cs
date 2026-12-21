using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace PS2UsbManager.Core
{
 public sealed class OplDiagnosticItem { public string Category {get;internal set;} public string Name {get;internal set;} public string Status {get;internal set;} public string Details {get;internal set;} }
 public sealed class OplDiagnosticReport
 {
  public string RootPath {get;internal set;} public IList<OplDiagnosticItem> Items {get;internal set;}
  public int IsoFilesFound {get;internal set;} public int ValidIsoFiles {get;internal set;} public int InvalidIsoFiles {get;internal set;}
  public int UsbExtremeFilesFound {get;internal set;} public int DuplicateIsoNames {get;internal set;} public int DuplicateGameIds {get;internal set;}
  public bool HasUlConfig {get;internal set;} public long UlConfigLength {get;internal set;}
  public int UlConfigRecords {get;internal set;} public int UlConfigInvalidRecords {get;internal set;} public int UlConfigTrailingBytes {get;internal set;} public int UlConfigWarnings {get;internal set;}
  public string Summary {get { return string.Format("ISO detectadas: {0} · ISO válidas: {1} · ISO con errores: {2} · nombres repetidos: {3} · IDs de juego repetidos: {4} · archivos ul.*: {5} · ul.cfg: {6}",IsoFilesFound,ValidIsoFiles,InvalidIsoFiles,DuplicateIsoNames,DuplicateGameIds,UsbExtremeFilesFound,HasUlConfig?UlConfigLength.ToString("N0")+" bytes · registros: "+UlConfigRecords+" · inválidos: "+UlConfigInvalidRecords:"no encontrado"); } }
 }
 /// <summary>Inspección OPL de solo lectura. Analiza ul.cfg estructuralmente, pero no interpreta ni modifica las partes USBExtreme.</summary>
 public sealed class OplUsbLayoutInspector
 {
  private static readonly string[] KnownFolders={"CD","DVD","ART","CFG","CHT","LNG","THM","VMC"};
  private sealed class IsoEntry { public OplDiagnosticItem Item; public string FileName; public string GameId; }
  public OplDiagnosticReport Inspect(string rootPath)
  {
   if(String.IsNullOrWhiteSpace(rootPath))throw new ArgumentException("Selecciona la raíz de la unidad o carpeta OPL.","rootPath");
   string root=Path.GetFullPath(rootPath);if(!Directory.Exists(root))throw new DirectoryNotFoundException("No existe la carpeta seleccionada: "+root);
   var items=new List<OplDiagnosticItem>();var isoEntries=new List<IsoEntry>();var report=new OplDiagnosticReport{RootPath=root,Items=items};
   foreach(string folder in KnownFolders){bool exists=Directory.Exists(Path.Combine(root,folder));items.Add(new OplDiagnosticItem{Category="Carpeta",Name=folder,Status=exists?"Encontrada":(folder=="CD"||folder=="DVD"?"No encontrada":"Opcional"),Details=exists?"Directorio presente en la raíz.":(folder=="CD"||folder=="DVD"?"No se encontró el directorio de imágenes de esta categoría.":"No es obligatoria para el diagnóstico básico.")});}
   string cfg=Path.Combine(root,"ul.cfg");report.HasUlConfig=File.Exists(cfg);
   if(report.HasUlConfig){
    report.UlConfigLength=new FileInfo(cfg).Length;
    try {
     var parsed=new UsbExtremeConfigReader().Read(cfg);
     report.UlConfigRecords=parsed.Records.Count;
     report.UlConfigInvalidRecords=parsed.InvalidRecords;
     report.UlConfigTrailingBytes=parsed.TrailingBytes;
     report.UlConfigWarnings=parsed.WarningCount;
     string status=parsed.IsStructurallyValid?"Analizado · solo lectura":"Revisión necesaria · solo lectura";
     string details=parsed.Records.Count+" registros completos de 64 bytes; "+parsed.InvalidRecords+" registros inválidos; "+parsed.TrailingBytes+" bytes sobrantes; "+parsed.WarningCount+" advertencias de relleno. El índice no se modificó.";
     items.Add(new OplDiagnosticItem{Category="Índice",Name="ul.cfg",Status=status,Details=details});
    } catch(Exception ex) when(ex is IOException||ex is UnauthorizedAccessException||ex is ArgumentException) {
     items.Add(new OplDiagnosticItem{Category="Índice",Name="ul.cfg",Status="No se pudo leer",Details=ex.Message+" El archivo no se modificó."});
    }
   }
   else items.Add(new OplDiagnosticItem{Category="Índice",Name="ul.cfg",Status="No encontrado",Details="No se encontró el índice USBExtreme en la raíz. Esto no descarta una estructura basada en carpetas."});
   foreach(string file in Directory.EnumerateFiles(root,"ul.*",SearchOption.TopDirectoryOnly)){report.UsbExtremeFilesFound++;var fi=new FileInfo(file);items.Add(new OplDiagnosticItem{Category="Archivo USBExtreme",Name=fi.Name,Status="Detectado · no interpretado",Details=fi.Length.ToString("N0")+" bytes. No se valida el contenido ni la secuencia de partes."});}
   var reader=new Iso9660Reader();
   foreach(string folder in new[]{"CD","DVD"}){string dir=Path.Combine(root,folder);if(!Directory.Exists(dir))continue;foreach(string file in Directory.EnumerateFiles(dir,"*.iso",SearchOption.TopDirectoryOnly)){
    report.IsoFilesFound++;var item=new OplDiagnosticItem{Category="Imagen ISO",Name=folder+Path.DirectorySeparatorChar+Path.GetFileName(file)};var scanned=new IsoEntry{Item=item,FileName=Path.GetFileName(file)};isoEntries.Add(scanned);
    try{Ps2IsoInfo iso=reader.Inspect(file);report.ValidIsoFiles++;item.Status=String.Equals(iso.GameId,"No identificado",StringComparison.OrdinalIgnoreCase)?"ISO9660 válida · ID ausente":"ISO9660 válida · BOOT2 identificado";item.Details="ID: "+iso.GameId+" · Volumen: "+(String.IsNullOrWhiteSpace(iso.VolumeLabel)?"(sin etiqueta)":iso.VolumeLabel)+" · "+iso.IsoLength.ToString("N0")+" bytes. La validación no certifica compatibilidad OPL.";scanned.GameId=iso.GameId;}
    catch(Exception ex) when(ex is IOException||ex is UnauthorizedAccessException||ex is ArgumentException){report.InvalidIsoFiles++;item.Status="No validada";item.Details=ex.Message;}items.Add(item);
   }}
   foreach(var group in isoEntries.GroupBy(x=>x.FileName,StringComparer.OrdinalIgnoreCase).Where(g=>g.Count()>1)){report.DuplicateIsoNames++;foreach(var e in group){e.Item.Status+=" · nombre duplicado";e.Item.Details+=" Existe otra imagen con el mismo nombre en CD/DVD; revisa si son copias distintas.";}}
   foreach(var group in isoEntries.Where(x=>!String.IsNullOrWhiteSpace(x.GameId)&&!String.Equals(x.GameId,"No identificado",StringComparison.OrdinalIgnoreCase)).GroupBy(x=>x.GameId,StringComparer.OrdinalIgnoreCase).Where(g=>g.Count()>1)){report.DuplicateGameIds++;foreach(var e in group){e.Item.Status+=" · ID de juego repetido";e.Item.Details+=" El mismo BOOT2 aparece en más de una imagen; puede tratarse de copias o variantes.";}}
   if(!report.HasUlConfig&&report.IsoFilesFound==0&&report.UsbExtremeFilesFound==0)items.Add(new OplDiagnosticItem{Category="Resultado",Name="Sin contenido OPL reconocible",Status="Revisión necesaria",Details="No se encontraron ul.cfg, archivos ul.* ni imágenes ISO en CD/DVD. Comprueba que seleccionaste la raíz correcta."});
   else items.Add(new OplDiagnosticItem{Category="Seguridad",Name="Inspección de solo lectura",Status="Completada",Details="No se crearon, eliminaron ni modificaron archivos. ul.cfg y las partes USBExtreme no se interpretaron."});
   return report;
  }
 }
}