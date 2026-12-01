// GEORGE.Server/DTOs/ImportDto.cs
namespace GEORGE.Server.DTOs;

public class ImportDto
{
    public string Json { get; set; } = string.Empty;
    public bool ReplaceAll { get; set; } = true;
}