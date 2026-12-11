namespace Pulsar.Utilities
{
/// <summary>
/// <para>
/// A struct for handling erroring out of code without needing to use
/// Exceptions or in places where Null checks may be hard to do.
/// Also enables us to not use exceptions in many places to avoid the overhead.
/// </para><para>
/// For example, many datatypes have default values that would imply 'success'
/// if simply returned from a function that failed, such as a factory method.
/// <br/>
/// By returning a Result, if one of the arguments passed in was invalid,
/// you could use Result.Fail() and inform the caller that something was wrong.
/// This avoids needing to throw an exception and has a contract that they will
/// not access the potentially malformed data within the Value field.
/// </para>
/// </summary>
/// <typeparam name="T">The type of Value to be held within the Result.</typeparam>
public readonly struct Result<T>
{
    public readonly bool IsSuccess;

    /// <summary>
    /// The value returned, <b>IF AND ONLY IF</b> the function was a success.
    /// <br/>
    /// If the funcion was not a success, the value held is cannot be assumed
    /// to be correct, non-null, or properly formed, and reading it is
    /// undefined behaviour to access this field.
    /// </summary>
    public readonly T Value;

    private Result(bool isSuccess, T value)
    {
        IsSuccess = isSuccess;
        Value = value;
    }

    public static Result<T> Pass(T value) => new(true, value);
    public static Result<T> Fail() => new(false, default(T));
}
}
