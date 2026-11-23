using System.Diagnostics.CodeAnalysis;

namespace Taqnyat.AspNetCore.Common.Results;

/// <summary>
/// The outcome of a Taqnyat operation: either a <see cref="Value"/> or a <see cref="Error"/>.
/// Expected failures (insufficient balance, inactive sender, ...) are reported here instead of being thrown.
/// </summary>
/// <typeparam name="T">The type of the successful value.</typeparam>
[SuppressMessage("Design", "CA1000:Do not declare static members on generic types",
    Justification = "Success/Failure factories on the generic result type are the intended, discoverable API.")]
public sealed class TaqnyatResult<T>
{
    private readonly T? _value;
    private readonly TaqnyatError? _error;

    private TaqnyatResult(T? value, TaqnyatError? error)
    {
        _value = value;
        _error = error;
    }

    /// <summary><see langword="true"/> when the operation succeeded.</summary>
    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => _error is null;

    /// <summary>The successful value; <see langword="null"/> when <see cref="IsSuccess"/> is false.</summary>
    public T? Value => _value;

    /// <summary>The failure description; <see langword="null"/> when <see cref="IsSuccess"/> is true.</summary>
    public TaqnyatError? Error => _error;

    /// <summary>Creates a successful result.</summary>
    public static TaqnyatResult<T> Success(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new TaqnyatResult<T>(value, null);
    }

    /// <summary>Creates a failed result.</summary>
    public static TaqnyatResult<T> Failure(TaqnyatError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new TaqnyatResult<T>(default, error);
    }

    /// <summary>Transforms the value of a successful result; failures pass through unchanged.</summary>
    public TaqnyatResult<TOut> Map<TOut>(Func<T, TOut> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return IsSuccess ? TaqnyatResult<TOut>.Success(map(Value)) : TaqnyatResult<TOut>.Failure(Error);
    }

    /// <summary>Chains a step that can itself fail; failures short-circuit.</summary>
    public TaqnyatResult<TOut> Bind<TOut>(Func<T, TaqnyatResult<TOut>> next)
    {
        ArgumentNullException.ThrowIfNull(next);
        return IsSuccess ? next(Value) : TaqnyatResult<TOut>.Failure(Error);
    }

    /// <summary>Collapses the result into a single value by handling both outcomes.</summary>
    public TOut Match<TOut>(Func<T, TOut> onSuccess, Func<TaqnyatError, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        return IsSuccess ? onSuccess(Value) : onFailure(Error);
    }

    /// <inheritdoc />
    public override string ToString() => IsSuccess ? $"Success({Value})" : $"Failure({Error.Kind}: {Error.Message})";
}
