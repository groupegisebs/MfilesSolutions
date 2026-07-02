using System.Collections.Concurrent;
using EmailCapturePro.Application.Abstractions;
using EmailCapturePro.Application.DTOs;
using EmailCapturePro.Application.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EmailCapturePro.Infrastructure.MFiles;

public class MockMFilesService : IMFilesService
{
    private static readonly ConcurrentDictionary<string, HashSet<string>> HashesByVault = new();
    private static int _objectIdCounter = 1000;
    private readonly ILogger<MockMFilesService> _logger;

    public MockMFilesService(ILogger<MockMFilesService> logger) => _logger = logger;

    public Task<MFilesObjectCreationResult> CreateDocumentAsync(MFilesDocumentCreateRequest request, CancellationToken cancellationToken = default)
    {
        var objectId = Interlocked.Increment(ref _objectIdCounter);
        var vaultHashes = HashesByVault.GetOrAdd(request.VaultId, _ => []);
        vaultHashes.Add(request.FileHash);

        _logger.LogInformation(
            "Mock M-Files created object {ObjectId} in vault {VaultId} for {Title}",
            objectId, request.VaultId, request.Title);

        return Task.FromResult(new MFilesObjectCreationResult(true, objectId, null));
    }

    public Task StartWorkflowAsync(string vaultId, int objectId, int workflowId, int stateId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Mock M-Files started workflow {WorkflowId} state {StateId} for object {ObjectId}", workflowId, stateId, objectId);
        return Task.CompletedTask;
    }

    public Task<bool> ObjectExistsByHashAsync(string vaultId, string fileHash, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(HashesByVault.TryGetValue(vaultId, out var hashes) && hashes.Contains(fileHash));
    }
}

public class MFilesRestService : IMFilesService
{
    private readonly HttpClient _httpClient;
    private readonly MFilesOptions _options;
    private readonly ILogger<MFilesRestService> _logger;

    public MFilesRestService(HttpClient httpClient, IOptions<MFilesOptions> options, ILogger<MFilesRestService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<MFilesObjectCreationResult> CreateDocumentAsync(MFilesDocumentCreateRequest request, CancellationToken cancellationToken = default)
    {
        // Placeholder for M-Files REST API integration.
        // Future: authenticate, upload file, set properties, check in object.
        _logger.LogWarning("MFilesRestService is a stub. Enable UseMockService=true for MVP or implement REST calls.");
        await Task.CompletedTask;
        return new MFilesObjectCreationResult(false, null, "M-Files REST integration not yet implemented.");
    }

    public Task StartWorkflowAsync(string vaultId, int objectId, int workflowId, int stateId, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task<bool> ObjectExistsByHashAsync(string vaultId, string fileHash, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);
}
