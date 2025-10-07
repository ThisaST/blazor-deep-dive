using Microsoft.AspNetCore.Components.Server.Circuits;

namespace BlazorServer.DeepDive.Services;

/// <summary>
/// Custom CircuitHandler that monitors and logs Blazor Server circuit lifecycle events.
/// This handler helps us understand how circuits are created, maintained, and disposed.
/// </summary>
public class DeepDiveCircuitHandler : CircuitHandler
{
    private readonly ILogger<DeepDiveCircuitHandler> _logger;
    
    /// <summary>
    /// Stores information about active circuits for inspection.
    /// In a real application, you'd use a distributed cache for multi-server scenarios.
    /// </summary>
    public static Dictionary<string, CircuitInfo> ActiveCircuits { get; } = new();

    /// <summary>
    /// Initializes a new instance of the DeepDiveCircuitHandler.
    /// </summary>
    /// <param name="logger">Logger for circuit events</param>
    public DeepDiveCircuitHandler(ILogger<DeepDiveCircuitHandler> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Called when a new circuit is created (before the first render).
    /// This happens after SignalR negotiation completes.
    /// </summary>
    public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        var info = new CircuitInfo
        {
            CircuitId = circuit.Id,
            CreatedAt = DateTime.UtcNow,
            LastActivityAt = DateTime.UtcNow
        };

        ActiveCircuits[circuit.Id] = info;

        _logger.LogInformation(
            "🔵 Circuit OPENED: {CircuitId} at {Time}",
            circuit.Id,
            DateTime.UtcNow);

        return base.OnCircuitOpenedAsync(circuit, cancellationToken);
    }

    /// <summary>
    /// Called when the SignalR connection is established.
    /// This can happen multiple times if the connection is lost and reconnected.
    /// </summary>
    public override Task OnConnectionUpAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        if (ActiveCircuits.TryGetValue(circuit.Id, out var info))
        {
            info.LastActivityAt = DateTime.UtcNow;
            info.ConnectionCount++;
        }

        _logger.LogInformation(
            "🟢 Connection UP: {CircuitId} (connection #{Count})",
            circuit.Id,
            info?.ConnectionCount ?? 0);

        return base.OnConnectionUpAsync(circuit, cancellationToken);
    }

    /// <summary>
    /// Called when the SignalR connection is lost.
    /// The circuit remains alive for a timeout period (default 3 minutes).
    /// </summary>
    public override Task OnConnectionDownAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        _logger.LogWarning(
            "🟡 Connection DOWN: {CircuitId} at {Time}",
            circuit.Id,
            DateTime.UtcNow);

        return base.OnConnectionDownAsync(circuit, cancellationToken);
    }

    /// <summary>
    /// Called when a circuit is being disposed (connection terminated or timeout).
    /// All component state in this circuit is lost.
    /// </summary>
    public override Task OnCircuitClosedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        if (ActiveCircuits.TryGetValue(circuit.Id, out var info))
        {
            var lifetime = DateTime.UtcNow - info.CreatedAt;
            
            _logger.LogInformation(
                "🔴 Circuit CLOSED: {CircuitId} after {Lifetime:hh\\:mm\\:ss}",
                circuit.Id,
                lifetime);

            ActiveCircuits.Remove(circuit.Id);
        }

        return base.OnCircuitClosedAsync(circuit, cancellationToken);
    }
}

/// <summary>
/// Information about an active Blazor Server circuit.
/// This is used for monitoring and diagnostics.
/// </summary>
public class CircuitInfo
{
    /// <summary>
    /// Unique identifier for this circuit.
    /// </summary>
    public string CircuitId { get; set; } = string.Empty;

    /// <summary>
    /// When the circuit was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Last time there was activity on this circuit.
    /// </summary>
    public DateTime LastActivityAt { get; set; }

    /// <summary>
    /// Number of times the connection was established (tracks reconnections).
    /// </summary>
    public int ConnectionCount { get; set; }

    /// <summary>
    /// Approximate age of the circuit.
    /// </summary>
    public TimeSpan Age => DateTime.UtcNow - CreatedAt;

    /// <summary>
    /// Time since last activity.
    /// </summary>
    public TimeSpan IdleTime => DateTime.UtcNow - LastActivityAt;
}

