using BootcampCLTNoviembre.Application.Abstractions.Messaging;
using Microsoft.Extensions.DependencyInjection;

namespace BootcampCLTNoviembre.Application.Messaging;

// Busca el handler de cada request en el contenedor y lo ejecuta envuelto en los behaviors.
internal sealed class Sender(IServiceProvider serviceProvider) : ISender
{
    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        var dispatcherType = typeof(Dispatcher<,>).MakeGenericType(request.GetType(), typeof(TResponse));
        var dispatcher = (IDispatcher<TResponse>)Activator.CreateInstance(dispatcherType)!;
        return dispatcher.Dispatch(request, serviceProvider, cancellationToken);
    }

    private interface IDispatcher<TResponse>
    {
        Task<TResponse> Dispatch(object request, IServiceProvider services, CancellationToken cancellationToken);
    }

    private sealed class Dispatcher<TRequest, TResponse> : IDispatcher<TResponse>
        where TRequest : IRequest<TResponse>
    {
        public Task<TResponse> Dispatch(object request, IServiceProvider services, CancellationToken cancellationToken)
        {
            var typedRequest = (TRequest)request;
            var handler = services.GetRequiredService<IRequestHandler<TRequest, TResponse>>();

            RequestHandlerDelegate<TResponse> next = () => handler.Handle(typedRequest, cancellationToken);

            // El primer behavior registrado queda por fuera de todos.
            foreach (var behavior in services.GetServices<IPipelineBehavior<TRequest, TResponse>>().Reverse())
            {
                var current = next;
                next = () => behavior.Handle(typedRequest, current, cancellationToken);
            }

            return next();
        }
    }
}
