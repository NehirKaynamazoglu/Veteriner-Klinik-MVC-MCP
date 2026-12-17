using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace VeterinerKlinik.Web.Models.ViewModels;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class FotoDosyasiAttribute : ValidationAttribute
{
    // Formdaki fotoğraf alanını ortak dosya kurallarına göre denetleyip kullanıcıya hata sonucu verir.
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not null and not IFormFile)
        {
            return new ValidationResult("Geçersiz fotoğraf dosyası.");
        }

        var error = FotoDosyasiKurallari.YuklemeHatasi(value as IFormFile);
        return error is null ? ValidationResult.Success : new ValidationResult(error);
    }
}
