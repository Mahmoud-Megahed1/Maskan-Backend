using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http; 
namespace Maskan.API.Common.Attributes
{
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter , AllowMultiple = false)]
    public class AllowedExtensionsAttribute : ValidationAttribute
    {
        private readonly string[] _extensions;
        private readonly int _maxFileSizeInMb; 
        public AllowedExtensionsAttribute(string[] extensions, int maxFileSizeInMb)
        {
            _extensions = extensions;
            _maxFileSizeInMb = maxFileSizeInMb;
        }
        protected override ValidationResult? IsValid (object? value , ValidationContext validationContext)
        {
            var files = value switch
            {
                IEnumerable<IFormFile> list => list,
                IFormFile single => [single],
                _ => []
            }; 
            foreach ( var file in files)
            {
                if (file == null) continue;
                var error = ValidationFile(file, validationContext);
                if (error != null) return error; 
            }
            return ValidationResult.Success;
        }
        private ValidationResult? ValidationFile(IFormFile file, ValidationContext context)
        {
            string[]? memberNames = context.MemberName != null ? [context.MemberName] : null;
            if (file.Length == 0) return new ValidationResult($"File '{file.FileName}' is empty.", memberNames);
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!_extensions.Contains(extension)) return new ValidationResult($"File '{file.FileName}' has an unsupported extension. Allowed extensions are : {string.Join(" ", _extensions)}", memberNames);
            if (file.Length > _maxFileSizeInMb * 1024 * 1024) return new ValidationResult($"File {file.FileName} exceeds the maximum allowed size of {_maxFileSizeInMb} MB.", memberNames);
            return null;
        }
    }
}