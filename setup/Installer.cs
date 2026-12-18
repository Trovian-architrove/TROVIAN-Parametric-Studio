using System;
using System.IO;
using System.Diagnostics;
using System.Xml.Linq;
using System.Security.Cryptography;
using System.Linq;

class Installer
{
    static string Hash(string path)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
    static bool AlreadyInstalled(string manifest,string dll,string expected,string id)
    {
        if (!File.Exists(manifest) && !File.Exists(dll)) return false;
        if (!File.Exists(manifest) || !File.Exists(dll))
            throw new InvalidOperationException("Partial installation found. Check the DLL and manifest using START-HERE.txt. No files were changed.");
        var app=XDocument.Load(manifest).Root?.Element("AddIn");
        if ((string)app?.Element("AddInId")!=id || (string)app?.Element("FullClassName")!="Trovian.App" ||
            !string.Equals((string)app?.Element("Assembly"),dll,StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Different manifest detected. No files were changed.");
        if (!string.Equals(Hash(dll),expected,StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The installed DLL differs from this package. Review the installed build before uninstalling it.");
        return true;
    }
    static int Main(string[] args)
    {
        try{
            bool test=args.Contains("--test"), remove=args.Contains("--remove");
            if(!test && Process.GetProcessesByName("Revit").Length>0)throw new Exception("Save your work and close Revit first.");
            string root=test?Path.Combine(Path.GetTempPath(),"Trovian-"+Guid.NewGuid().ToString("N")):
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Autodesk","Revit","Addins","2025");
            string folder=Path.Combine(root,"TrovianStudio"),dll=Path.Combine(folder,"TrovianStudio.dll");
            string manifest=Path.Combine(root,"TrovianStudio.addin"),src=AppContext.BaseDirectory;
            const string id="4187b752-6897-44b3-8bd6-860d791fab1f";
            if(!remove){

                string source=Path.Combine(src,"TrovianStudio.dll");
                string expected=File.ReadAllText(Path.Combine(src,"SHA256.txt")).Trim();
                if(Hash(source)!=expected)throw new Exception("DLL checksum mismatch.");
                if(AlreadyInstalled(manifest,dll,expected,id)){
                    Console.WriteLine("Already installed. Open Revit 2025 and choose TROVIAN > Pattern Studio.");
                    return 0;
                }
                var xml=XDocument.Load(Path.Combine(src,"TrovianStudio.addin"));
                var addin=xml.Root.Element("AddIn");
                if(addin.Element("AddInId").Value!=id || addin.Element("FullClassName").Value!="Trovian.App")throw new Exception("Wrong add-in manifest.");
                addin.Element("Assembly").Value=dll;
                Directory.CreateDirectory(folder);
                File.Copy(source,dll);
                try{
                    using(var f=File.Open(manifest,FileMode.CreateNew,FileAccess.Write))xml.Save(f);
                    if(XDocument.Load(manifest).Root.Element("AddIn").Element("Assembly").Value!=dll||Hash(dll)!=expected)
                        throw new Exception("Installation verification failed.");
                }catch{File.Delete(dll);throw;}
                if(test){
                    if(!AlreadyInstalled(manifest,dll,expected,id))throw new Exception("Same build not detected.");
                    void MustReject(string path,string hash,string identity){
                        try{AlreadyInstalled(manifest,path,hash,identity);}
                        catch(InvalidOperationException){return;}
                        throw new Exception("Conflicting setup was accepted.");
                    }
                    MustReject(dll,"wrong hash",id);
                    MustReject(dll,expected,"wrong ID");
                    MustReject(dll+".missing",expected,id);
                    Console.WriteLine("Same build, different build, wrong ID and partial installation checks passed.");
                }
                Console.WriteLine("Installed TROVIAN Parametric Studio for Revit 2025.");
            }
            if(remove||test){
                if(!File.Exists(manifest))throw new Exception("No installation found.");
                var app=XDocument.Load(manifest).Root.Element("AddIn");
                if(app.Element("AddInId").Value!=id||app.Element("Assembly").Value!=dll)
                    throw new Exception("Different manifest detected. Nothing removed.");
                if(File.Exists(dll))File.Delete(dll);
                File.Delete(manifest);
                if(Directory.Exists(folder)&&!Directory.EnumerateFileSystemEntries(folder).Any())Directory.Delete(folder);
                Console.WriteLine("Removed TROVIAN Parametric Studio.");
            }
            if(test){Directory.Delete(root);Console.WriteLine("Isolated setup test passed.");}
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
    }
}
