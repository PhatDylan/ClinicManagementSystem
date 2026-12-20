using Microsoft.AspNetCore.Components.Server.Circuits;

namespace Hospital.BlazorServer.Services;

public sealed class CircuitLogger : CircuitHandler
{
    public override Task OnCircuitOpenedAsync(
        Circuit circuit,
        CancellationToken cancellationToken)
    {
        Console.WriteLine(
            $"[CIRCUIT] OPENED: {circuit.Id}");

        return Task.CompletedTask;
    }

    public override Task OnConnectionUpAsync(
        Circuit circuit,
        CancellationToken cancellationToken)
    {
        Console.WriteLine(
            $"[CIRCUIT] CONNECTION UP: {circuit.Id}");

        return Task.CompletedTask;
    }

    public override Task OnConnectionDownAsync(
        Circuit circuit,
        CancellationToken cancellationToken)
    {
        Console.WriteLine(
            $"[CIRCUIT] CONNECTION DOWN: {circuit.Id}");

        return Task.CompletedTask;
    }

    public override Task OnCircuitClosedAsync(
        Circuit circuit,
        CancellationToken cancellationToken)
    {
        Console.WriteLine(
            $"[CIRCUIT] CLOSED: {circuit.Id}");

        return Task.CompletedTask;
    }
}