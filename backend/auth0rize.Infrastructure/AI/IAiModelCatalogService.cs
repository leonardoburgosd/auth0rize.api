namespace Auth0rize.Infrastructure.AI;

public interface IAiModelCatalogService
{
    Task<AiModelsResponse> ListAsync(AiModelsRequest request, CancellationToken cancellationToken = default);
}
