using StsServiceDesk.Application.Exceptions;

namespace StsServiceDesk.Application.Quotes;

internal static class RowVersions
{
    public static byte[] Parse(string rowVersion)
    {
        if (string.IsNullOrWhiteSpace(rowVersion))
        {
            throw new AppValidationException("rowVersion is required.");
        }

        try
        {
            var bytes = Convert.FromBase64String(rowVersion);
            if (bytes.Length == 0)
            {
                throw new AppValidationException("rowVersion is not valid.");
            }

            return bytes;
        }
        catch (FormatException)
        {
            throw new AppValidationException("rowVersion is not valid base64.");
        }
    }

    public static string Format(byte[] rowVersion) => Convert.ToBase64String(rowVersion);
}
