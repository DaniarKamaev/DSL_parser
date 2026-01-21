namespace csharp.Features.DSL.DCLModels;

public abstract record Value;
public record NumberValue(decimal Value) : Value;
public record StringValue(string Value) : Value;
