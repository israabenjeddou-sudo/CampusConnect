namespace CampusConnect.Services.Events;

public interface IApplicationEventObserver<in TEvent>
{
    Task HandleAsync(TEvent applicationEvent, CancellationToken cancellationToken = default);
}
