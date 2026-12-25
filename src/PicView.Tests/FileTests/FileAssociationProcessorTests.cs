using PicView.Core.FileAssociations;

namespace PicView.Tests.FileTests;

public class FileAssociationProcessorTests
{
    [Fact]
    public async Task HandleDirectAssociations_WhenOneRegistrationFails_ReturnsFalseAndContinues()
    {
        var service = new FakeFileAssociationService { FailRegistrationFor = ".jpg" };
        FileAssociationManager.Initialize(service);
        using var group = new FileTypeGroup("Test", [
            new FileTypeItem("JPEG", [".jpg"]),
            new FileTypeItem("PNG", [".png"])
        ]);

        var result = await FileAssociationProcessor.HandleDirectAssociations([group]);

        Assert.False(result);
        Assert.Equal([".jpg", ".png"], service.Registered);
    }

    [Fact]
    public async Task HandleDirectAssociations_WhenUnregistrationFails_ReturnsFalseAndContinues()
    {
        var service = new FakeFileAssociationService { FailUnregistrationFor = ".png" };
        service.Associated.Add(".png");
        service.Associated.Add(".jpg");
        FileAssociationManager.Initialize(service);
        using var group = new FileTypeGroup("Test", [
            new FileTypeItem("PNG", [".png"], false),
            new FileTypeItem("JPEG", [".jpg"], false)
        ]);

        var result = await FileAssociationProcessor.HandleDirectAssociations([group]);

        Assert.False(result);
        Assert.Equal([".png", ".jpg"], service.Unregistered);
    }

    [Fact]
    public async Task HandleDirectAssociations_WhenUncheckingFormatThatWasNotAssociated_Succeeds()
    {
        var service = new FakeFileAssociationService();
        FileAssociationManager.Initialize(service);
        using var group = new FileTypeGroup("Test", [
            new FileTypeItem("PNG", [".png"], false)
        ]);

        var result = await FileAssociationProcessor.HandleDirectAssociations([group]);

        Assert.True(result);
        Assert.Empty(service.Unregistered);
    }

    [Fact]
    public async Task HandleDirectAssociations_WhenAllOperationsSucceed_ReturnsTrue()
    {
        var service = new FakeFileAssociationService();
        FileAssociationManager.Initialize(service);
        using var group = new FileTypeGroup("Test", [
            new FileTypeItem("PNG", [".png"])
        ]);

        var result = await FileAssociationProcessor.HandleDirectAssociations([group]);

        Assert.True(result);
        Assert.Equal([".png"], service.Registered);
    }

    private sealed class FakeFileAssociationService : IFileAssociationService
    {
        public HashSet<string> Associated { get; } = new(StringComparer.OrdinalIgnoreCase);
        public string? FailRegistrationFor { get; init; }
        public string? FailUnregistrationFor { get; init; }
        public List<string> Registered { get; } = [];
        public List<string> Unregistered { get; } = [];

        public Task<bool> RegisterFileAssociation(string extension, string description)
        {
            Registered.Add(extension);
            if (string.Equals(extension, FailRegistrationFor, StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(false);
            }

            Associated.Add(extension);
            return Task.FromResult(true);
        }

        public Task<bool> UnregisterFileAssociation(string extension)
        {
            Unregistered.Add(extension);
            if (string.Equals(extension, FailUnregistrationFor, StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(false);
            }

            Associated.Remove(extension);
            return Task.FromResult(true);
        }

        public Task<bool> IsFileAssociated(string extension) =>
            Task.FromResult(Associated.Contains(extension));
    }
}