namespace Pulsar.Interactions
{
/// <summary>
///     Represents HealthState
///     @author Alfredo Luzardo
///     @version 1.0
/// </summary>
public enum HealthState
{
    FullHealth,
    LessOrEqualTo75Percent,
    LessOrEqualTo50Percent,
    LessOrEqualTo25Percent,
    LessOrEqualTo10Percent,
}
}
