using System.Collections.Concurrent;
using System.Threading.Channels;
using Auth0rize.Domain.ValueObjects;

namespace Auth0rize.Infrastructure.Notifications;

public sealed class LoginNotificationBroker : ILoginNotificationBroker
{
    private readonly ConcurrentDictionary<Guid, Subscriber> _subscribers = new();

    public void Publish(LoginNotification notification)
    {
        foreach (var subscriber in _subscribers.Values)
        {
            // Los suscriptores lentos descartan los eventos más antiguos en lugar de bloquear el login.
            if (subscriber.Filter is not null && !subscriber.Filter(notification)) continue;

            subscriber.Channel.Writer.TryWrite(notification);
        }
    }

    public LoginNotificationSubscription Subscribe(Func<LoginNotification, bool>? filter = null)
    {
        var id = Guid.NewGuid();
        var channel = Channel.CreateBounded<LoginNotification>(new BoundedChannelOptions(50)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });

        _subscribers[id] = new Subscriber(filter, channel);
        return new LoginNotificationSubscription(channel.Reader, () =>
        {
            if (_subscribers.TryRemove(id, out var removed))
            {
                removed.Channel.Writer.TryComplete();
            }
        });
    }

    private sealed record Subscriber(Func<LoginNotification, bool>? Filter, Channel<LoginNotification> Channel);
}

public sealed class LoginNotificationSubscription : IDisposable
{
    private readonly Action _unsubscribe;
    private bool _disposed;

    public LoginNotificationSubscription(ChannelReader<LoginNotification> reader, Action unsubscribe)
    {
        Reader = reader;
        _unsubscribe = unsubscribe;
    }

    public ChannelReader<LoginNotification> Reader { get; }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _unsubscribe();
    }
}
