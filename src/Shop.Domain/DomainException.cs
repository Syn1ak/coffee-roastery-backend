namespace Shop.Domain;

// A broken business rule.
// Code: a stable, machine-readable name of the rule (e.g. "coffee.already-retired").
//       It is part of the API contract: clients branch on it, so do not rename it lightly.
// Message: the same rule explained for people.
public class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
