using Microsoft.AspNetCore.Mvc;

namespace TestInfotecs.Dtos
{
    public class UploadRequest
    {
        [FromForm(Name = "file")]
        public required IFormFile File { get; set; }
    }
}
