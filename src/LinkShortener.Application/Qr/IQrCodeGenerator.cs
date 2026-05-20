namespace LinkShortener.Application.Qr;

public interface IQrCodeGenerator
{
    byte[] GeneratePng(string content, int pixelsPerModule = 20);
}
