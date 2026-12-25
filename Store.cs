using System.Text.Json;
namespace Walter;

public record Link(string Title, string Url);
public class Block(string kind, string text="", string url="", string caption=""){
 public string Kind {get;}=kind;
 public string Text {get;}=text;
 public string Url {get;}=url;
 public string Caption {get;}=caption;
}
public class Sheet(string title, int layout)
{
    public string Title {get;set;}=title;
    public int Layout {get;set;}=layout;
    public string Path {get;set;}="/p/"+Guid.NewGuid().ToString("N");
    public List<Block>[] Rows {get;set;}=[[],[],[],[]];
}
public class Site
{
    public string LogoAlt {get;set;}="";
    public string Logo {get;set;}="Summit";
    public string Image {get;set;}="/summit.svg";
    public string Ink {get;set;}="#f5f7fa";
    public string Background {get;set;}="#16191e";
    public string Border {get;set;}="#34383f";
    public List<Link> Menu {get;set;}=[];
    public List<Sheet> Pages {get;set;}=[];
    public int Revision {get;set;}
    public static Site Example(){
        var s=new Site();
        foreach(var name in new[]{"Home","About","Contact"}){
            var p=new Sheet(name,0){Path="/p/"+name.ToLowerInvariant()};
            s.Pages.Add(p);
            s.Menu.Add(new(name,p.Path));
            p.Rows[0].Add(new("Banner",name=="Home"?"Explore the outdoors":name,"/peak.jpg","Field notes, travel guides, and stories from the mountains."));
        }
        var rows=s.Pages[0].Rows;
        rows[1].Add(new("Image","Lakeside cabin","/lake.jpg"));
        rows[2].AddRange([new("Heading","Welcome to Summit"),new("Text","A collection of wild places and quieter trails. Discover new routes, practical tips, and inspiration for your next adventure."),new("Button","Our story","/p/about")]);
        return s;
    }
}
public class Store(IWebHostEnvironment env)
{
    readonly string file=Path.Combine(env.ContentRootPath,"Data","site.json");
    readonly object gate=new();
    public Site Read(){
        lock(gate) return File.Exists(file)?JsonSerializer.Deserialize<Site>(File.ReadAllText(file))!:Site.Example();
    }
    public bool Save(Site site){
        lock(gate){
            if(Read().Revision!=site.Revision)return false;
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            site.Revision++;
            try{
                File.WriteAllText(file+".tmp",JsonSerializer.Serialize(site,new JsonSerializerOptions{WriteIndented=true}));
                File.Move(file+".tmp",file,true);
                return true;
            }catch{site.Revision--;throw;}
        }
    }
}


