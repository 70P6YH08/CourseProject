using System.Collections.Concurrent;

namespace ReplicaWebApp;

public class ChatUpdates
{
    private readonly ConcurrentDictionary<string, Guid> connections = new();

    public bool Online(Guid user)
        => connections.Values.Contains(user);

    public void Connect(string circuit, Guid user)
        => connections[circuit] = user;

    public void Disconnect(string circuit)
        => connections.TryRemove(circuit, out _);

    private readonly ConcurrentDictionary<Guid, (Guid User, Action Refresh)> listeners = new();

    public Guid Subscribe(Guid user, Action refresh)
    {
        var key = Guid.NewGuid();
        listeners[key] = (user, refresh);
        return key;
    }

    public void Remove(Guid subscription)
        => listeners.TryRemove(subscription, out _);

    public void Notify(IEnumerable<Guid> users)
    {
        var targets = users.ToHashSet();
        foreach (var listener in listeners.Values)
            if (targets.Contains(listener.User))
                listener.Refresh();
    }
}
