namespace Maskan.API.Services
{
    public class FileService : IFileService
    {
        private readonly IWebHostEnvironment _env; 
        private static readonly string[] AllowedExtensions = [".jpg" , ".jpeg" , ".png" , ".webp"];
        public FileService(IWebHostEnvironment env) => _env = env; 
        public async Task<string> SaveImageAsync (IFormFile file , string folderName)
        {
            if (file.Length == 0 || file.Length > 10 * 1024 * 1024) throw new ArgumentException ("Image size must be between 1 byte and 10 MB.");
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext)) throw new ArgumentException("Invalid image format. Allowed: jpg , jpeg , png , webp");
            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var uploadsFolder = Path.Combine(webRoot, "uploads" , folderName);
            Directory.CreateDirectory(uploadsFolder);
            var uniqueName = $"{Guid.NewGuid()}{ext}";
            var filePath = Path.Combine(uploadsFolder, uniqueName);
            using var stream = new FileStream(filePath, FileMode.Create); 
            await file.CopyToAsync(stream);
            return $"/uploads/{folderName}/{uniqueName}"; 
        }

        public void DeleteFile(string? relativeUrl)
        {
            if (string.IsNullOrWhiteSpace(relativeUrl)) return;
            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var uploadsRoot = Path.GetFullPath(Path.Combine(webRoot, "uploads"));
            var cleanRelative = relativeUrl.Trim().TrimStart('/', '\\').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.GetFullPath(Path.Combine(webRoot, cleanRelative));
            if (!fullPath.StartsWith(uploadsRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))return;
            if (File.Exists(fullPath)) File.Delete(fullPath);
        }


    }
}
