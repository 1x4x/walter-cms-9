using System.Security.Cryptography;

namespace Walter;

public enum ImageFolder { Logos, Products, Catering, Food, Banners, Content, Gallery }

public static class ImageFolders
{
    public static string DirectoryName(this ImageFolder folder)=>folder==ImageFolder.Gallery?"gallery":folder.ToString();
    public static ImageFolder Folder(this Shop kind)=>kind switch {
        Shop.Products=>ImageFolder.Products, Shop.Food=>ImageFolder.Food,
        Shop.Catering=>ImageFolder.Catering, _=>throw new ArgumentOutOfRangeException(nameof(kind))
    };

    static (byte[] Bytes,string FileName) Decode(string source){
        var comma=source.IndexOf(',');
        var extension=source[..comma] switch {
            "data:image/jpeg;base64"=>".jpg",
            "data:image/png;base64"=>".png",
            "data:image/webp;base64"=>".webp",
            _=>throw new InvalidDataException("Unsupported image type.")
        };
        var bytes=Convert.FromBase64String(source[(comma+1)..]);
        return (bytes,Convert.ToHexString(SHA256.HashData(bytes))+extension);
    }

    public static ImageAsset Create(ImageFolder folder,string source,string name)=>
        new($"/media/{folder.DirectoryName()}/{Decode(source).FileName}",name,source){Folder=folder};

    public static string Remember(this Site site,ImageFolder folder,string source,string name){
        var asset=Create(folder,source,name);
        var id=asset.Id;
        if(!site.Library.Any(a=>a.Id==id))
            site.Library.Insert(0,asset);
        return id;
    }

    public static IEnumerable<ImageAsset> Images(this Site site,ImageFolder folder)=>
        site.Library.Where(a=>a.Folder==folder);

    public static void SortUploads(this Site site){
        var converted=new HashSet<string>();
        string Import(string id,ImageFolder folder,string name){
            if(id.StartsWith("/media/"))return id;
            var old=site.Library.Find(a=>a.Id==id);
            var source=old?.Source??id;
            if(!source.StartsWith("data:image/"))return id;
            if(old!=null)converted.Add(id);
            return site.Remember(folder,source,old?.Name??name);
        }
        site.Image=Import(site.Image,ImageFolder.Logos,"Current logo");
        foreach(var shop in Shops.All)
            foreach(var item in site.For(shop).Products)
                item.Cover=Import(item.Cover,shop.Folder(),item.Name);
        foreach(var page in site.Pages)
        foreach(var row in page.Rows)
        for(var i=0;i<row.Count;i++){
            var block=row[i];
            if(block.Kind is not ("Banner" or "Image"))continue;
            var folder=block.Kind=="Banner"?ImageFolder.Banners:ImageFolder.Content;
            var id=Import(block.Url,folder,page.Title+" "+block.Kind.ToLowerInvariant());
            if(id!=block.Url)row[i]=new Block(block.Kind,block.Text,id,block.Caption){BannerHeight=block.BannerHeight};
        }
        foreach(var block in site.Pages.SelectMany(p=>p.Rows).SelectMany(r=>r)){
            converted.Remove(block.Url);
            if(block.Hero!=null)converted.Remove(block.Hero.Portrait);
        }
        foreach(var project in site.Projects)converted.Remove(project.Cover);
        site.Library.RemoveAll(a=>converted.Contains(a.Id));
    }

    // Keep site.json portable. Rebuild the public image files from saved uploads.
    public static void WriteImages(this Site site,string root){
        foreach(var folder in Enum.GetValues<ImageFolder>()){
            var directory=Path.Combine(root,folder.DirectoryName());
            Directory.CreateDirectory(directory);
            foreach(var asset in site.Images(folder)){
                var (bytes,name)=Decode(asset.Source);
                var path=Path.Combine(directory,name);
                if(File.Exists(path))continue;
                File.WriteAllBytes(path+".tmp",bytes);
                File.Move(path+".tmp",path);
            }
        }
    }
}
