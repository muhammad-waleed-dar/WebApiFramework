namespace WebApiFramework.Attributes;

/// <summary>
/// Escape hatch. Put this on a controller or an action to turn OFF the response envelope
/// for that endpoint only. The rest of the framework keeps working.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class SkipEnvelopeAttribute : Attribute
{
}
