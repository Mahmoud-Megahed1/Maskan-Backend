namespace Maskan.API.Services
{
    public class FileService : IFileService
    {
        private readonly IWebHostEnvironment _env;
        private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
        private static readonly HashSet<string> AllowedFolders = new(StringComparer.OrdinalIgnoreCase) { "avatars", "properties" };

        public FileService(IWebHostEnvironment env) => _env = env;

        public async Task<string> SaveImageAsync(IFormFile file, string folderName)
        {
            if (!AllowedFolders.Contains(folderName))
                throw new ArgumentException("Invalid upload folder.");

            if (file.Length == 0 || file.Length > 10 * 1024 * 1024)
                throw new ArgumentException("Image size must be between 1 byte and 10 MB.");

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
                throw new ArgumentException("Invalid image format. Allowed: jpg, jpeg, png, webp.");

            if (!await HasValidImageSignatureAsync(file, ext))
                throw new ArgumentException("File content does not match a valid image signature.");

            var safeFolder = folderName.ToLowerInvariant();
            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var uploadsFolder = Path.Combine(webRoot, "uploads", safeFolder);
            Directory.CreateDirectory(uploadsFolder);

            var uniqueName = $"{Guid.NewGuid()}{ext}";
            var filePath = Path.Combine(uploadsFolder, uniqueName);
            await using var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous);
            await file.CopyToAsync(stream);
            return $"/uploads/{safeFolder}/{uniqueName}";
        }

        public void DeleteFile(string? relativeUrl)
        {
            if (string.IsNullOrWhiteSpace(relativeUrl)) return;
            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var uploadsRoot = Path.GetFullPath(Path.Combine(webRoot, "uploads"));
            var cleanRelative = relativeUrl.Trim().TrimStart('/', '\\').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.GetFullPath(Path.Combine(webRoot, cleanRelative));
            if (!fullPath.StartsWith(uploadsRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return;
            if (File.Exists(fullPath)) File.Delete(fullPath);
        }

        private static async Task<bool> HasValidImageSignatureAsync(IFormFile file, string ext)
        {
            var header = new byte[12];
            await using var stream = file.OpenReadStream();
            var read = await stream.ReadAsync(header.AsMemory(0, header.Length));

            if (ext is ".jpg" or ".jpeg")
                return read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;

            if (ext == ".png")
                return read >= 8
                    && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                    && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A;

            if (ext == ".webp")
                return read >= 12
                    && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                    && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;

            return false;
        }
    }
}
