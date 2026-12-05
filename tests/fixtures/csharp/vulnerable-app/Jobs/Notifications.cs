namespace VulnerableApp.Jobs;

public sealed class Notifications
{
    public event EventHandler? Queued;

    public async void SendWelcomeEmail(string address) => await DeliverAsync(address);

    public void SendBatch(List<string> addresses) =>
        addresses.ForEach(async address => await DeliverAsync(address));

    // Safe: Task-returning method, standard event handlers, and Func<Task> lambda.
    public async Task DeliverAsync(string address)
    {
        await Task.Yield();
        _ = address;
    }

    public void Wire() => Queued += async (sender, e) => await DeliverAsync("event@example.com");

    public async void OnQueued(object? sender, EventArgs e) => await DeliverAsync("handler@example.com");

    public Task QueueInBackground(string address) => Task.Run(async () => await DeliverAsync(address));
}
