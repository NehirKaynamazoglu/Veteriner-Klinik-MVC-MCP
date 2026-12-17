using Microsoft.AspNetCore.Http;

namespace VeterinerKlinik.Web.Models;

public static class FotoDosyasiKurallari
{
    // Fotoğraflar için ortak dosya boyutu sınırı; yükleme ve mevcut dosya kontrollerinde kullanılır.
    public const long MaksimumBoyutBayt = 5 * 1024 * 1024;

    // Yüklenen fotoğrafın uzantısını, boyutunu ve gerçek dosya içeriğini kontrol eder; hata yoksa null döner.
    public static string? YuklemeHatasi(IFormFile? foto)
    {
        if (foto is null || (foto.Length == 0 && string.IsNullOrWhiteSpace(foto.FileName)))
        {
            return null;
        }

        if (foto.Length == 0)
        {
            return "Fotoğraf dosyası boş olamaz.";
        }

        if (foto.Length > MaksimumBoyutBayt)
        {
            return "Fotoğraf en fazla 5 MB olabilir.";
        }

        var extension = Path.GetExtension(foto.FileName);
        var expectedContentType = extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => null
        };
        if (expectedContentType is null)
        {
            return "Yalnızca .jpg, .jpeg, .png veya .webp fotoğraflar yüklenebilir.";
        }

        using var stream = foto.OpenReadStream();
        Span<byte> header = stackalloc byte[16];
        var bytesRead = stream.Read(header);
        return IcerikTuruBul(header[..bytesRead]) == expectedContentType
            ? null
            : "Fotoğraf içeriği dosya uzantısıyla eşleşmiyor veya geçerli bir görsel değil.";
    }

    // Diskte bulunan fotoğrafın boyutunun ve görsel başlığının geçerli olup olmadığını kontrol eder.
    public static bool MevcutDosyaGecerliMi(string path)
    {
        var info = new FileInfo(path);
        if (!info.Exists || info.Length is <= 0 or > MaksimumBoyutBayt)
        {
            return false;
        }

        using var stream = File.OpenRead(path);
        Span<byte> header = stackalloc byte[16];
        var bytesRead = stream.Read(header);
        return IcerikTuruBul(header[..bytesRead]) is not null;
    }

    // Dosyanın ilk baytlarından JPEG, PNG veya WEBP türünü anlamaya çalışır.
    private static string? IcerikTuruBul(ReadOnlySpan<byte> header)
    {
        if (header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
        {
            return "image/jpeg";
        }

        if (header.Length >= 8
            && header[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        {
            return "image/png";
        }

        if (header.Length >= 12
            && header[..4].SequenceEqual("RIFF"u8)
            && header.Slice(8, 4).SequenceEqual("WEBP"u8))
        {
            return "image/webp";
        }

        if (header.Length >= 12
            && header.Slice(4, 4).SequenceEqual("ftyp"u8)
            && (header.Slice(8, 4).SequenceEqual("avif"u8)
                || header.Slice(8, 4).SequenceEqual("avis"u8)
                || header.Slice(8, 4).SequenceEqual("mif1"u8)))
        {
            return "image/avif";
        }

        if (header.Length >= 6
            && (header[..6].SequenceEqual("GIF87a"u8) || header[..6].SequenceEqual("GIF89a"u8)))
        {
            return "image/gif";
        }

        if (header.Length >= 2 && header[..2].SequenceEqual("BM"u8))
        {
            return "image/bmp";
        }

        return null;
    }
}
