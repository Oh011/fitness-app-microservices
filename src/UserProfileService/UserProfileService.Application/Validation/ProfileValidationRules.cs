namespace UserProfileService.Application.Validation;

public static class ProfileValidationRules
{
    public const long MaxAvatarSizeBytes = 5 * 1024 * 1024; // 5 MB

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png"
    };

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/jpg", "image/png"
    };

    private static readonly HashSet<string> AllowedUnitSystems = new(StringComparer.OrdinalIgnoreCase)
    {
        "Metric", "Imperial"
    };

    public static (bool IsValid, string? Error, string NormalizedExtension) ValidateAvatar(
        string fileName,
        string contentType,
        long fileSizeBytes)
    {
        if (fileSizeBytes <= 0)
            return (false, "Uploaded image file is empty.", string.Empty);

        if (fileSizeBytes > MaxAvatarSizeBytes)
            return (false, "Profile picture must not exceed 5 MB.", string.Empty);

        var extension = Path.GetExtension(fileName ?? string.Empty);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
            return (false, "Only JPG and PNG profile pictures are allowed.", string.Empty);

        if (string.IsNullOrWhiteSpace(contentType) || !AllowedContentTypes.Contains(contentType))
            return (false, "Invalid image content type. Allowed: image/jpeg, image/png.", string.Empty);

        var normalizedExt = extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase) ? ".jpg" : extension.ToLowerInvariant();
        return (true, null, normalizedExt);
    }

    public static bool IsValidUnitSystem(string? unitSystem)
        => string.IsNullOrWhiteSpace(unitSystem) || AllowedUnitSystems.Contains(unitSystem);
}
