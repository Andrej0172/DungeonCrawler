namespace Game.Api.Exceptions;

// Eigen exception voor een overtreden spelregel. De GameExceptionHandler zet deze
// om naar 400 Bad Request. Gebruik hem alleen voor echte regelovertredingen;
// normale situaties zoals "niet gevonden" worden zonder exception afgehandeld.
public class GameRuleException : Exception
{
    public GameRuleException(string message) : base(message) { }
}
