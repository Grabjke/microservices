using CSharpFunctionalExtensions;
using SharedKernel;

namespace Core.Abstractions;

public interface ICommandHandler<TResponse, in TCommand>
    where TCommand : ICommand
{
    public Task<Result<TResponse, Errors>> Handle(TCommand command, CancellationToken cancellationToken = default);
}

public interface ICommandHandler<in TCommand>
    where TCommand : ICommand
{
    public Task<UnitResult<Errors>> Handle(TCommand command, CancellationToken cancellationToken = default);
}