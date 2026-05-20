using LinkShortener.Application.Qr;
using QRCoder;

namespace LinkShortener.Infrastructure.Qr;

public class QrCodeGenerator : IQrCodeGenerator
{
    public byte[] GeneratePng(string content, int pixelsPerModule = 20)
    {
        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("Content não pode ser vazio.", nameof(content));

        var clamped = Math.Clamp(pixelsPerModule, 1, 50);

        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        using var png = new PngByteQRCode(data);
        return png.GetGraphic(clamped);
    }
}
