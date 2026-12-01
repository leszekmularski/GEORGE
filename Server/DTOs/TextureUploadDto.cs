namespace GEORGE.Server.DTOs;

public class TextureUploadDto
{
    // Base64 bez prefiksu "data:image/jpeg;base64,"
    public string Base64 { get; set; } = string.Empty;
}

// ⭐ NOWE – odpowiedź z serwera jako obiekt (zawsze JSON)
public class TextureResponseDto
{
    public string Path { get; set; } = string.Empty;
}