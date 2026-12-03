namespace Maskan.API.Services
{
    public interface IFileService
    {
        Task<string> SaveImageAsync(IFormFile file, string folderName) ; 
        void DeleteFile(string? relativeUrl);

    }
}
