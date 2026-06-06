using BusinessObjects.Common;
using BusinessObjects.Enums;
using Microsoft.Extensions.Configuration;
using Services.Interfaces;
using Services.Models;

namespace Services.Implementations
{
    public class MockThreeDGenerationService : IThreeDGenerationService
    {
        private readonly IConfiguration _configuration;

        public MockThreeDGenerationService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public Task<ServiceResult<ThreeDGenerationResult>> StartFromImageAsync(ThreeDGenerationRequest request)
        {
            var result = BuildCompletedResult($"mock-{Guid.NewGuid():N}");
            return Task.FromResult(ServiceResult<ThreeDGenerationResult>.Ok(result, "Mock 3D generation completed."));
        }

        public Task<ServiceResult<ThreeDGenerationResult>> RefreshStatusAsync(string externalTaskId)
        {
            var result = BuildCompletedResult(externalTaskId);
            return Task.FromResult(ServiceResult<ThreeDGenerationResult>.Ok(result, "Mock 3D generation status refreshed."));
        }

        private ThreeDGenerationResult BuildCompletedResult(string externalTaskId)
        {
            return new ThreeDGenerationResult
            {
                Provider = "Mock3D",
                ExternalTaskId = externalTaskId,
                Status = ThreeDAssetStatus.Completed,
                ModelUrl = _configuration["ExternalApis:Tripo3D:MockModelUrl"] ?? "/models/sample.glb",
                PreviewImageUrl = _configuration["ExternalApis:Tripo3D:MockPreviewImageUrl"],
                Format = "GLB",
                RawResponse = "{\"provider\":\"Mock3D\",\"status\":\"completed\"}",
                CompletedAt = DateTime.UtcNow
            };
        }
    }
}
