using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace MelonLauncher.Services;

internal record Plugin(string Id,string Version,bool Enabled, Dictionary<string,string> Files,DateTime Updated,string? Build=null)
{
    public bool BuiltIn=>Id.Equals("GeroMod6",StringComparison.OrdinalIgnoreCase);
}
internal record Bundle(string Version,string Build,string GameVersion,string Sha256);

internal sealed class ModLibrary(string runner,Action idle)
{
    static readonly StringComparer Ignore=StringComparer.OrdinalIgnoreCase;
    string Root=>Path.Combine(runner,".melon-mods");
    string Index=>Path.Combine(Root,"registry.json");
    public List<Plugin> List()=>File.Exists(Index) ? JsonSerializer.Deserialize<List<Plugin>>(File.ReadAllText(Index))
        ?? throw new InvalidDataException("Invalid mod index.") : [];
    string Target(string name,bool active)
    {
        if(name is not "GeroMod6Stuff/banner.png" && (name!=Path.GetFileName(name) || name.IndexOfAny(['/', '\\', ':'])>=0 ||
            Path.GetExtension(name).ToLowerInvariant() is not (".asi" or ".dll"))) throw new InvalidDataException("Unsupported mod path: "+name);
        var path=Path.Combine(active?Path.Combine(runner,"mods"):Path.Combine(Root,"disabled"),name);
        RunnerPackage.RequireRealFolder(Path.GetDirectoryName(path)!);
        if(new FileInfo(path).LinkTarget!=null) throw new IOException("Linked plugin.");
        return path;
    }
    static string Hash(string path)
    {
        using var s=File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(s));
    }
    static bool Active(Plugin p,string file)=>p.Enabled || (p.BuiltIn && file!="GeroMod6.asi");
    public void Toggle(Plugin p,string build)
    {
        if(!p.Enabled && p.BuiltIn && p.Build!=build) throw new IOException("Incompatible GeroMod6 build.");
        Apply(p,p with{Enabled=!p.Enabled},null);
    }
    public void Remove(Plugin p)
    {
        if(p.BuiltIn) throw new IOException("Protected mod.");
        Apply(p,null,null);
    }
    public void Install(string package,string version,Bundle? trusted=null,string? build=null,string? replace=null)
    {
        idle();
        RunnerPackage.RequireRealFolder(Root);
        var stage=Directory.CreateDirectory(Path.Combine(Root,Guid.NewGuid().ToString("N"))).FullName;
        var id=trusted!=null?"GeroMod6":replace??Path.GetFileNameWithoutExtension(package);
        if(trusted==null && Ignore.Equals(id,"GeroMod6")) throw new IOException("Protected mod.");
        var old=List().SingleOrDefault(p=>Ignore.Equals(p.Id,id));
        var files=new Dictionary<string,string>(Ignore);
        using var input=File.OpenRead(package);
        if(trusted!=null)
        {
            if(string.IsNullOrWhiteSpace(build)||trusted.Build!=build || trusted.GameVersion!="1.0.2.1" ||
                !Ignore.Equals(trusted.Sha256,Convert.ToHexString(SHA256.HashData(input)))) throw new IOException("Incompatible or unverified bundle.");
            input.Position=0;
        }
        void Add(string name,ZipArchiveEntry? e)
        {
            if(trusted==null && (Ignore.Equals(name,"GeroMod6.asi") || Ignore.Equals(name,"ViceHook.dll") || name.Contains('/')))
                throw new IOException("Reserved component or unsupported layout.");
            Target(name,true);
            var dest=Path.Combine(stage,name);
            if(e!=null) VerifiedZip.Extract(e,dest,new byte[81920]);
            else { using var output=File.Create(dest); input.CopyTo(output); }
            if(name!="GeroMod6Stuff/banner.png")
            {
                using var dll=File.OpenRead(dest);
                ModPackage.CheckDll(dll,true);
            }
            files.Add(name,Hash(dest));
        }
        if(Path.GetExtension(package).Equals(".zip",StringComparison.OrdinalIgnoreCase))
        {
            using var archive=new ZipArchive(input,ZipArchiveMode.Read,true);
            long remaining=256*1024*1024;
            foreach(var e in archive.Entries)
            {
                if(e.Name=="" || e.Name.EndsWith(".txt",StringComparison.OrdinalIgnoreCase)) continue;
                if((remaining-=e.Length)<0) throw new InvalidDataException("Package exceeds 256 MiB.");
                string name=e.FullName;
                if(name.StartsWith("mods/")) name=name[5..];
                if(trusted!=null && name.StartsWith("GeroMod6/")) name=name[9..];
                Add(name,e);
            }
        }
        else Add(Path.GetFileName(package),null);
        if(files.Count==0 || trusted!=null && !files.Keys.Order().SequenceEqual(new[]{"GeroMod6.asi","GeroMod6Stuff/banner.png","ViceHook.dll"}.Order()))
            throw new InvalidDataException("Unexpected package contents.");
        Apply(old,new(id,version,old?.Enabled??true,files,DateTime.UtcNow,trusted?.Build),stage);
    }

    // Move the old set aside first. Every move is reversible until the index commits.
    void Apply(Plugin? old,Plugin? next,string? stage)
    {
        idle();
        RunnerPackage.RequireRealFolder(Root);
        var all=List();
        if(old!=null && all.RemoveAll(x=>Ignore.Equals(x.Id,old.Id)&&x.Updated==old.Updated&&x.Enabled==old.Enabled)!=1)
            throw new IOException("Mod changed. Refresh first.");
        var previous=Path.Combine(Root,"history",Guid.NewGuid().ToString("N"));
        var undo=new Stack<(string from,string to)>();
        void Move(string from,string to)
        {
            RunnerPackage.RequireRealFolder(Path.GetDirectoryName(to)!);
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Move(from,to);
            undo.Push((to,from));
        }
        try
        {
            if(old!=null)
                foreach(var (name,hash) in old.Files)
                {
                    var path=Target(name,Active(old,name));
                    if(!File.Exists(path) && stage!=null) continue;
                    if(Hash(path)!=hash) throw new IOException("Modified file. Back it up and move it first: "+path);
                    Move(path,Path.Combine(previous,name));
                }
            if(next!=null)
            {
                foreach(var name in next.Files.Keys)
                {
                    if(all.Any(x=>x.Files.Keys.Contains(name,Ignore))) throw new IOException("Another mod owns "+name);
                    Move(Path.Combine(stage??previous,name),Target(name,Active(next,name)));
                }
                all.Add(next);
            }
            Preferences.Write(Index,all);
        }
        catch
        {
            while(undo.TryPop(out var m)) File.Move(m.from,m.to);
            throw;
        }
    }
}
