namespace VeterinerKlinik.Web.Models;

// Hata ekranında isteği takip etmeye yarayan numarayı taşır.
public class ErrorViewModel
{
    public string? RequestId { get; set; }

    // Numara varsa görünümde gösterilmesi gerektiğini bildirir.
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
