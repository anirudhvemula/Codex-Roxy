using System;
using System.IO;
using System.Web.Script.Serialization;

internal static class LocalState
{
    internal static void Save(string path,object value,string backup=null){
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(value));
            if(File.Exists(path))File.Replace(tmp,path,backup);
            else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    // Never record prompt content, user paths or account data.
    internal static void Failure(Exception ex){
        try{
            string path=Path.Combine(Path.GetDirectoryName(SoundSettings.FileName),"last-error.txt");
            var site=ex.TargetSite;
            File.WriteAllText(path,DateTime.UtcNow.ToString("o")+" "+ex.GetType().Name+
                (site==null?"":" "+site.DeclaringType+"."+site.Name));
        }catch(Exception){ /* Logging must not mask the original exception. */ }
    }
}
