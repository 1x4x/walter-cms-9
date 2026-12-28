using System.Text.Json;
namespace Walter;

public sealed record PortfolioProject(string Name, string Summary, string Details, string Cover, string Website, string Repository, string Tags);

public record Link(string Title, string Url);
public sealed record GalleryPhoto(string Id){
    public string Caption {get;set;}="";
}
public sealed record TextFormat(bool Bold=false,bool Italic=false,string? Color=null,bool Underline=false,string? UnderlineColor=null,string? Font=null,int? FontSize=null)
{
    public int? PaddingTop {get;init;}
    public int? PaddingBottom {get;init;}
    // Older site files used a checkbox for zero bottom spacing.
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool RemoveBottomPadding {get;init;}
    [System.Text.Json.Serialization.JsonIgnore]
    public int? EffectiveBottom=>PaddingBottom??(RemoveBottomPadding?0:null);
    public string BlockCss(){
        var top=PaddingTop is >=0?$"padding-top:{PaddingTop}px;":"";
        var bottom=EffectiveBottom is >=0?$"padding-bottom:{EffectiveBottom}px;":"";
        return Css()+top+bottom;
    }
    public static IReadOnlyDictionary<string,string> Fonts {get;}=new Dictionary<string,string>{
        ["Dancing Script"]="'Dancing Script', cursive",
        ["Open Sans"]="'Open Sans', sans-serif",
        ["Oswald"]="Oswald, sans-serif",
        ["Montserrat"]="Montserrat, sans-serif",
        ["Playfair Display"]="'Playfair Display', serif",
        ["Inter"]="PortfolioInter, sans-serif",
        ["Arial"]="Arial, sans-serif",
        ["Verdana"]="Verdana, sans-serif",
        ["Trebuchet MS"]="'Trebuchet MS', sans-serif",
        ["Georgia"]="Georgia, serif",
        ["Times New Roman"]="'Times New Roman', serif",
        ["Courier New"]="'Courier New', monospace",
        ["System UI"]="system-ui, sans-serif"
    };
    public const int MinSize=10, MaxSize=96;
    public static TextFormat Default(string kind)=>new(Bold:kind=="Heading");
    static bool IsColor(string? value)=>value is {Length:7} && value[0]=='#' && value.Skip(1).All(Uri.IsHexDigit);
    public string Css(){
        var color=IsColor(Color) ? $"color:{Color};" : "";
        var lineColor=IsColor(UnderlineColor)?UnderlineColor:"currentColor";
        var line=Underline?$"text-decoration:underline solid {lineColor} 0.08em;text-underline-offset:0.16em;":"";
        var font=Font!=null && Fonts.TryGetValue(Font,out var family)?$"font-family:{family};":"";
        var size=FontSize is >=MinSize and <=MaxSize?$"font-size:{FontSize}px;":"";
        return font+size+color+line+(Bold?"font-weight:700;":"font-weight:400;")+(Italic?"font-style:italic;":"");
    }
}
public class Block(string kind, string text="", string url="", string caption=""){
 [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
 public TextFormat? Format {get;init;}
 [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
 public LunchMenu? Lunch {get;init;}
 public List<GalleryPhoto>? Photos {get;init;}
 // Null includes future products. An empty set intentionally displays none.
 public HashSet<Guid>? ProductIds {get;init;}
 public ContactContent? Contact {get;init;}
 public AboutContent? About {get;init;}
 public ExperienceContent? Experience {get;init;}
 public HeroContent? Hero {get;init;}
 public string Kind {get;}=kind;
 public string Text {get;}=text;
 public string Url {get;}=url;
 public string Caption {get;}=caption;
 [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
 public int? BannerHeight {get;init;}
}
public class Sheet(string title, int layout)
{
    public string Title {get;set;}=title;
    public int Layout {get;set;}=layout;
    public string Path {get;set;}="/p/"+Guid.NewGuid().ToString("N");
    public List<Block>[] Rows {get;set;}=[[],[],[],[]];
}
public record ImageAsset(string Id, string Name, string Source){
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ImageFolder? Folder {get;init;}
}
public class Site : Catalog
{
    [System.Text.Json.Serialization.JsonPropertyName("Banners")]
    public List<ImageAsset> Library {get;set;}=[];
    public IEnumerable<ImageAsset> GalleryImages() => Library.Where(a=>a.Folder==null)
        .Append(new ImageAsset("/peak.jpg","Mountain peak","/peak.jpg"))
        .Append(new ImageAsset("/lake.jpg","Lakeside cabin","/lake.jpg"));

    public string ImageSource(string id) => id.StartsWith("/media/") && !PreviewUploads
        ? id : Library.Find(b=>b.Id==id)?.Source ?? id;
    [System.Text.Json.Serialization.JsonIgnore] public bool PreviewUploads {get;private set;}

    public void ImportImages()
    {
        PreviewUploads=true;
        this.SortUploads();
    }
    public const string DefaultAccent = "#69e4be";
    public string Accent {get;set;} = DefaultAccent;
    public Dictionary<string,string> SocialLinks {get;set;}=[];
    public bool ShowTopBar {get;set;}=true;
    public string HeaderAddress {get;set;}="";
    public string HeaderPhone {get;set;}="";
    public string LogoAlt {get;set;}="";
    public string Logo {get;set;}="Summit";
    public string Image {get;set;}="/summit.svg";
    public string Ink {get;set;}="#f5f7fa";
    public string Background {get;set;}="#16191e";
    public string Border {get;set;}="#34383f";
    public Catalog Catering {get;set;}=new();
    public Catalog Food {get;set;}=new();
    public Catalog For(Shop shop)=>shop switch{
        Shop.Products=>this, Shop.Catering=>Catering, Shop.Food=>Food,
        _=>throw new ArgumentOutOfRangeException(nameof(shop))
    };
    public List<PortfolioProject> Projects {get;set;}=[];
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
public class Store(IWebHostEnvironment env,ILogger<Store> envLogger)
{
    readonly string file=Path.Combine(env.ContentRootPath,"Data","site.json");
    public string ImageRoot {get;}=Path.Combine(env.ContentRootPath,"Data","Images");
    public void PrepareImages(){
        var site=Read();
        site.SortUploads();
        site.WriteImages(ImageRoot);
    }
    readonly object gate=new();
    public Site Read(){
        lock(gate) return File.Exists(file)?JsonSerializer.Deserialize<Site>(File.ReadAllText(file))!:Site.Example();
    }
    public bool Save(Site site){
        lock(gate){
            var previous=Read();
            if(previous.Revision!=site.Revision)return false;
            previous.SortUploads();
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            site.WriteImages(ImageRoot);
            site.Revision++;
            try{
                File.WriteAllText(file+".tmp",JsonSerializer.Serialize(site,new JsonSerializerOptions{WriteIndented=true}));
                File.Move(file+".tmp",file,true);
            }catch{site.Revision--;throw;}
            foreach(var asset in previous.Library.Where(a=>a.Folder is ImageFolder.Logos or ImageFolder.Banners or ImageFolder.Content)){
                if(site.Library.Any(a=>a.Id==asset.Id))continue;
                var name=Path.GetFileName(ImageFolders.Create(asset.Folder!.Value,asset.Source,asset.Name).Id);
                try{File.Delete(Path.Combine(ImageRoot,asset.Folder.Value.ToString(),name));}
                catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){
                    envLogger.LogWarning(ex,"Could not remove unused image {Name}",name);
                }
            }
            return true;
        }
    }
}
