using Vaslim.Models;

namespace Vaslim.Services;

public interface IGameCatalog
{
    IReadOnlyList<GameCategory> GetCategories();
}
