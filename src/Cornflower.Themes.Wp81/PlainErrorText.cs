using System.Globalization;
using System.Reflection;
using Avalonia.Data.Converters;

namespace Cornflower.Themes.Wp81;

/// <summary>
/// The text of an error line in the plain DataValidationErrors (#262): an exception's <c>Message</c>, any other error
/// as itself. Avalonia passes a <c>DataValidationException</c>'s <c>ErrorData</c> on as the error, but any other exception
/// a binding catches (a setter's own, or a <c>TargetException</c>) as the exception, whose <c>ToString()</c> is its whole
/// stack: Simple and Fluent show that, in a tooltip or a line; a line of small print shows the message, a
/// <c>TargetInvocationException</c>'s inner one's, as its own says nothing.
/// </summary>
internal sealed class PlainErrorText : IValueConverter
{
    public static readonly PlainErrorText Converter = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is Exception exception ? Unwrap(exception).Message : value?.ToString();

    private static Exception Unwrap(Exception exception)
    {
        while (exception is TargetInvocationException { InnerException: { } inner })
            exception = inner;
        return exception;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
