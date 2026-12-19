namespace Vaslim.Models;

public sealed record GameCategory(string GameTitle, IReadOnlyList<GameServer> Servers);
