namespace LezoHub.Models;

public sealed class HubAccount
{
    public string Id { get; set; } = System.Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "New account";
    public string BotExecutable { get; set; } = string.Empty;
    public string Profile { get; set; } = "Default";
    public string Account { get; set; } = string.Empty;
    public string Character { get; set; } = string.Empty;
}
