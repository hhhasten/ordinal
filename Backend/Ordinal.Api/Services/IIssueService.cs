using Ordinal.Api.DTOs;

namespace Ordinal.Api.Services;

public interface IIssueService
{
    Task<IssueResponse> CreateAsync(CreateIssueRequest request, int userId);
    Task<IssueResponse> GetAsync(int id, int userId);
    Task<List<IssueResponse>> GetByBoardIdAsync(int boardId, int userId);
    Task DeleteAsync(int id, int userId);
    Task<IssueResponse> UpdateAsync(int id, UpdateIssueRequest request, int userId, uint? expectedVersion = null);
    Task<IssueResponse> MoveAsync(int id, MoveIssueRequest request, int userId, uint? expectedVersion = null);
}
