namespace LocalMind.Modules.Search.Application;

public sealed record SearchQuery(string Query, int Limit = 5);
