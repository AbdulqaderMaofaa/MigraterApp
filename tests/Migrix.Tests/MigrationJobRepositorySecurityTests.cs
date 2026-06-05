using FluentAssertions;
using Migrix.Application.DTOs;
using Migrix.Application.Interfaces;
using Migrix.Domain.Enums;
using Migrix.Domain.ValueObjects;
using Migrix.Infrastructure.Repositories;
using Moq;

namespace Migrix.Tests;

public sealed class MigrationJobRepositorySecurityTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly Mock<IStorageService> _storage = new();

    public MigrationJobRepositorySecurityTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "MigrixTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);

        _storage.Setup(s => s.BasePath).Returns(_tempRoot);
        _storage.Setup(s => s.EncryptString(It.IsAny<string>()))
            .Returns<string>(plain => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"enc:{plain}")));
        _storage.Setup(s => s.DecryptString(It.IsAny<string>()))
            .Returns<string>(cipher =>
            {
                var decoded = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(cipher));
                return decoded.StartsWith("enc:") ? decoded["enc:".Length..] : decoded;
            });
    }

    [Fact]
    public async Task SaveAsync_EncryptsPasswordOnDisk_AndDecryptsOnReload()
    {
        var repo = new MigrationJobRepository(_storage.Object);
        var job = new MigrationJobState
        {
            Request = new MigrationRequest
            {
                JobName = "Secure job",
                ConnectionConfig = new ConnectionConfig
                {
                    Server = "localhost",
                    Database = "Legacy",
                    Password = "Secret123!",
                    Provider = DatabaseProvider.SqlServer
                },
                LegacyTableName = "vw_Migrix_Products"
            }
        };

        await repo.SaveAsync(job);

        var filePath = Path.Combine(_tempRoot, "Jobs", $"job_{job.Id:N}.json");
        File.Exists(filePath).Should().BeTrue();
        var rawJson = File.ReadAllText(filePath);
        rawJson.Should().Contain("dpapi:");
        rawJson.Should().NotContain("Secret123!");

        var reloaded = new MigrationJobRepository(_storage.Object);
        var loaded = await reloaded.GetByIdAsync(job.Id);
        loaded.Request.ConnectionConfig.Password.Should().Be("Secret123!");
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempRoot))
                Directory.Delete(_tempRoot, recursive: true);
        }
        catch
        {
            // best effort cleanup
        }
    }
}
