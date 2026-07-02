using EmailCapturePro.Application.DTOs;

namespace EmailCapturePro.Application.Abstractions;

public interface IMFilesService
{
    Task<MFilesObjectCreationResult> CreateDocumentAsync(MFilesDocumentCreateRequest request, CancellationToken cancellationToken = default);
    Task StartWorkflowAsync(string vaultId, int objectId, int workflowId, int stateId, CancellationToken cancellationToken = default);
    Task<bool> ObjectExistsByHashAsync(string vaultId, string fileHash, CancellationToken cancellationToken = default);
}
