namespace Waffar.Data;

public static class Images
{
    public static async Task<string?> Save(IFormFile? file, IWebHostEnvironment env)
    {
        if (file == null || file.Length == 0 || file.Length > 2_000_000) return null;
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext is not (".jpg" or ".jpeg" or ".png" or ".webp")) return null;
        var dir = Path.Combine(env.WebRootPath, "uploads");
        Directory.CreateDirectory(dir);
        var name = $"{Guid.NewGuid()}{ext}";
        await using var stream = File.Create(Path.Combine(dir, name));
        await file.CopyToAsync(stream);
        return "/uploads/" + name;
    }
}
