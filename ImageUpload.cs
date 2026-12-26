using Microsoft.AspNetCore.Components.Forms;
namespace Walter;

internal static class ImageUpload
{
    internal static async Task<string> ReadAsync(IBrowserFile file){
        const int limit=1024*1024;
        if(file.Size is 0 or >limit || file.ContentType is not ("image/png" or "image/jpeg" or "image/webp"))
            throw new InvalidDataException("Choose a PNG, JPEG or WebP image up to 1 MB.");
        await using var stream=file.OpenReadStream(limit);
        using var buffer=new MemoryStream();
        await stream.CopyToAsync(buffer);
        var data=buffer.ToArray();
        if(!HasSignature(data,file.ContentType))
            throw new InvalidDataException("The file does not match its image format.");
        return $"data:{file.ContentType};base64,"+Convert.ToBase64String(data);
    }
    static bool HasSignature(ReadOnlySpan<byte> bytes,string mime)=>mime switch{
        "image/png"=>bytes.StartsWith(new byte[]{137,80,78,71,13,10,26,10}),
        "image/jpeg"=>bytes.StartsWith(new byte[]{255,216,255}),
        "image/webp"=>bytes.Length>=12 && bytes.StartsWith("RIFF"u8) && bytes[8..].StartsWith("WEBP"u8),
        _=>false
    };
}
