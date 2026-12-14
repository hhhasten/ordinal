using Ordinal.Api.DTOs;

namespace Ordinal.Api.Services;

public interface IBoardService
{
    Task<BoardResponse> CreateAsync(CreateBoardRequest request, int userId);
    Task<List<BoardResponse>> GetAllAsync(int userId);
    Task<BoardResponse> GetAsync(int id, int userId);
    Task DeleteAsync(int id, int userId);
    Task<BoardResponse> UpdateAsync(UpdateBoardRequest request, int userId);
}
