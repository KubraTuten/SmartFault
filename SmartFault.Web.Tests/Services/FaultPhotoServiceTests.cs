using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using SmartFault.Web.Helpers;
using SmartFault.Web.Services;

namespace SmartFault.Web.Tests.Services;

// Her test kendi geçici klasöründe çalışır; gerçek storage/ klasörüne dokunulmaz.
public sealed class FaultPhotoServiceTests : IDisposable
{
    private const string FaultId = "FLT-0000TEST";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "sf-photo-tests-" + Guid.NewGuid().ToString("N"));
    private readonly FaultPhotoService _service;

    public FaultPhotoServiceTests()
    {
        Directory.CreateDirectory(_root);
        _service = new FaultPhotoService(new TestEnvironment(_root), NullLogger<FaultPhotoService>.Instance);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private string FaultFolder => FaultPhotoStorage.FolderFor(_root, FaultId);

    // Geçerli bir JPEG imzası (FF D8 FF) ile başlayan küçük dosya.
    private static IFormFile Jpeg(string name)
        => File(name, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46 });

    private static IFormFile File(string name, byte[] content)
        => new FormFile(new MemoryStream(content), 0, content.Length, "photos", name);

    [Fact]
    public async Task Five_valid_files_are_all_saved_under_distinct_names()
    {
        var photos = Enumerable.Range(1, 5).Select(i => Jpeg($"foto{i}.jpg")).ToList();

        var result = await _service.SaveAsync(FaultId, photos);

        Assert.Empty(result.Rejected);
        Assert.Equal(5, result.SavedUrls.Count);
        Assert.Equal(5, result.SavedUrls.Distinct().Count());
        Assert.All(result.SavedUrls, url => Assert.StartsWith($"/uploads/faults/{FaultId}/", url));
        Assert.Equal(5, Directory.GetFiles(FaultFolder).Length);
    }

    [Fact]
    public async Task A_sixth_file_is_rejected_and_nothing_is_saved()
    {
        var photos = Enumerable.Range(1, 6).Select(i => Jpeg($"foto{i}.jpg")).ToList();

        var result = await _service.SaveAsync(FaultId, photos);

        Assert.NotEmpty(result.Rejected);
        Assert.Empty(result.SavedUrls);
        Assert.False(Directory.Exists(FaultFolder));
    }

    [Fact]
    public async Task A_jpg_with_text_content_is_rejected_and_nothing_is_saved()
    {
        var photos = new List<IFormFile>
        {
            Jpeg("gercek.jpg"),
            File("sahte.jpg", Encoding.UTF8.GetBytes("bu bir resim degil"))
        };

        var result = await _service.SaveAsync(FaultId, photos);

        Assert.Single(result.Rejected);
        Assert.Contains("sahte.jpg", result.Rejected[0]);
        Assert.Empty(result.SavedUrls);
        Assert.False(Directory.Exists(FaultFolder));
    }

    [Fact]
    public async Task DeleteFolderAsync_removes_the_fault_folder()
    {
        await _service.SaveAsync(FaultId, new List<IFormFile> { Jpeg("a.jpg"), Jpeg("b.jpg") });
        Assert.True(Directory.Exists(FaultFolder));

        await _service.DeleteFolderAsync(FaultId);

        Assert.False(Directory.Exists(FaultFolder));
    }

    [Fact]
    public async Task DeleteFilesAsync_removes_only_the_given_files()
    {
        var first = await _service.SaveAsync(FaultId, new List<IFormFile> { Jpeg("eski.jpg") });
        var second = await _service.SaveAsync(FaultId, new List<IFormFile> { Jpeg("yeni1.jpg"), Jpeg("yeni2.jpg") });

        await _service.DeleteFilesAsync(FaultId, second.SavedUrls);

        var remaining = Directory.GetFiles(FaultFolder).Select(Path.GetFileName).ToList();
        Assert.Single(remaining);
        Assert.EndsWith(remaining[0]!, first.SavedUrls[0]);
    }

    private sealed class TestEnvironment : IWebHostEnvironment
    {
        public TestEnvironment(string contentRoot) => ContentRootPath = contentRoot;

        public string ContentRootPath { get; set; }
        public string WebRootPath { get; set; } = "";
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "SmartFault.Web.Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
