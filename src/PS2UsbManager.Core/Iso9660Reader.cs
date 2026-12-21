using System; using System.IO; using System.Text; using System.Text.RegularExpressions;
namespace PS2UsbManager.Core {
 public sealed class Ps2IsoInfo { public string VolumeLabel {get;internal set;} public string BootPath {get;internal set;} public string GameId {get;internal set;} public long IsoLength {get;internal set;} }
 public sealed class Iso9660Reader {
 const int Sector=2048;
 public Ps2IsoInfo Inspect(string path){if(String.IsNullOrWhiteSpace(path))throw new ArgumentException("Ruta ISO no válida."); using(var s=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))return Inspect(s);}
 public Ps2IsoInfo Inspect(Stream s){
 if(s==null||!s.CanRead||!s.CanSeek)throw new ArgumentException("Se requiere un flujo legible y posicionable.");
 if(s.Length<17L*Sector)throw new InvalidDataException("Imagen demasiado pequeña.");
 var p=new byte[Sector];s.Position=16L*Sector;Read(s,p);
 if(p[0]!=1||Encoding.ASCII.GetString(p,1,5)!="CD001"||p[6]!=1)throw new InvalidDataException("Descriptor primario ISO9660 inválido.");
 uint extent=Both(p,158), size=Both(p,166); if(size>16*1024*1024)throw new InvalidDataException("Directorio raíz demasiado grande.");
 long off=Offset(extent,size,s.Length);var d=new byte[(int)size];s.Position=off;Read(s,d);
 byte[] cnf=null;int i=0;while(i<d.Length){int n=d[i];if(n==0){i=((i/Sector)+1)*Sector;continue;}if(n<34||i+n>d.Length)throw new InvalidDataException("Registro de directorio malformado.");int nl=d[i+32];if(33+nl>n)throw new InvalidDataException("Nombre ISO inválido.");string name=Encoding.ASCII.GetString(d,i+33,nl);
 if(String.Equals(name,"SYSTEM.CNF;1",StringComparison.OrdinalIgnoreCase)||String.Equals(name,"SYSTEM.CNF",StringComparison.OrdinalIgnoreCase)){uint e=Both(d,i+2),z=Both(d,i+10);if(z>65536)throw new InvalidDataException("SYSTEM.CNF demasiado grande.");s.Position=Offset(e,z,s.Length);cnf=new byte[(int)z];Read(s,cnf);break;}i+=n;}
 if(cnf==null)throw new InvalidDataException("No se encontró SYSTEM.CNF en la raíz.");
 string cfg=Encoding.ASCII.GetString(cnf);var m=Regex.Match(cfg,@"(?im)^\s*BOOT2\s*=\s*cdrom0:\\([^;\r\n]+)");if(!m.Success)throw new InvalidDataException("No se encontró BOOT2 válido.");
 string boot=m.Groups[1].Value.Trim();var id=Regex.Match(boot,@"(?i)([A-Z]{4})[_-](\d{3}\.\d{2})");
 return new Ps2IsoInfo{VolumeLabel=Encoding.ASCII.GetString(p,40,32).Trim(' ','\0'),BootPath=boot,GameId=id.Success?(id.Groups[1].Value+"-"+id.Groups[2].Value).ToUpperInvariant():"No identificado",IsoLength=s.Length};
 }
 static long Offset(uint sector,uint size,long length){long o=checked((long)sector*Sector),end=checked(o+size);if(end>length)throw new InvalidDataException("Referencia ISO fuera de límites.");return o;}
 static uint Both(byte[] b,int o){uint le=BitConverter.ToUInt32(b,o),be=((uint)b[o+4]<<24)|((uint)b[o+5]<<16)|((uint)b[o+6]<<8)|b[o+7];if(le!=be)throw new InvalidDataException("Campo endian ISO inconsistente.");return le;}
 static void Read(Stream s,byte[] b){int o=0;while(o<b.Length){int n=s.Read(b,o,b.Length-o);if(n<=0)throw new EndOfStreamException();o+=n;}}
 }
}