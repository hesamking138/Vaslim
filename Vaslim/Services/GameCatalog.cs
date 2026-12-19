using Vaslim.Models;

namespace Vaslim.Services;

/// <summary>Static list of games / cloud providers and the hosts to ping for each.</summary>
public sealed class GameCatalog : IGameCatalog
{
    private readonly IReadOnlyList<GameCategory> _categories = new List<GameCategory>
    {
        new("Fortnite", new List<GameServer>
        {
            new("North America", "NA-East", "ping-nae.ds.on.epicgames.com"),
            new("North America", "NA-Central", "ping-nac.ds.on.epicgames.com"),
            new("North America", "NA-West", "ping-naw.ds.on.epicgames.com"),
            new("Europe", "EU", "ping-eu.ds.on.epicgames.com"),
            new("Oceania", "Oceania", "ping-oce.ds.on.epicgames.com"),
            new("Brazil", "Brazil", "ping-br.ds.on.epicgames.com"),
            new("Asia", "Asia", "ping-asia.ds.on.epicgames.com"),
            new("Middle East", "ME", "ping-me.ds.on.epicgames.com"),
        }),
        new("World of Warcraft", new List<GameServer>
        {
            new("World of Warcraft", "Europe", "eu.actual.battle.net"),
        }),
        new("Minecraft", new List<GameServer>
        {
            new("Mojang", "Unknown", "sessionserver.mojang.com"),
        }),
        new("Overwatch 2", new List<GameServer>
        {
            new("Battle.net", "Europe", "eu.actual.battle.net"),
        }),
        new("War Thunder", new List<GameServer>
        {
            new("warthunder.com", "Europe", "warthunder.com"),
        }),
        new("Roblox", new List<GameServer>
        {
            new("Roblox", "Europe", "gamejoin.roblox.com"),
        }),
        new("League of Legends", new List<GameServer>
        {
            new("LOL EUW1", "Europe", "euw1.lol.riotgames.com"),
        }),
        new("Amazon Web Services", new List<GameServer>
        {
            new("Frankfurt", "Europe", "ec2.eu-central-1.amazonaws.com"),
            new("Ohio", "North America", "ec2.us-east-2.amazonaws.com"),
            new("Tokyo", "Asia", "ec2.ap-northeast-1.amazonaws.com"),
            new("UAE", "Middle East", "ec2.me-central-1.amazonaws.com"),
        }),
        new("Microsoft Azure", new List<GameServer>
        {
            new("Germany", "Europe", "germanywestcentral.cloudapp.azure.com"),
            new("Central US", "North America", "centralus.cloudapp.azure.com"),
            new("Southeast Asia", "Asia", "southeastasia.cloudapp.azure.com"),
            new("UAE", "Middle East", "uaenorth.cloudapp.azure.com"),
        }),
    };

    public IReadOnlyList<GameCategory> GetCategories() => _categories;
}
