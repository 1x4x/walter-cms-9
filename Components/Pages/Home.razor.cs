using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
namespace Walter.Components.Pages;
public partial class Home{
    [Parameter] public string? Slug {get;set;}
    [Parameter] public bool Builder {get;set;}
    Site site=null!;
    Sheet? page;
    sealed class BasketState{
        public Basket? Component;
        public int Count;
    }
    readonly Dictionary<Shop,BasketState> baskets=Shops.All.ToDictionary(k=>k,_=>new BasketState());
    Shop? managing;
    bool salesOpen;
    void CampaignAdded(){
        salesOpen=false;
        status="Campaign ready · Save changes to publish";
    }
    async Task<bool> AddPizza(FoodChoice choice)=>!Editing && baskets[Shop.Food].Component is {} basket && await basket.AddPizza(choice);
    async Task AddProduct(Shop shop,Product item){
        if(Editing)managing=shop;
        else if(baskets[shop].Component is {} basket)await basket.Add(item);
    }
    bool preview,mobile,logoOpen,projectsOpen;
    bool HasLogo => site.Image!="" || site.Logo!="";
    bool Editing=>Builder&&!preview;
    string status="Saved",modal="",error="",title="",url="",caption="";
    const int SingleColumn=3;
    int layout,index,source;
    int? bannerHeight;
    TextFormat textFormat=new();
    int? TopPadding{
        get=>textFormat.PaddingTop;
        set=>textFormat=textFormat with {PaddingTop=value};
    }
    int? BottomPadding{
        get=>textFormat.EffectiveBottom;
        set=>textFormat=textFormat with {PaddingBottom=value,RemoveBottomPadding=false};
    }
    string SelectedFont{
        get=>textFormat.Font??"";
        set=>textFormat=textFormat with {Font=TextFormat.Fonts.ContainsKey(value)?value:null};
    }
    int? SelectedSize{
        get=>textFormat.FontSize;
        set=>textFormat=textFormat with {FontSize=value};
    }
    string? BannerStyle(Block item){
        var height=editing==item && modal=="Banner"?bannerHeight:item.BannerHeight;
        return height is >=1 and <=4000 ? $"--banner-height:{height}px" : null;
    }
    List<Link> links=[];
    string[] colors=[];
    static readonly string[] Networks=["Facebook","Instagram","LinkedIn"];
    Dictionary<string,string> socialDraft=[];
    static string? ProfileUrl(string network,string? value){
        if(string.IsNullOrWhiteSpace(value))return null;
        var text=value.Trim();
        if(!text.Contains("://"))text="https://"+text;
        if(!Uri.TryCreate(text,UriKind.Absolute,out var uri) || uri.Scheme!="https" ||
            uri.UserInfo!="" || !uri.IsDefaultPort)return null;
        var domain=network.ToLowerInvariant()+".com";
        return uri.IdnHost==domain || uri.IdnHost.EndsWith("."+domain,StringComparison.Ordinal)
            ? uri.AbsoluteUri : null;
    }
    bool showTopBar;
    string headerAddress="",headerPhone="";
    static string CallNumber(string phone)=>(phone.StartsWith('+')?"+":"")+string.Concat(phone.Where(char.IsAsciiDigit));
    ContactContent contact=new();
    AboutContent about=new();
    ExperienceContent experience=new();
    HeroContent hero=new();
    Block? picked,editing;
    static readonly string[] Colors=["Text","Background","Border"],Layouts=["Small / Big","Big / Small","Three equal","One column"];
    static readonly (string,string)[] Parts=[("Home","house"),("About","user"),("Experience","briefcase"),("Contact","envelope"),("Heading","heading"),("Text","align-left"),("Projects","projects"),("Products","shopping-bag"),("Catering","utensils"),("Food","pizza"),(PizzaPricing.Part,"pizza"),("Dagens Lunch","utensils"),("Table","table"),("Image","image"),("Gallery","image"),("Button","square-mouse-pointer"),("Banner","panel-top"),("Quote","quote"),("Divider","minus"),("Spacer","move-horizontal")];
    protected override void OnParametersSet(){
        site=Db.Read();
        if(Builder)site.ImportImages();
        page=Slug==null?site.Pages.First():site.Pages.Find(p=>p.Path=="/p/"+Slug);
        Close();managing=null;projectsOpen=false;logoOpen=false;preview=false;Clear();
    }
    void Save(){
        if(!Editing)return;
        try{status=Db.Save(site)?"Saved":"Another editor saved first. Reload to continue.";}
        catch(IOException){status="Save failed. Check Data folder.";}
        catch(UnauthorizedAccessException){status="Data folder is read-only.";}
    }
    void SetAccent(string? color)
    {
        if(!IsHex(color) || color==site.Accent) return;
        site.Accent=color!;
        Dirty();
    }

    static bool IsHex(string? value) => value is { Length:7 } && value[0]=='#' && value.Skip(1).All(Uri.IsHexDigit);

    string ThemeStyle
    {
        get
        {
            var color=IsHex(site.Accent) ? site.Accent : Site.DefaultAccent;
            double Channel(int offset)
            {
                double c=Convert.ToInt32(color.Substring(offset,2),16)/255d;
                return c<=0.04045 ? c/12.92 : Math.Pow((c+0.055)/1.055,2.4);
            }
            double light=.2126*Channel(1)+.7152*Channel(3)+.0722*Channel(5);
            var ink=light>.179 ? "#000" : "#fff";
            var highlight=light<.35 ? "color-mix(in srgb,var(--accent),white 60%)" : color;
            return $"--accent:{color};--ink:{ink};--highlight:{highlight};accent-color:{color}";
        }
    }

    void Dirty()=>status="Unsaved changes";
    void Select(Sheet p){page=p;Clear();}
    void Follow(string path){if(Builder && site.Pages.Find(p=>p.Path==path) is Sheet p)Select(p);}
    void Close(){if(uploading)return;pending.Clear();removedImages.Clear();confirmImage=null;modal=error="";editing=null;}
    void Open(string name){
        Clear();modal=name;error=title=url=caption="";index=-1;
        if(name=="Navigation"){
            socialDraft=Networks.ToDictionary(n=>n,n=>site.SocialLinks.GetValueOrDefault(n,""));
            showTopBar=site.ShowTopBar;
            headerAddress=site.HeaderAddress;headerPhone=site.HeaderPhone;
            links=[..site.Menu];colors=[site.Ink,site.Background,site.Border];
        }

    }
    bool showInMenu;
    bool InMenu(Sheet sheet)=>site.Menu.Any(link=>link.Url==sheet.Path);
    void NewPage(){Open("New page");layout=0;showInMenu=true;}
    void Settings(Sheet p){Select(p);Open("Page settings");title=p.Title;layout=p.Layout;showInMenu=InMenu(p);}
    void EditLink(int i){index=i;title=links[i].Title;url=links[i].Url;}
    void ResetLink(){title=url=error="";index=-1;}
    void Move(int i,int d){(links[i],links[i+d])=(links[i+d],links[i]);if(index==i)index+=d;else if(index==i+d)index=i;}
    void Remove(int i){links.RemoveAt(i);ResetLink();}
    static bool Valid(string s)=>s.StartsWith('/')&&!s.StartsWith("//")&&!s.Contains('\\')&&!s.Any(char.IsControl) || Uri.TryCreate(s,UriKind.Absolute,out var uri)&&uri.Scheme=="https";
    static bool Picture(string s)=>s==""||Valid(s)||new[]{"png","jpeg","webp"}.Any(t=>s.StartsWith($"data:image/{t};base64,"));
    bool PutLink(){
        var x=new Link(title.Trim(),url.Trim());
        if(x.Title==""||(x.Url!="#gallery"&&!Valid(x.Url))||links.Where((_,i)=>i!=index).Contains(x)){error="Enter a unique link with a name and a page or HTTPS URL.";return false;}
        if(index<0)links.Add(x);else links[index]=x;
        ResetLink();return true;
    }
    bool uploading;
    readonly List<ImageAsset> pending=[];
    readonly HashSet<string> removedImages=[];
    ImageAsset? confirmImage;
    ImageFolder CurrentFolder=>modal=="Banner"?ImageFolder.Banners:ImageFolder.Content;
    IEnumerable<ImageAsset> Gallery => pending.Concat(site.Images(CurrentFolder)).Where(a=>!removedImages.Contains(a.Id));
    string? OtherUsage(string id){
        foreach(var sheet in site.Pages){
            if(sheet.Rows.SelectMany(row=>row).Any(b=>b!=editing && (b.Url==id || b.Hero?.Portrait==id || b.Photos?.Any(photo=>photo.Id==id)==true)))
                return $"page “{sheet.Title}”";
        }
        if(site.Projects.Find(p=>p.Cover==id) is {} project)return $"project “{project.Name}”";
        foreach(var shop in Shops.All){
            if(site.For(shop).Products.Find(p=>p.Cover==id) is {} product)
                return $"{shop.Label()} item “{product.Name}”";
        }
        return site.Image==id?"the site logo":null;
    }
    void RequestBannerDeletion(ImageAsset asset)=>confirmImage=asset;
    void DeleteImage(ImageAsset asset){
        if(uploading || OtherUsage(asset.Id)!=null)return;
        if(!pending.Remove(asset))removedImages.Add(asset.Id);
        if(modal=="Banner"){
            ChooseImage(url==asset.Id?"":url);
            return;
        }
        ChooseImage(editing!.Url==asset.Id || removedImages.Contains(editing.Url) ? "" : editing.Url);
    }
    string SelectedSource => pending.Find(b=>b.Id==url)?.Source ?? site.ImageSource(url);
    void ChooseImage(string value)
    {
        confirmImage=null;
        url=value;
        error="";
    }
    async Task UploadImage(InputFileChangeEventArgs args)
    {
        uploading=true;
        try
        {
            var data=await ImageUpload.ReadAsync(args.File);
            var asset=ImageFolders.Create(CurrentFolder,data,args.File.Name);
            removedImages.Remove(asset.Id);
            if(!Gallery.Any(a=>a.Id==asset.Id))pending.Insert(0,asset);
            ChooseImage(asset.Id);
        }
        catch(InvalidDataException ex){error=ex.Message;}
        catch(IOException){error="Upload failed. Please try again.";}
        finally{uploading=false;}
    }
    void Apply(){
        if((modal is "Text" or "Heading") && (TopPadding<0 || BottomPadding<0)){
            error="Padding must be zero or greater.";return;
        }
        title=title.Trim();url=url.Trim();
        switch(modal){
            case "Contact":
                contact.Email=contact.Email.Trim();
                contact.GitHub=contact.GitHub.Trim();
                if(!contact.Valid){error="Enter a heading, valid email and HTTPS github.com URL.";return;}
                var target=page!.Rows[source];
                target[target.IndexOf(editing!)]=new Block("Contact"){Contact=contact};
                break;
            case "About":
                if(string.IsNullOrWhiteSpace(about.Heading)){error="Enter a heading.";return;}
                var aboutRow=page!.Rows[source];
                aboutRow[aboutRow.IndexOf(editing!)]=new Block("About"){About=about};
                break;
            case "Experience":
                if(string.IsNullOrWhiteSpace(experience.Heading) || experience.Roles.Any(r=>!r.Complete)){
                    error="Enter a heading and complete all four fields in each role.";return;
                }
                var blocks=page!.Rows[source];
                blocks[blocks.IndexOf(editing!)]=new Block("Experience"){Experience=experience};
                break;
            case "New page":case "Page settings":
                if(title==""||site.Pages.Any(p=>(modal=="New page"||page!=p)&&p.Title.Equals(title,StringComparison.OrdinalIgnoreCase))){error="Choose a unique page name.";return;}
                if(modal=="New page"){
                    page=new(title,layout);site.Pages.Add(page);
                }else{
                    site.Menu=site.Menu.Select(l=>l.Url==page!.Path&&l.Title==page.Title?new Link(title,l.Url):l).ToList();
                    page!.Title=title;page.Layout=layout;
                    if(layout==SingleColumn){
                        foreach(var column in page.Rows.Skip(1)){
                            page.Rows[0].AddRange(column);
                            column.Clear();
                        }
                    }else if(layout!=2){page.Rows[2].AddRange(page.Rows[3]);page.Rows[3].Clear();}
                }
                if(!showInMenu)site.Menu.RemoveAll(link=>link.Url==page.Path);
                else if(!InMenu(page))site.Menu.Add(new(title,page.Path));
                break;
            case "Delete page?":
                site.Menu.RemoveAll(l=>l.Url==page!.Path);site.Pages.Remove(page!);page=site.Pages.First();break;
            case "Navigation":
                if((index>=0||title!=""||url!="")&&!PutLink())return;
                if(!string.IsNullOrWhiteSpace(headerPhone) && !headerPhone.Any(char.IsAsciiDigit)){
                    error="Enter a phone number or leave the field blank.";return;
                }
                var profiles=new Dictionary<string,string>();
                foreach(var network in Networks){
                    if(string.IsNullOrWhiteSpace(socialDraft[network]))continue;
                    if(ProfileUrl(network,socialDraft[network]) is not string profile){
                        error=$"Enter a valid {network} HTTPS link or leave the field blank.";return;
                    }
                    profiles[network]=profile;
                }
                site.SocialLinks=profiles;
                site.ShowTopBar=showTopBar;
                site.HeaderAddress=headerAddress.Trim();site.HeaderPhone=headerPhone.Trim();
                site.Menu=links;site.Ink=colors[0];site.Background=colors[1];site.Border=colors[2];break;

            default:
                if(modal=="Button"&&url!="#gallery"&&!Valid(url)){error="Choose a valid image or destination.";return;}
                if(modal=="Table" && TableMarkdown.Render(title)==null){error="Fix the table before applying.";return;}
                if(modal=="Banner" && bannerHeight is <1 or >4000){
                    error="Enter a height from 1 to 4000 pixels or leave it blank for automatic height.";return;
                }
                if(modal is "Banner" or "Image"){
                    if(uploading || removedImages.Contains(url) || (url=="" ? modal=="Image" : !Valid(url) && !Gallery.Any(b=>b.Id==url))){
                        error="Select an image or enter an HTTPS URL.";return;
                    }
                    site.Library.RemoveAll(a=>removedImages.Contains(a.Id));
                    site.Library.InsertRange(0,pending);
                }
                if(modal=="Home" && new[]{hero.Work,hero.Contact}.Any(s=>s!="" && !Valid(s) && !s.StartsWith('#'))){
                    error="Use an HTTPS address, local path, #anchor or leave the destination blank.";return;
                }
                var row=page!.Rows[source];
                row[row.IndexOf(editing!)]=modal=="Home" ? new Block("Home"){Hero=hero} : new(modal,title,url,caption){
                    BannerHeight=modal=="Banner"?bannerHeight:null,
                    Format=(modal is "Text" or "Heading") && textFormat!=TextFormat.Default(modal)?textFormat:null
                };break;
        }
        Close();Dirty();
    }
    Block Default(string k)=>k switch{
        "Contact"=>new(k){Contact=new()},
        "About"=>new(k){About=new()},
        "Catering" or "Food"=>new(k,k+" Products"),
        "Experience"=>new(k){Experience=ExperienceContent.Example()},
        "Home"=>new(k){Hero=new()},
        "Table"=>new(k,TableMarkdown.Example),
        "Banner"=>new(k,"Your headline","/peak.jpg","Add a subtitle"),
        "Gallery"=>new(k,"Gallery","","Take a look inside"){Photos=[]},
        "Image"=>new(k,"Lake","/lake.jpg"),
        "Button"=>new(k,"Learn more",site.Pages[0].Path),
        _=>new(k,k=="Text"?"Click to edit this paragraph.":k)
    };
    void Pick(Block b,int col=-1){if(!Editing)return;picked=b;source=col;}
    void Clear()=>picked=null;
    void Delete(Block b,int col){page!.Rows[col].Remove(b);Clear();Dirty();}
    void ClickPart(int col,Block b){if(!Editing)return;if(picked!=null)Drop(col,b);else Edit(b,col);}
    void ApplyBlock(Block replacement){
        var row=page!.Rows[source];
        row[row.IndexOf(editing!)]=replacement;
        Close();
        Dirty();
    }
    void Edit(Block b,int col){

        if(b.Kind==PizzaPricing.Part){managing=Shop.Food;return;}
        if(b.Kind=="Projects"){projectsOpen=true;return;}
        if(b.Kind is "Divider" or "Spacer")return;
        if(b.Kind=="Contact")contact=(b.Contact??new ContactContent()) with {};
        if(b.Kind=="About")about=(b.About??new AboutContent()) with {};
        if(b.Kind=="Experience")experience=b.Experience?.Copy()??new();
        if(b.Kind=="Home")hero=b.Hero?.Copy()??new();
        textFormat=b.Format??TextFormat.Default(b.Kind);
        Open(b.Kind);editing=b;source=col;title=b.Text;url=b.Url;caption=b.Caption;bannerHeight=b.BannerHeight;
    }
    void Drop(int col,Block? before=null){
        if(!Editing)return;
        if(picked==null){status="Select a part first";return;}
        if(before==picked){Clear();return;}
        if(source>=0)page!.Rows[source].Remove(picked);
        var dest=page!.Rows[col];
        dest.Insert(before==null?dest.Count:dest.IndexOf(before),picked);
        Clear();Dirty();
    }
}
