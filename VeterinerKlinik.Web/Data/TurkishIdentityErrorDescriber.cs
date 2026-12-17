using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinik.Web.Data;

public sealed class TurkishIdentityErrorDescriber : IdentityErrorDescriber
{
    // Identity'nin yinelenen e-posta hatasını kullanıcıya Türkçe ve anlaşılır biçimde anlatır.
    public override IdentityError DuplicateEmail(string email) =>
        new() { Code = nameof(DuplicateEmail), Description = "Bu e-posta adresi zaten kullanılıyor." };

    // Identity'nin yinelenen kullanıcı adı hatasını Türkçe mesaja çevirir.
    public override IdentityError DuplicateUserName(string userName) =>
        new() { Code = nameof(DuplicateUserName), Description = "Bu kullanıcı adı zaten kullanılıyor." };

    // Geçersiz e-posta için Türkçe açıklama döndürür.
    public override IdentityError InvalidEmail(string? email) =>
        new() { Code = nameof(InvalidEmail), Description = "Geçerli bir e-posta adresi girin." };

    // Kısa parola hatasında gereken karakter sayısını da mesaja ekler.
    public override IdentityError PasswordTooShort(int length) =>
        new() { Code = nameof(PasswordTooShort), Description = $"Parola en az {length} karakter olmalıdır." };

    // Parolada rakam eksikse gösterilecek Türkçe mesajı üretir.
    public override IdentityError PasswordRequiresDigit() =>
        new() { Code = nameof(PasswordRequiresDigit), Description = "Parola en az bir rakam içermelidir." };

    // Parolada küçük harf eksikse gösterilecek Türkçe mesajı üretir.
    public override IdentityError PasswordRequiresLower() =>
        new() { Code = nameof(PasswordRequiresLower), Description = "Parola en az bir küçük harf içermelidir." };

    // Parolada büyük harf eksikse gösterilecek Türkçe mesajı üretir.
    public override IdentityError PasswordRequiresUpper() =>
        new() { Code = nameof(PasswordRequiresUpper), Description = "Parola en az bir büyük harf içermelidir." };

    // Diğer Identity hataları için genel Türkçe mesaj verir.
    public override IdentityError DefaultError() =>
        new() { Code = nameof(DefaultError), Description = "İşlem sırasında bir hata oluştu." };
}
