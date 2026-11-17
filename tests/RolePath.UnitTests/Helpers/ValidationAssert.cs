using FluentValidation.TestHelper;

namespace RolePath.UnitTests.Helpers;

internal static class ValidationAssert
{
    public static void AssertResult<T>(TestValidationResult<T> result, string propertyName, bool expectedValid)
    {
        if (expectedValid)
            result.ShouldNotHaveValidationErrorFor(propertyName);
        else
            result.ShouldHaveValidationErrorFor(propertyName);
    }
}