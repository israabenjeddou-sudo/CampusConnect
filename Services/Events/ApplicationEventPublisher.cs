using Microsoft.Extensions.DependencyInjection;

namespace CampusConnect.Services.Events;

public sealed class ApplicationEventPublisher(IServiceProvider serviceProvider) : IApplicationEventPublisher
{
    public async Task PublishAsync<TEvent>(TEvent applicationEvent, CancellationToken cancellationToken = default)
    {
        var observers = serviceProvider.GetServices<IApplicationEventObserver<TEvent>>().ToArray();
        if (observers.Length == 0)
        {
            throw new InvalidOperationException($"No observer is registered for {typeof(TEvent).Name}.");
        }

        foreach (var observer in observers)
        {
            await observer.HandleAsync(applicationEvent, cancellationToken);
        }
    }
}
